using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Timers;

namespace ServerManager
{
    public partial class Form1 : Form
    {
        
        private Process? _targetProcess;
        private readonly System.Timers.Timer _monitorTimer;
        private readonly System.Windows.Forms.Timer _uiTimer;
        private DateTime _startTime;
        private readonly string _configPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "ServerManager_config.json");
        private readonly string _logPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "ServerManager_log.txt");
        private Config _config;
        private bool _isUpdating; // New field to track update state

        public Form1()
        {
            InitializeComponent();
            _monitorTimer = new System.Timers.Timer(5000);
            _monitorTimer.Elapsed += MonitorProcess;
            _uiTimer = new System.Windows.Forms.Timer { Interval = 1000 };
            _uiTimer.Tick += UiTimer_Tick;
            _config = new Config();
            _isUpdating = false;
            Load += Form1_Load;
            chkAutoRestart.CheckedChanged += chkAutoRestart_CheckedChanged;
        }

        private void Form1_Load(object? sender, EventArgs e)
        {
            LoadConfig();
            CheckExistingProcess();
            _uiTimer.Start();
        }

        private void LoadConfig()
        {
            try
            {
                if (File.Exists(_configPath))
                {
                    string json = File.ReadAllText(_configPath);
                    _config = JsonSerializer.Deserialize<Config>(json) ?? new Config();
                    lblExePath.Text = string.IsNullOrWhiteSpace(_config.ExePath) ? "Not set" : Path.GetFileName(_config.ExePath);
                    Text = string.IsNullOrWhiteSpace(_config.ExePath) ? "Server Manager" : $"Server Manager - {Path.GetFileName(_config.ExePath)}";
                    chkAutoRestart.Checked = _config.AutoRestart;
                    _startTime = _config.StartTime == DateTime.MinValue ? DateTime.Now : _config.StartTime;
                    Log($"Config loaded: ExePath={_config.ExePath}, LaunchOptions={_config.LaunchOptions}, RestartDelaySeconds={_config.RestartDelaySeconds}, LastStartedPID={_config.LastStartedPID}, AutoRestart={_config.AutoRestart}, AppID={_config.AppID}, SteamCmdPath={_config.SteamCmdPath}, EnableLogging={_config.EnableLogging}");}
                else
                {
                    _config = new Config();
                    lblExePath.Text = "Not set";
                    Text = "Server Manager";
                    chkAutoRestart.Checked = false;
                    Log("No config found; using defaults.");
                }
            }
            catch (Exception ex)
            {
                Log($"Error loading config: {ex.Message}");
                _config = new Config();
                lblExePath.Text = "Not set";
                Text = "Server Manager";
                chkAutoRestart.Checked = false;
            }
            UpdateToggleButtonAndStatus();
        }

        private void CheckExistingProcess()
        {
            if (_config.LastStartedPID > 0)
            {
                try
                {
                    _targetProcess = Process.GetProcessById(_config.LastStartedPID);
                    if (_targetProcess != null && !_targetProcess.HasExited && _targetProcess.ProcessName == Path.GetFileNameWithoutExtension(_config.ExePath))
                    {
                        // _startTime removed, using Process.StartTime for uptime
                        if (!_monitorTimer.Enabled)
                        {
                            _monitorTimer.Start();
                            Log("Monitoring timer started for resumed process.");
                        }
                        Log($"Found existing process with PID: {_config.LastStartedPID}. Monitoring resumed.");
                        UpdateUptime();
                        UpdateToggleButtonAndStatus();
                    }
                    else
                    {
                        _targetProcess = null;
                        _config.LastStartedPID = 0;
                        SaveConfig();
                        Log($"No running process found for PID: {_config.LastStartedPID}.");
                    }
                }
                catch (ArgumentException)
                {
                    _targetProcess = null;
                    _config.LastStartedPID = 0;
                    SaveConfig();
                    Log($"Process with PID: {_config.LastStartedPID} no longer exists.");
                }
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
            using SettingsForm settingsForm = new(_config, _configPath, this);
            if (settingsForm.ShowDialog(this) == DialogResult.OK)
            {
                LoadConfig();
                CheckExistingProcess();
            }
        }

        private void chkAutoRestart_CheckedChanged(object? sender, EventArgs e)
        {
            _config.AutoRestart = chkAutoRestart.Checked;
            SaveConfig();
            Log($"Auto Restart set to: {_config.AutoRestart}");
        }
       

        private void btnToggle_Click(object? sender, EventArgs e)
        {
            if (_targetProcess == null || _targetProcess.HasExited)
            {
                // Start the process
                if (string.IsNullOrWhiteSpace(_config.ExePath) || !File.Exists(_config.ExePath))
                {
                    Log("Error: Invalid or missing .exe path. Please set in Settings.");
                    return;
                }

                StartTargetProcess();
                _monitorTimer.Start();
                Log("Monitoring started.");
                UpdateUptime();
            }
            else
            {
                // Stop the process
                _monitorTimer.Stop();
                try
                {
                    if (!_targetProcess.HasExited)
                    {
                        Log("Attempting graceful shutdown...");
                        _targetProcess.CloseMainWindow(); // Try closing main window
                        if (!_targetProcess.WaitForExit(10000)) // Wait 10 seconds
                        {
                            Log("Graceful shutdown failed. Forcefully terminating process...");
                            _targetProcess.Kill();
                        }
                        Log("Target process stopped manually.");
                    }
                }
                catch (Exception ex)
                {
                    Log($"Error stopping process: {ex.Message}");
                }
                _targetProcess = null;
                _config.LastStartedPID = 0;
                SaveConfig();
                Log("Monitoring stopped.");
                if (IsHandleCreated)
                {
                    this.Invoke(() => lblUptime.Text = "Uptime: 00:00:00");
                }
                UpdateToggleButtonAndStatus();
            }
        }
        private void UpdateToggleButtonAndStatus()
        {
            if (IsHandleCreated)
            {
                this.Invoke(() =>
                {
                    btnToggle.Text = _isUpdating ? "Nope" : (_targetProcess == null || _targetProcess.HasExited) ? "Start" : "Stop";
                    btnToggle.Enabled = !_isUpdating;
                    pnlStatus.BackColor = _isUpdating ? Color.Gray : (_targetProcess == null || _targetProcess.HasExited) ? Color.Red : Color.Green;
                });
            }
        }

        private void StartTargetProcess()
        {
            if (_config == null)
            {
                Log("Error: _config is null. Cannot start process.");
                _targetProcess = null;
                return;
            }

            try
            {
                if (_targetProcess == null || _targetProcess.HasExited)
                {
                    _targetProcess = new Process();

                    // === Safer assignments with null checks ===
                    _targetProcess.StartInfo.FileName = _config.ExePath ?? string.Empty;
            
                    _targetProcess.StartInfo.Arguments = _config.LaunchOptions ?? string.Empty;
            
                    string? dir = Path.GetDirectoryName(_config.ExePath);
                    _targetProcess.StartInfo.WorkingDirectory = !string.IsNullOrWhiteSpace(dir) 
                        ? dir 
                        : string.Empty;

                    _targetProcess.StartInfo.UseShellExecute = false;

                    _targetProcess.Start();

                    _config.LastStartedPID = _targetProcess.Id;
                    SaveConfig();

                    Log($"Started {_config.ExePath} with arguments: '{_config.LaunchOptions}' " +
                        $"in working directory: {_targetProcess.StartInfo.WorkingDirectory} (PID: {_targetProcess.Id})");

                    UpdateToggleButtonAndStatus();
                }
                else
                {
                    Log("Process is already running.");
                }
            }
            catch (Exception ex)
            {
                Log($"Error starting process: {ex.Message}\n{ex.StackTrace}"); // ← better logging
                _targetProcess = null;
                if (_config != null)
                    _config.LastStartedPID = 0;
                SaveConfig();
                UpdateToggleButtonAndStatus();
            }
        }
        private void MonitorProcess(object? sender, ElapsedEventArgs e)
        {
            if (_targetProcess == null) 
                return;

            try
            {
                if (_targetProcess.HasExited)
                {
                    Log($"Process exited with code {_targetProcess.ExitCode}.");
                    HandleProcessExit();
                }
            }
            catch (InvalidOperationException)
            {
                Log("Process state could not be accessed. Assuming it has exited.");
                HandleProcessExit();
            }
        }
        private void HandleProcessExit()
        {
            _targetProcess = null;
            _config.LastStartedPID = 0;
            SaveConfig();

            if (!_config.AutoRestart || 
                string.IsNullOrWhiteSpace(_config.ExePath) || 
                !File.Exists(_config.ExePath))
            {
                Log("AutoRestart disabled or invalid ExePath. Monitoring stopped.");
                _monitorTimer.Stop();
                if (IsHandleCreated)
                {
                    this.Invoke(() => lblUptime.Text = "Uptime: 00:00:00");
                    UpdateToggleButtonAndStatus();
                }
                return;
            }

            // Run Steam update BEFORE restarting the game
            if (!string.IsNullOrWhiteSpace(_config.SteamCmdPath) && 
                File.Exists(_config.SteamCmdPath) && 
                Path.GetFileName(_config.SteamCmdPath) == "steamcmd.exe" && 
                _config.AppID > 0)
            {
                Log("AutoRestart triggered. Running SteamCMD update first...");
                PreSteamUpdate();   // ← This will restart the game after update
            }
            else
            {
                // Fallback: SteamCMD not configured → restart directly
                Log("SteamCMD not properly configured. Restarting game directly...");
                RestartGameAfterDelay();
            }
        }
        private void RestartGameAfterDelay()
        {
            Log($"Restarting game in {_config.RestartDelaySeconds} seconds...");
            System.Threading.Thread.Sleep(_config.RestartDelaySeconds * 1000);
            StartTargetProcess();
            Log("Game restarted.");
        }

        private void UiTimer_Tick(object? sender, EventArgs e)
        {
            UpdateUptime();
            UpdateToggleButtonAndStatus();
        }

        private void UpdateUptime()
        {
            if (_targetProcess != null && !_targetProcess.HasExited)
            {
                try
                {
                    TimeSpan uptime = DateTime.Now - _targetProcess.StartTime;
                    if (IsHandleCreated)
                    {
                        this.Invoke(() => lblUptime.Text = $"Uptime: {uptime:hh\\:mm\\:ss}");
                    }
                }
                catch (Exception ex)
                {
                    Log($"Error retrieving process uptime: {ex.Message}");
                    if (IsHandleCreated)
                    {
                        this.Invoke(() => lblUptime.Text = "Uptime: 00:00:00");
                    }
                }
            }
            else if (IsHandleCreated)
            {
                this.Invoke(() => lblUptime.Text = "Uptime: 00:00:00");
            }
        }

        private void btnUpdate_Click(object? sender, EventArgs e)
        {
            PreSteamUpdate();
        }
        private void PreSteamUpdate()
        {
            if (_isUpdating)
            {
                Log("Update already in progress.");
                RestartGameAfterDelay();   // still restart even if update is skipped
                return;
            }

            if (string.IsNullOrWhiteSpace(_config.SteamCmdPath) || 
                !File.Exists(_config.SteamCmdPath) || 
                Path.GetFileName(_config.SteamCmdPath) != "steamcmd.exe")
            {
                Log("Error: Invalid or missing SteamCMD path. Skipping update.");
                RestartGameAfterDelay();
                return;
            }

            if (_config.AppID <= 0)
            {
                Log("Error: Invalid App ID. Skipping update.");
                RestartGameAfterDelay();
                return;
            }

            Log("Starting SteamCMD update before game restart...");
            _isUpdating = true;
            UpdateToggleButtonAndStatus();

            Task.Run(() => RunSteamCmdUpdate()).ContinueWith(t =>
            {
                _isUpdating = false;

                if (IsHandleCreated)
                {
                    this.Invoke(() => UpdateToggleButtonAndStatus());
                }

                if (t.IsFaulted)
                {
                    Log($"Update failed: {t.Exception?.InnerException?.Message ?? "Unknown error"}");
                    Log("Continuing with game restart anyway...");
                }
                else
                {
                    Log("SteamCMD update completed successfully.");
                }

                // Restart the game AFTER update finishes
                RestartGameAfterDelay();

            });
        }

        private void RunSteamCmdUpdate()
        {
            try
            {
                using Process process = new();
                process.StartInfo.FileName = _config.SteamCmdPath;
                process.StartInfo.Arguments = $"+force_install_dir \"{Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Server")}\" +login anonymous +app_update {_config.AppID} +quit";
                process.StartInfo.UseShellExecute = false;
                process.Start();
                process.WaitForExit();
                if (process.ExitCode != 0)
                {
                    Log($"SteamCMD exited with code {process.ExitCode}.");
                }
            }
            catch (Exception ex)
            {
                Log($"Error running SteamCMD: {ex.Message}");
                throw;
            }
        }

        private void Log(string message)
        {
            string logMessage = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss}: {message}{Environment.NewLine}";
            if (IsHandleCreated)
            {
                this.Invoke(() => txtLog.AppendText(logMessage));
            }
            if (_config.EnableLogging)
            {
                try
                {
                    File.AppendAllText(_logPath, logMessage);
                }
                catch (Exception ex)
                {
                    if (IsHandleCreated)
                    {
                        this.Invoke(() => txtLog.AppendText($"{DateTime.Now:yyyy-MM-dd HH:mm:ss}: Error writing to log file: {ex.Message}{Environment.NewLine}"));
                    }
                }
            }
        }
    }
}