using System.Diagnostics;
using System.Text;
using System.Text.Json;
using System.Timers;

namespace ServerManager
{
    public partial class Form1 : Form
    {
        private Process? _targetProcess;
        private readonly System.Timers.Timer _monitorTimer;
        private readonly System.Windows.Forms.Timer _uiTimer;
        private readonly string _configPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "ServerManager_config.json");
        private readonly string _logPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "ServerManager_log.txt");
        private Config _config = new();

        // The monitor thread and the UI thread both touch _targetProcess.
        private readonly object _processLock = new();

        private bool _isUpdating;
        private bool _isStopping;
        private bool _restartPending;
        // Set while a stop was requested here, so a normal exit is not treated as a crash.
        private bool _stopRequested;

        public Form1()
        {
            _monitorTimer = new System.Timers.Timer(5000);
            _monitorTimer.Elapsed += MonitorProcess;
            _uiTimer = new System.Windows.Forms.Timer { Interval = 1000 };
            _uiTimer.Tick += UiTimer_Tick;

            InitializeComponent();
            Load += Form1_Load;
        }

        private void Form1_Load(object? sender, EventArgs e)
        {
            LoadConfig();
            CheckExistingProcess();
            StartBotControl();
            _uiTimer.Start();
        }

        private void LoadConfig()
        {
            try
            {
                if (!File.Exists(_configPath))
                {
                    UseDefaultConfig();
                    Log("No config found; using defaults.");
                }
                else
                {
                    string json = File.ReadAllText(_configPath);
                    Config? loaded = JsonSerializer.Deserialize<Config>(json);
                    if (loaded == null)
                    {
                        // "null" is valid JSON but not a config. Keep a copy before defaults overwrite it.
                        BackupBadConfig("the file did not contain settings");
                        UseDefaultConfig();
                    }
                    else
                    {
                        _config = loaded;
                        ApplyConfigToUi();
                        Log($"Config loaded: ExePath={_config.ExePath}, LaunchOptions={_config.LaunchOptions}, RestartDelaySeconds={_config.RestartDelaySeconds}, LastStartedPID={_config.LastStartedPID}, AutoRestart={_config.AutoRestart}, AppID={_config.AppID}, SteamCmdPath={_config.SteamCmdPath}, EnableLogging={_config.EnableLogging}, ApiPort={_config.ApiPort}");
                    }
                }
            }
            catch (JsonException ex)
            {
                BackupBadConfig(ex.Message);
                UseDefaultConfig();
            }
            catch (Exception ex)
            {
                // Any path that gives up on the file can be saved over on the next write, so keep a copy first.
                if (File.Exists(_configPath))
                    BackupBadConfig(ex.Message);
                else
                    Log($"Error loading config: {ex.Message}");

                UseDefaultConfig();
            }

            UpdateToggleButtonAndStatus();
            // Settings saved a new port or token. The window is already open, so restart the listener.
            if (_botStarted)
                RestartHttpListener();
        }

        private void UseDefaultConfig()
        {
            _config = new Config();
            // The checkbox starts unchecked. Match that, instead of the property's default of true.
            _config.AutoRestart = false;
            ApplyConfigToUi();
        }

        private void ApplyConfigToUi()
        {
            lblExePath.Text = string.IsNullOrWhiteSpace(_config.ExePath) ? "Not set" : Path.GetFileName(_config.ExePath);
            Text = string.IsNullOrWhiteSpace(_config.ExePath) ? "Server Manager" : $"Server Manager - {Path.GetFileName(_config.ExePath)}";
            chkAutoRestart.Checked = _config.AutoRestart;
        }

        private void BackupBadConfig(string reason)
        {
            string backupPath = _configPath + ".bad";
            try
            {
                File.Copy(_configPath, backupPath, overwrite: true);
                Log($"Warning: Could not read the config file ({reason}). A copy was saved as {Path.GetFileName(backupPath)} before defaults are used, so the next save does not destroy it.");
            }
            catch (Exception copyEx)
            {
                Log($"Warning: Could not read the config file ({reason}). The backup also failed: {copyEx.Message}. Defaults will be used.");
            }
        }

        private void CheckExistingProcess()
        {
            if (_config.LastStartedPID <= 0)
                return;

            int savedPid = _config.LastStartedPID;
            try
            {
                Process existing = Process.GetProcessById(savedPid);
                string expectedName = Path.GetFileNameWithoutExtension(_config.ExePath) ?? string.Empty;
                bool sameProgram = existing.ProcessName.Equals(expectedName, StringComparison.OrdinalIgnoreCase);

                if (sameProgram && !existing.HasExited)
                {
                    SetTargetProcess(existing);
                    if (!_monitorTimer.Enabled)
                    {
                        _monitorTimer.Start();
                        Log("Monitoring timer started for resumed process.");
                    }

                    Log($"Found existing process with PID: {savedPid}. Monitoring resumed.");
                    UpdateUptime();
                    UpdateToggleButtonAndStatus();
                    return;
                }

                // PID was reused by something else, or it has already exited. Forget it, but log the old number.
                SetTargetProcess(null);
                _config.LastStartedPID = 0;
                SaveConfig();
                Log($"No running process found for PID: {savedPid}.");
            }
            catch (ArgumentException)
            {
                SetTargetProcess(null);
                _config.LastStartedPID = 0;
                SaveConfig();
                Log($"Process with PID: {savedPid} no longer exists.");
            }
            catch (InvalidOperationException)
            {
                SetTargetProcess(null);
                _config.LastStartedPID = 0;
                SaveConfig();
                Log($"Process with PID: {savedPid} no longer exists.");
            }
        }

        private void SaveConfig()
        {
            try
            {
                string json = JsonSerializer.Serialize(_config, new JsonSerializerOptions { WriteIndented = true });
                File.WriteAllText(_configPath, json);
            }
            catch (Exception ex)
            {
                Log($"Error saving config: {ex.Message}");
            }
        }

        private void btnSettings_Click(object? sender, EventArgs e)
        {
            using SettingsForm settingsForm = new(_config, _configPath, this, IsServerRunning());
            if (settingsForm.ShowDialog(this) == DialogResult.OK)
            {
                LoadConfig();
                CheckExistingProcess();
            }
        }

        // Wired in the form designer. Don't also attach it in the constructor, or it runs twice.
        private void chkAutoRestart_CheckedChanged(object? sender, EventArgs e)
        {
            _config.AutoRestart = chkAutoRestart.Checked;
            SaveConfig();
            Log($"Auto Restart set to: {_config.AutoRestart}");
        }

        private async void btnToggle_Click(object? sender, EventArgs e)
        {
            try
            {
                if (_isUpdating || _isStopping || _restartPending)
                    return;

                if (!IsServerRunning())
                {
                    if (string.IsNullOrWhiteSpace(_config.ExePath) || !File.Exists(_config.ExePath))
                    {
                        Log("Error: Invalid or missing .exe path. Please set in Settings.");
                        return;
                    }

                    StartTargetProcess();
                    UpdateUptime();
                    return;
                }

                await StopServerAsync();
            }
            catch (Exception ex)
            {
                Log($"Error: {ex.Message}");
                _isStopping = false;
                _stopRequested = false;
                UpdateToggleButtonAndStatus();
            }
        }

        private void UpdateToggleButtonAndStatus()
        {
            InvokeOnUi(() =>
            {
                bool running = IsServerRunning();
                bool busy = _isUpdating || _isStopping || _restartPending;

                if (_isStopping)
                    btnToggle.Text = "Stopping...";
                else if (_isUpdating)
                    btnToggle.Text = "Updating...";
                else if (_restartPending)
                    btnToggle.Text = "Starting...";
                else
                    btnToggle.Text = running ? "Stop" : "Start";

                btnToggle.Enabled = !busy;
                btnUpdate.Enabled = !_isUpdating && !_isStopping && !_restartPending;
                pnlStatus.BackColor = busy ? Color.Gray : running ? Color.Green : Color.Red;
            });

            // Buttons, the API, and the timer all land here, so the status file tracks them.
            NoteStatusMaybeChanged();
        }

        private bool StartTargetProcess()
        {
            if (IsServerRunning())
            {
                Log("Process is already running.");
                return true;
            }

            _isStarting = true;
            WriteStatusFile();
            try
            {
                var process = new Process();
                process.StartInfo.FileName = _config.ExePath ?? string.Empty;
                process.StartInfo.Arguments = _config.LaunchOptions ?? string.Empty;

                string? dir = Path.GetDirectoryName(_config.ExePath);
                process.StartInfo.WorkingDirectory = string.IsNullOrWhiteSpace(dir) ? string.Empty : dir;
                process.StartInfo.UseShellExecute = false;
                process.Start();
                _isStarting = false;

                SetTargetProcess(process);
                _config.LastStartedPID = process.Id;
                SaveConfig();

                Log($"Started {_config.ExePath} with arguments: '{_config.LaunchOptions}' in working directory: {process.StartInfo.WorkingDirectory} (PID: {process.Id})");

                if (!_monitorTimer.Enabled)
                {
                    _monitorTimer.Start();
                    Log("Monitoring started.");
                }

                UpdateToggleButtonAndStatus();
                return true;
            }
            catch (Exception ex)
            {
                _isStarting = false;
                Log($"Error starting process: {ex.Message}");
                // Start failed, so there is no new process to remember.
                if (!IsServerRunning())
                {
                    SetTargetProcess(null);
                    _config.LastStartedPID = 0;
                    SaveConfig();
                }

                UpdateToggleButtonAndStatus();
                return false;
            }
        }

        // Ask the server to close, wait, then kill the whole process tree if it is still there.
        // Returns false when the process is still running. The PID is cleared only after it exits.
        private async Task<bool> StopServerAsync()
        {
            Process? process = GetTargetProcess();
            if (process == null)
                return true;

            if (SafeHasExited(process))
            {
                _monitorTimer.Stop();
                ForgetProcess();
                Log("Server was already stopped.");
                Log("Monitoring stopped.");
                UpdateToggleButtonAndStatus();
                return true;
            }

            _stopRequested = true;
            _isStopping = true;
            _monitorTimer.Stop();
            UpdateToggleButtonAndStatus();

            try
            {
                Log("Attempting graceful shutdown...");
                try
                {
                    process.CloseMainWindow();
                }
                catch (Exception ex)
                {
                    Log($"Could not ask the server to close: {ex.Message}");
                }

                // Wait without freezing the window, so a server with a window still gets time to save.
                bool exited = await WaitUntilExited(process, TimeSpan.FromSeconds(10));
                if (!exited)
                {
                    // Last resort. Kill child programs too (the real server is often a child of the exe we launched).
                    Log("Graceful shutdown failed. Stopping the process and any programs it started...");
                    try
                    {
                        process.Kill(entireProcessTree: true);
                    }
                    catch (Exception ex)
                    {
                        Log($"Error force-stopping process: {ex.Message}");
                    }

                    exited = await WaitUntilExited(process, TimeSpan.FromSeconds(5));
                }

                if (!exited)
                    exited = SafeHasExited(process);

                if (exited)
                {
                    ForgetProcess();
                    Log("Target process stopped manually.");
                    Log("Monitoring stopped.");
                    return true;
                }

                Log("Stop failed. The server is still tracked, so Start will not launch another copy.");
                if (!_monitorTimer.Enabled)
                    _monitorTimer.Start();
                return false;
            }
            finally
            {
                _isStopping = false;
                _stopRequested = false;
                UpdateToggleButtonAndStatus();
            }
        }

        private static async Task<bool> WaitUntilExited(Process process, TimeSpan timeout)
        {
            try
            {
                using var cts = new CancellationTokenSource(timeout);
                await process.WaitForExitAsync(cts.Token);
                return true;
            }
            catch (OperationCanceledException)
            {
                return SafeHasExited(process);
            }
        }

        private void MonitorProcess(object? sender, ElapsedEventArgs e)
        {
            if (_stopRequested || _isUpdating)
                return;

            // Hold a local copy. The UI thread may set the field to null while we read it.
            Process? process = GetTargetProcess();
            if (process == null)
                return;

            bool exited;
            try
            {
                exited = process.HasExited;
            }
            catch (InvalidOperationException)
            {
                Log("Process state could not be accessed. Assuming it has exited.");
                exited = true;
            }

            if (!exited)
                return;

            lock (_processLock)
            {
                if (!ReferenceEquals(_targetProcess, process) || _stopRequested)
                    return;

                _targetProcess = null;
            }

            int exitCode = -1;
            try
            {
                exitCode = process.ExitCode;
            }
            catch (InvalidOperationException)
            {
                // Already logged above.
            }

            RememberExit(exitCode);
            if (exitCode >= 0)
                Log($"Process exited with code {exitCode}.");
            else
                Log("Process exited.");

            HandleProcessExit();
        }

        private void HandleProcessExit()
        {
            _config.LastStartedPID = 0;
            SaveConfig();
            _monitorTimer.Stop();
            ShowUptimeZero();
            UpdateToggleButtonAndStatus();

            // A stop or an update we started is already dealing with this. Don't start the server again from here.
            if (_stopRequested || _isUpdating)
                return;

            if (!_config.AutoRestart || string.IsNullOrWhiteSpace(_config.ExePath) || !File.Exists(_config.ExePath))
            {
                Log("AutoRestart disabled or invalid ExePath. Monitoring stopped.");
                return;
            }

            if (SteamCmdIsReady(out _))
            {
                Log("AutoRestart triggered. Running SteamCMD update first...");
                _ = UpdateServerAsync(restartAfter: true);
                return;
            }

            Log("SteamCMD not properly configured. Restarting game directly...");
            _ = RestartGameAfterDelayAsync();
        }

        private async void btnUpdate_Click(object? sender, EventArgs e)
        {
            try
            {
                if (_isUpdating || _isStopping || _restartPending)
                {
                    // The button is also disabled while an update runs. This covers a second click that slipped through.
                    Log("Update already in progress.");
                    return;
                }

                // Missing SteamCMD path or App ID: do not stop or start anything.
                if (!SteamCmdIsReady(out string problem))
                {
                    RememberUpdate("skipped");
                    Log($"Error: {problem} Skipping update.");
                    return;
                }

                bool wasRunning = IsServerRunning();
                if (wasRunning)
                {
                    DialogResult choice = MessageBox.Show(
                        this,
                        "The server is running. Players may be online.\n\nStop the server, install the update, and start it again afterwards?",
                        "Update server",
                        MessageBoxButtons.YesNo,
                        MessageBoxIcon.Warning);

                    if (choice != DialogResult.Yes)
                    {
                        Log("Update cancelled. The server was left running.");
                        return;
                    }
                }

                // Restart afterwards only when the server was already running. Auto Restart does not change this.
                await UpdateServerAsync(restartAfter: wasRunning);
            }
            catch (Exception ex)
            {
                _isUpdating = false;
                _restartPending = false;
                UpdateToggleButtonAndStatus();
                Log($"Update failed: {ex.Message}");
            }
        }

        private async Task UpdateServerAsync(bool restartAfter)
        {
            if (_isUpdating)
            {
                Log("Update already in progress.");
                return;
            }

            if (!SteamCmdIsReady(out string problem))
            {
                RememberUpdate("skipped");
                Log($"Error: {problem} Skipping update.");
                return;
            }

            _isUpdating = true;
            UpdateToggleButtonAndStatus();

            bool doRestart = false;
            try
            {
                if (IsServerRunning())
                {
                    Log("Stopping the server before the update...");
                    if (!await StopServerAsync())
                    {
                        RememberUpdate("cancelled");
                        Log("Update cancelled because the server is still running.");
                        return;
                    }

                    // We stopped a running server, so it has to be started again after the update.
                    restartAfter = true;
                }

                Log("Starting SteamCMD update...");
                bool ok = await Task.Run(RunSteamCmdUpdate);
                RememberUpdate(ok ? "success" : "failed");
                if (ok)
                    Log("SteamCMD update completed successfully.");
                else
                    Log("SteamCMD update failed.");

                doRestart = restartAfter;
                if (doRestart && !ok)
                    Log("Starting the server again anyway.");
            }
            catch (Exception ex)
            {
                RememberUpdate("failed");
                Log($"Update failed: {ex.Message}");
                doRestart = restartAfter;
                if (doRestart)
                    Log("Starting the server again anyway.");
            }
            finally
            {
                // Keep the buttons disabled across the countdown when we are about to start the server.
                if (doRestart)
                    _restartPending = true;

                _isUpdating = false;
                UpdateToggleButtonAndStatus();
            }

            if (!doRestart)
            {
                Log("The server was not running, so it was left stopped.");
                return;
            }

            await RestartGameAfterDelayAsync();
        }

        private bool SteamCmdIsReady(out string problem)
        {
            string? path = _config.SteamCmdPath;
            bool looksLikeSteamCmd = !string.IsNullOrWhiteSpace(path)
                && File.Exists(path)
                && string.Equals(Path.GetFileName(path), "steamcmd.exe", StringComparison.OrdinalIgnoreCase);

            if (!looksLikeSteamCmd)
            {
                problem = "Invalid or missing SteamCMD path.";
                return false;
            }

            if (_config.AppID <= 0)
            {
                problem = "Invalid App ID.";
                return false;
            }

            problem = string.Empty;
            return true;
        }

        private bool RunSteamCmdUpdate()
        {
            var output = new StringBuilder();
            var outputLock = new object();

            using var process = new Process();
            process.StartInfo.FileName = _config.SteamCmdPath;
            // Installed into a "Server" folder next to this program on purpose.
            string installDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Server");
            process.StartInfo.Arguments = $"+force_install_dir \"{installDir}\" +login anonymous +app_update {_config.AppID} +quit";
            process.StartInfo.UseShellExecute = false;
            process.StartInfo.CreateNoWindow = true;
            process.StartInfo.RedirectStandardOutput = true;
            process.StartInfo.RedirectStandardError = true;

            process.OutputDataReceived += (_, args) => CaptureSteamLine(output, outputLock, args.Data);
            process.ErrorDataReceived += (_, args) => CaptureSteamLine(output, outputLock, args.Data);

            process.Start();
            process.BeginOutputReadLine();
            process.BeginErrorReadLine();
            process.WaitForExit();

            string text;
            lock (outputLock)
                text = output.ToString();

            Log($"SteamCMD exited with code {process.ExitCode}.");

            // SteamCMD prints "ERROR!" when the install failed, sometimes even with exit code 0.
            bool outputFailed = text.Contains("ERROR!", StringComparison.OrdinalIgnoreCase);
            return process.ExitCode == 0 && !outputFailed;
        }

        private void CaptureSteamLine(StringBuilder output, object outputLock, string? line)
        {
            if (string.IsNullOrEmpty(line))
                return;

            lock (outputLock)
                output.AppendLine(line);

            Log("SteamCMD: " + line);
        }

        private async Task RestartGameAfterDelayAsync()
        {
            _restartPending = true;
            UpdateToggleButtonAndStatus();
            try
            {
                int seconds = _config.RestartDelaySeconds < 0 ? 0 : _config.RestartDelaySeconds;
                Log($"Restarting game in {seconds} seconds...");

                // Task.Delay waits without freezing the window. Thread.Sleep here would lock the UI.
                await Task.Delay(TimeSpan.FromSeconds(seconds));
                if (IsDisposed)
                    return;

                bool started = false;
                InvokeOnUi(() =>
                {
                    if (IsServerRunning())
                    {
                        Log("Server is already running.");
                        return;
                    }

                    started = StartTargetProcess();
                });

                if (started)
                    Log("Game restarted.");
            }
            catch (Exception ex)
            {
                Log($"Error restarting the server: {ex.Message}");
            }
            finally
            {
                _restartPending = false;
                UpdateToggleButtonAndStatus();
            }
        }

        private void UiTimer_Tick(object? sender, EventArgs e)
        {
            UpdateUptime();
            UpdateToggleButtonAndStatus();

            // Uptime in the status file only needs to move every 10 seconds.
            _statusTick++;
            if (_statusTick >= 10)
            {
                _statusTick = 0;
                WriteStatusFile();
            }
        }

        private void UpdateUptime()
        {
            Process? process = GetTargetProcess();
            if (process != null && !SafeHasExited(process))
            {
                try
                {
                    TimeSpan uptime = DateTime.Now - process.StartTime;
                    string text = $"Uptime: {FormatUptime(uptime)}";
                    InvokeOnUi(() => lblUptime.Text = text);
                    return;
                }
                catch (Exception ex)
                {
                    Log($"Error retrieving process uptime: {ex.Message}");
                }
            }

            ShowUptimeZero();
        }

        private static string FormatUptime(TimeSpan uptime)
        {
            if (uptime < TimeSpan.Zero)
                uptime = TimeSpan.Zero;

            // "hh" is only the clock hour (0-23). After a full day, write the day count too: "1d 03:12:45".
            if (uptime.TotalDays >= 1)
                return $"{(int)uptime.TotalDays}d {uptime:hh\\:mm\\:ss}";

            return uptime.ToString(@"hh\:mm\:ss");
        }

        private void ShowUptimeZero()
        {
            InvokeOnUi(() => lblUptime.Text = "Uptime: 00:00:00");
        }

        private void Log(string message)
        {
            string logMessage = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss}: {message}{Environment.NewLine}";
            InvokeOnUi(() => txtLog.AppendText(logMessage));

            // The file is always written. Scripts read it even if an old config turned logging off.
            AppendLogFile(logMessage);
        }

        private void InvokeOnUi(Action action)
        {
            if (!IsHandleCreated || IsDisposed)
                return;

            try
            {
                if (InvokeRequired)
                    Invoke(action);
                else
                    action();
            }
            catch (InvalidOperationException)
            {
                // The window is closing.
            }
        }

        private bool IsServerRunning()
        {
            return !SafeHasExited(GetTargetProcess());
        }

        private static bool SafeHasExited(Process? process)
        {
            if (process == null)
                return true;

            try
            {
                return process.HasExited;
            }
            catch (InvalidOperationException)
            {
                // The handle is already gone, so the process is not running.
                return true;
            }
            catch (System.ComponentModel.Win32Exception)
            {
                // Could not ask Windows. Assume it is still running so Start will not launch a second copy.
                return false;
            }
        }

        private Process? GetTargetProcess()
        {
            lock (_processLock)
                return _targetProcess;
        }

        private void SetTargetProcess(Process? process)
        {
            lock (_processLock)
                _targetProcess = process;
        }

        // Drop the tracked process. Call this only after it has actually exited.
        private void ForgetProcess()
        {
            SetTargetProcess(null);
            _config.LastStartedPID = 0;
            SaveConfig();
            ShowUptimeZero();
        }
    }
}
