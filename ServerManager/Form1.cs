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
        private Config _config = new();
        // Why the process exited: "user-requested", "stopped for an update", or "crash or external exit".
        private string _exitReason = "crash or external exit";
        private string _reattachNote = "No saved PID.";

        // The monitor thread and the UI thread both touch _targetProcess.
        private readonly object _processLock = new();

        private bool _isUpdating;
        private bool _isStopping;
        private bool _restartPending;
        private bool _applyingConfig;
        // Set while a stop was requested here, so a normal exit is not treated as a crash.
        private bool _stopRequested;

        public Form1()
        {
            _monitorTimer = new System.Timers.Timer(5000);
            _monitorTimer.Elapsed += MonitorProcess;
            _uiTimer = new System.Windows.Forms.Timer { Interval = 1000 };
            _uiTimer.Tick += UiTimer_Tick;

            InitializeComponent();
            // Same lines as the file. DEBUG is stored in the file and left out of this box.
            AppLog.ShowOnScreen = ShowLogOnScreen;
            Load += Form1_Load;
        }

        private void ShowLogOnScreen(string level, string line)
        {
            if (level == "DEBUG")
                return;
            InvokeOnUi(() => txtLog.AppendText(line + Environment.NewLine));
        }

        private void Form1_Load(object? sender, EventArgs e)
        {
            LoadConfig();
            bool reattached = CheckExistingProcess();
            WriteStartupHeader(reattached);
            StartBotControl();
            _uiTimer.Start();
        }

        private void WriteStartupHeader(bool reattached)
        {
            string exe = Environment.ProcessPath ?? Application.ExecutablePath;
            AppLog.Info("App", "----- Server Manager " + ManagerVersion + " -----");
            AppLog.Info("App", "Exe: " + exe);
            AppLog.Info("App", "OS: " + System.Runtime.InteropServices.RuntimeInformation.OSDescription);
            AppLog.Info("App", ".NET: " + System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription);
            AppLog.Info("Config", "ExePath=" + _config.ExePath);
            AppLog.Info("Config", "LaunchOptions=" + _config.LaunchOptions);
            AppLog.Info("Config", "RestartDelaySeconds=" + _config.RestartDelaySeconds);
            AppLog.Info("Config", "LastStartedPID=" + _config.LastStartedPID);
            AppLog.Info("Config", "AutoRestart=" + _config.AutoRestart);
            AppLog.Info("Config", "AppID=" + _config.AppID);
            AppLog.Info("Config", "SteamCmdPath=" + _config.SteamCmdPath);
            AppLog.Info("Config", "ApiPort=" + _config.ApiPort);
            AppLog.Info("Config", "ApiToken=" + AppLog.MaskToken(_config.ApiToken));
            AppLog.Info("Config", "TelnetEnabled=" + _config.TelnetEnabled);
            AppLog.Info("Config", "TelnetHost=" + _config.TelnetHost);
            AppLog.Info("Config", "TelnetPort=" + _config.TelnetPort);
            AppLog.Info("Config", "TelnetPassword=" + AppLog.MaskToken(_config.TelnetPassword));
            AppLog.Info("Config", "TelnetCommands=" + string.Join(" | ", _config.TelnetCommands ?? new List<string>()));
            AppLog.Info("Config", "TelnetShutdownCommand=" + _config.TelnetShutdownCommand);
            AppLog.Info("Config", "TelnetShutdownWaitSeconds=" + _config.TelnetShutdownWaitSeconds);
            AppLog.Info("Config", "TelnetPlayersCommand=" + _config.TelnetPlayersCommand);
            AppLog.Info("Config", "ShutdownMethod=" + ShutdownMethodName());
            AppLog.Info("Config", "PalworldHost=" + _config.PalworldHost);
            AppLog.Info("Config", "PalworldPort=" + _config.PalworldPort);
            AppLog.Info("Config", "PalworldReadFromIni=" + _config.PalworldReadFromIni);
            AppLog.Info("Config", "PalworldAdminPassword=" + (_config.PalworldReadFromIni ? "(read from PalWorldSettings.ini, not stored)" : AppLog.MaskToken(_config.PalworldAdminPassword)));
            AppLog.Info("Config", "PalworldShutdownWaitSeconds=" + _config.PalworldShutdownWaitSeconds);
            AppLog.Info("Config", "PalworldShutdownMessage=" + _config.PalworldShutdownMessage);
            AppLog.Info("Config", "EnableLogging=" + _config.EnableLogging + " (ignored; the log file is always written)");
            AppLog.Info("Server", reattached
                ? "Reattached to an existing process. " + _reattachNote
                : "Did not reattach to an existing process. " + _reattachNote);
        }

        private void LoadConfig()
        {
            try
            {
                if (!File.Exists(_configPath))
                {
                    UseDefaultConfig();
                    LogWarn("Config", "No config file found. Using defaults.");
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
                    LogError("Config", "Could not load the config file.", ex);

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
            // Don't treat this as the user clicking the box.
            _applyingConfig = true;
            try
            {
                chkAutoRestart.Checked = _config.AutoRestart;
            }
            finally
            {
                _applyingConfig = false;
            }
        }

        private void BackupBadConfig(string reason)
        {
            string backupPath = _configPath + ".bad";
            try
            {
                File.Copy(_configPath, backupPath, overwrite: true);
                LogWarn("Config", $"Could not read the config file ({reason}). A copy was saved as {backupPath} before defaults are used.");
            }
            catch (Exception copyEx)
            {
                LogError("Config", $"Could not read the config file ({reason}), and the backup failed.", copyEx);
            }
        }

        private bool CheckExistingProcess()
        {
            if (_config.LastStartedPID <= 0)
            {
                _reattachNote = "No saved PID.";
                return false;
            }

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
                        _monitorTimer.Start();

                    _reattachNote = $"PID {savedPid} ({existing.ProcessName}) is still running.";
                    UpdateUptime();
                    UpdateToggleButtonAndStatus();
                    return true;
                }

                // PID was reused by something else, or it has already exited.
                _reattachNote = sameProgram
                    ? $"Saved PID {savedPid} has already exited."
                    : $"Saved PID {savedPid} is {existing.ProcessName}, not {expectedName}.";
                LogWarn("Server", _reattachNote);
                SetTargetProcess(null);
                _config.LastStartedPID = 0;
                SaveConfig();
                return false;
            }
            catch (ArgumentException)
            {
                _reattachNote = $"Saved PID {savedPid} no longer exists.";
                LogWarn("Server", _reattachNote);
                SetTargetProcess(null);
                _config.LastStartedPID = 0;
                SaveConfig();
                return false;
            }
            catch (InvalidOperationException ex)
            {
                _reattachNote = $"Saved PID {savedPid} no longer exists.";
                LogError("Server", _reattachNote, ex);
                SetTargetProcess(null);
                _config.LastStartedPID = 0;
                SaveConfig();
                return false;
            }
        }

        private void SaveConfig()
        {
            try
            {
                string json = JsonSerializer.Serialize(_config, new JsonSerializerOptions { WriteIndented = true });
                File.WriteAllText(_configPath, json);
                Log("Config", $"Saved config. LastStartedPID={_config.LastStartedPID}, AutoRestart={_config.AutoRestart}, ApiPort={_config.ApiPort}, ApiToken={AppLog.MaskToken(_config.ApiToken)}.");
            }
            catch (Exception ex)
            {
                LogError("Config", "Could not save the config file.", ex);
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
            if (_applyingConfig)
                return;

            _config.AutoRestart = chkAutoRestart.Checked;
            SaveConfig();
            Log("Config", $"Auto Restart set to {_config.AutoRestart}.");
        }

        private async void btnToggle_Click(object? sender, EventArgs e)
        {
            try
            {
                if (_isUpdating || _isStopping || _restartPending)
                {
                    LogWarn("Server", "Start/Stop ignored because Server Manager is busy.");
                    return;
                }

                if (!IsServerRunning())
                {
                    Log("Server", "Start clicked.");
                    if (string.IsNullOrWhiteSpace(_config.ExePath) || !File.Exists(_config.ExePath))
                    {
                        LogWarn("Server", "Start refused. The exe path is missing or the file does not exist.");
                        return;
                    }

                    StartTargetProcess();
                    UpdateUptime();
                    return;
                }

                Log("Stop", "Stop clicked.");
                _exitReason = "user-requested";
                await StopServerAsync();
            }
            catch (Exception ex)
            {
                LogError("Server", "Start/Stop failed.", ex);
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
                Log("Server", "Start skipped. Process is already running.");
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

                Log("Server", $"Command: \"{process.StartInfo.FileName}\" {process.StartInfo.Arguments}");
                Log("Server", "Working folder: " + process.StartInfo.WorkingDirectory);
                Log("Server", $"Started PID {process.Id}.");

                if (!_monitorTimer.Enabled)
                {
                    _monitorTimer.Start();
                    Log("Server", "Monitoring started.");
                }

                UpdateToggleButtonAndStatus();
                return true;
            }
            catch (Exception ex)
            {
                _isStarting = false;
                LogError("Server", "Could not start the process.", ex);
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
                Log("Stop", "Stop finished. The process had already exited. Reason: " + _exitReason + ".");
                Log("Stop", "Monitoring stopped.");
                UpdateToggleButtonAndStatus();
                return true;
            }

            _stopRequested = true;
            _isStopping = true;
            _monitorTimer.Stop();
            UpdateToggleButtonAndStatus();

            try
            {
                // _stopRequested is already set, so the game exiting from telnet is not treated as a crash.
                bool exited = false;
                string shutdown = ShutdownMethodName();
                if (shutdown == "Telnet")
                    exited = await TryTelnetShutdownAsync(process);
                else if (shutdown == "Palworld")
                    exited = await TryPalworldShutdownAsync(process);

                if (!exited)
                {
                    Log("Stop", "Asking the main window to close. Waiting up to 10 seconds. Reason: " + _exitReason + ".");
                    try
                    {
                        process.CloseMainWindow();
                    }
                    catch (Exception ex)
                    {
                        LogError("Stop", "Could not ask the server to close.", ex);
                    }

                    // Wait without freezing the window, so a server with a window still gets time to save.
                    exited = await WaitUntilExited(process, TimeSpan.FromSeconds(10));
                }
                if (!exited)
                {
                    // Last resort. Kill child programs too (the real server is often a child of the exe we launched).
                    LogWarn("Stop", "The process is still running. Killing the process tree.");
                    try
                    {
                        process.Kill(entireProcessTree: true);
                    }
                    catch (Exception ex)
                    {
                        LogError("Stop", "Could not kill the process tree.", ex);
                    }

                    exited = await WaitUntilExited(process, TimeSpan.FromSeconds(5));
                }

                if (!exited)
                    exited = SafeHasExited(process);

                if (exited)
                {
                    LogProcessExit(process, TryExitCode(process), _exitReason);
                    ForgetProcess();
                    Log("Stop", "Monitoring stopped.");
                    return true;
                }

                AppLog.Error("Stop", "Stop failed. The server is still tracked, so Start will not launch another copy.");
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

        // None, Telnet, or Palworld. An old file that only set TelnetEnabled still counts as Telnet.
        private string ShutdownMethodName()
        {
            string method = (_config.ShutdownMethod ?? string.Empty).Trim();
            if (method.Equals("Palworld", StringComparison.OrdinalIgnoreCase))
                return "Palworld";
            if (method.Equals("Telnet", StringComparison.OrdinalIgnoreCase))
                return "Telnet";
            if (_config.TelnetEnabled)
                return "Telnet";
            return "None";
        }

        // Save, then ask Palworld to shut down, then wait for PalServer.exe and its child process to exit.
        private async Task<bool> TryPalworldShutdownAsync(Process process)
        {
            PalworldRest.Endpoint endpoint = PalworldRest.Resolve(_config);
            if (!endpoint.Ok)
            {
                LogWarn("Palworld", endpoint.Error + " Closing the window instead.");
                return false;
            }

            int waitSeconds = _config.PalworldShutdownWaitSeconds;
            if (waitSeconds < 1)
                waitSeconds = 15;
            string message = string.IsNullOrWhiteSpace(_config.PalworldShutdownMessage)
                ? "Server is shutting down."
                : _config.PalworldShutdownMessage.Trim();

            PalworldRest.Result save = await PalworldRest.Save(endpoint, CancellationToken.None);
            if (!save.Ok)
                LogWarn("Palworld", "Save request failed (" + save.Error + "). Still sending shutdown.");

            PalworldRest.Result shutdown = await PalworldRest.Shutdown(endpoint, waitSeconds, message, CancellationToken.None);
            if (!shutdown.Ok)
            {
                LogWarn("Palworld", "Shutdown request failed (" + shutdown.Error + "). Trying force stop.");
                PalworldRest.Result forced = await PalworldRest.ForceStop(endpoint, CancellationToken.None);
                if (!forced.Ok)
                {
                    LogWarn("Palworld", "Force stop failed (" + forced.Error + "). Closing the window instead.");
                    return false;
                }
            }

            // Palworld waits `waittime` seconds, then saves and exits. Give the child process extra time after that.
            int exitWait = waitSeconds + 60;
            Log("Palworld", $"Shutdown was accepted (waittime {waitSeconds}s, message \"{message}\"). Waiting up to {exitWait} seconds for PalServer and PalServer-Win64-Shipping-Cmd to exit.");
            bool exited = await ProcessTree.WaitUntilGoneAsync(process, TimeSpan.FromSeconds(exitWait));
            if (exited)
                return true;

            LogWarn("Palworld", "The process tree is still running after the shutdown wait. Sending POST /stop.");
            PalworldRest.Result stop = await PalworldRest.ForceStop(endpoint, CancellationToken.None);
            if (!stop.Ok)
                LogWarn("Palworld", "Force stop failed (" + stop.Error + ").");

            exited = await ProcessTree.WaitUntilGoneAsync(process, TimeSpan.FromSeconds(20));
            if (!exited)
                LogWarn("Palworld", "Palworld did not exit after POST /stop. Closing the window instead.");
            return exited;
        }

        // Telnet first. Returns true only when the process has actually exited.
        private async Task<bool> TryTelnetShutdownAsync(Process process)
        {
            List<string> commands = GameTelnet.ShutdownCommands(_config);
            if (commands.Count == 0)
            {
                LogWarn("Stop", "Telnet shutdown is on, but no commands are set. Closing the window instead.");
                return false;
            }

            Log("Stop", "Telnet shutdown commands: " + string.Join(", ", commands));
            GameTelnet.Result result;
            try
            {
                result = await GameTelnet.RunAsync(
                    _config.TelnetHost,
                    _config.TelnetPort,
                    _config.TelnetPassword,
                    commands,
                    TimeSpan.FromSeconds(2),
                    "Stop",
                    CancellationToken.None);
            }
            catch (Exception ex)
            {
                LogError("Stop", "Telnet shutdown failed. Closing the window instead.", ex);
                return false;
            }

            if (!result.Connected)
            {
                LogWarn("Stop", "Telnet shutdown did not connect (" + result.Error + "). Closing the window instead.");
                return false;
            }

            if (!string.IsNullOrEmpty(result.Error))
                LogWarn("Stop", "Telnet connection ended early (" + result.Error + "). Still waiting to see if the process exits.");

            int waitSeconds = _config.TelnetShutdownWaitSeconds;
            if (waitSeconds < 1)
                waitSeconds = 60;
            Log("Stop", $"Telnet commands were sent. Waiting up to {waitSeconds} seconds for the process and any program it started to exit.");
            bool exited = await ProcessTree.WaitUntilGoneAsync(process, TimeSpan.FromSeconds(waitSeconds));
            if (!exited)
                LogWarn("Stop", $"The process did not exit within {waitSeconds} seconds of the telnet shutdown. Closing the window instead.");
            return exited;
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
                LogWarn("Server", "Process state could not be read. Assuming it has exited.");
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
            // Intentional stops log their own exit line. This path is a crash or an outside close.
            if (!_stopRequested)
                LogProcessExit(process, exitCode, "crash or external exit");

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
                LogWarn("Server", "Auto restart skipped. AutoRestart is off, or the exe path is missing. Monitoring stopped.");
                return;
            }

            if (SteamCmdIsReady(out _))
            {
                Log("Server", "Auto restart: the process exited on its own and AutoRestart is on. Running SteamCMD before starting again.");
                _ = UpdateServerAsync(restartAfter: true);
                return;
            }

            LogWarn("Server", "Auto restart: SteamCMD is not set up, so the server will start again without an update.");
            _ = RestartGameAfterDelayAsync();
        }

        private async void btnUpdate_Click(object? sender, EventArgs e)
        {
            try
            {
                if (_isUpdating || _isStopping || _restartPending)
                {
                    // The button is also disabled while an update runs. This covers a second click that slipped through.
                    LogWarn("Update", "Update click ignored. An update is already running.");
                    return;
                }

                // Missing SteamCMD path or App ID: do not stop or start anything.
                if (!SteamCmdIsReady(out string problem))
                {
                    RememberUpdate("skipped");
                    LogWarn("Update", problem + " Skipping update. The server was not started.");
                    return;
                }

                bool wasRunning = IsServerRunning();
                Log("Update", wasRunning
                    ? "Update clicked. The server is running, so it will be stopped and started again if you confirm."
                    : "Update clicked. The server is stopped, so it will not be started afterwards.");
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
                        Log("Update", "Update cancelled by the user. The server was left running.");
                        return;
                    }

                    Log("Update", "User confirmed the update. The running server will be stopped.");
                }

                // Restart afterwards only when the server was already running. Auto Restart does not change this.
                await UpdateServerAsync(restartAfter: wasRunning);
            }
            catch (Exception ex)
            {
                _isUpdating = false;
                _restartPending = false;
                UpdateToggleButtonAndStatus();
                LogError("Update", "Update click failed.", ex);
            }
        }

        private async Task UpdateServerAsync(bool restartAfter)
        {
            if (_isUpdating)
            {
                LogWarn("Update", "Update skipped. One is already running.");
                return;
            }

            if (!SteamCmdIsReady(out string problem))
            {
                RememberUpdate("skipped");
                LogWarn("Update", problem + " Skipping update. The server was not started.");
                return;
            }

            Log("Update", restartAfter
                ? "Update started. The server will be started again when it finishes."
                : "Update started. The server will be left stopped when it finishes.");

            _isUpdating = true;
            UpdateToggleButtonAndStatus();

            bool doRestart = false;
            try
            {
                if (IsServerRunning())
                {
                    Log("Update", "Stopping the server before the update.");
                    _exitReason = "stopped for an update";
                    if (!await StopServerAsync())
                    {
                        RememberUpdate("cancelled");
                        LogWarn("Update", "Update cancelled because the server is still running.");
                        return;
                    }

                    // We stopped a running server, so it has to be started again after the update.
                    restartAfter = true;
                }

                Log("Update", "Starting SteamCMD.");
                bool ok = await Task.Run(RunSteamCmdUpdate);
                RememberUpdate(ok ? "success" : "failed");
                if (ok)
                    Log("Update", "SteamCMD update completed successfully.");
                else
                    LogWarn("Update", "SteamCMD update failed.");

                doRestart = restartAfter;
                if (doRestart && !ok)
                    LogWarn("Update", "Starting the server again anyway.");
            }
            catch (Exception ex)
            {
                RememberUpdate("failed");
                LogError("Update", "SteamCMD update threw an exception.", ex);
                doRestart = restartAfter;
                if (doRestart)
                    LogWarn("Update", "Starting the server again anyway.");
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
                Log("Update", "The server was not running, so it was left stopped.");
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
            Log("Update", $"SteamCMD command: \"{process.StartInfo.FileName}\" {process.StartInfo.Arguments}");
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

            Log("Update", $"SteamCMD exited with code {process.ExitCode}.");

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

            Log("Update", line);
        }

        private async Task RestartGameAfterDelayAsync()
        {
            _restartPending = true;
            UpdateToggleButtonAndStatus();
            try
            {
                int seconds = _config.RestartDelaySeconds < 0 ? 0 : _config.RestartDelaySeconds;
                Log("Server", $"Restarting the game in {seconds} seconds.");

                // Task.Delay waits without freezing the window. Thread.Sleep here would lock the UI.
                await Task.Delay(TimeSpan.FromSeconds(seconds));
                if (IsDisposed)
                    return;

                bool started = false;
                InvokeOnUi(() =>
                {
                    if (IsServerRunning())
                    {
                        Log("Server", "Restart start skipped. The server is already running.");
                        return;
                    }

                    started = StartTargetProcess();
                });

                if (started)
                    Log("Server", "Game restarted.");
            }
            catch (Exception ex)
            {
                LogError("Server", "Restart failed.", ex);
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
                    LogError("Server", "Could not read the process uptime.", ex);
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

        private static void Log(string area, string message) => AppLog.Info(area, message);
        private static void LogWarn(string area, string message) => AppLog.Warn(area, message);
        private static void LogError(string area, string message, Exception ex) => AppLog.Error(area, message, ex);

        private void LogProcessExit(Process process, int exitCode, string reason)
        {
            string runtime = "unknown";
            try
            {
                TimeSpan run = DateTime.Now - process.StartTime;
                if (run < TimeSpan.Zero)
                    run = TimeSpan.Zero;
                runtime = FormatUptime(run);
            }
            catch (Exception ex)
            {
                AppLog.Debug("Server", "Could not read how long the process ran. " + ex.Message);
            }

            string code = exitCode >= 0 ? exitCode.ToString() : "unknown";
            Log("Server", $"Process exited. Exit code {code}. Run time {runtime}. Reason: {reason}.");
        }

        private static int TryExitCode(Process process)
        {
            try
            {
                return process.ExitCode;
            }
            catch (InvalidOperationException)
            {
                return -1;
            }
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
