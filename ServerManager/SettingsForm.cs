using System.Text.Json;

namespace ServerManager
{
    public partial class SettingsForm : Form
    {
        private readonly Config _config;
        private readonly string _configPath;
        private readonly bool _serverIsRunning;

        public SettingsForm(Config config, string configPath, Form parent, bool serverIsRunning)
        {
            InitializeComponent();
            _config = config ?? throw new ArgumentNullException(nameof(config));
            _configPath = configPath ?? throw new ArgumentNullException(nameof(configPath));
            _serverIsRunning = serverIsRunning;
            StartPosition = FormStartPosition.CenterParent;
            Owner = parent;
            LoadSettings();
        }

        private void LoadSettings()
        {
            txtExePath.Text = _config.ExePath;
            txtLaunchOptions.Text = _config.LaunchOptions;
            numRestartDelay.Value = _config.RestartDelaySeconds;
            numAppID.Value = _config.AppID;
            txtSteamCmdPath.Text = _config.SteamCmdPath;
            // The log file is always written for scripts. The checkbox stays so old configs still load.
            chkEnableLogging.Checked = true;
            chkEnableLogging.Enabled = false;
            int port = _config.ApiPort;
            if (port < (int)numApiPort.Minimum)
                port = (int)numApiPort.Minimum;
            if (port > (int)numApiPort.Maximum)
                port = (int)numApiPort.Maximum;
            numApiPort.Value = port;
            txtApiToken.Text = _config.ApiToken;
            cmbShutdown.SelectedIndex = ShutdownIndex(EffectiveShutdownName());
            txtTelnetHost.Text = string.IsNullOrWhiteSpace(_config.TelnetHost) ? "127.0.0.1" : _config.TelnetHost;
            int telnetPort = _config.TelnetPort;
            if (telnetPort < (int)numTelnetPort.Minimum)
                telnetPort = (int)numTelnetPort.Minimum;
            if (telnetPort > (int)numTelnetPort.Maximum)
                telnetPort = (int)numTelnetPort.Maximum;
            numTelnetPort.Value = telnetPort;
            txtTelnetPassword.Text = _config.TelnetPassword;
            txtTelnetCommands.Text = string.Join(Environment.NewLine, _config.TelnetCommands ?? new List<string>());
            txtTelnetShutdown.Text = _config.TelnetShutdownCommand;
            int waitSeconds = _config.TelnetShutdownWaitSeconds;
            if (waitSeconds < (int)numTelnetWait.Minimum)
                waitSeconds = (int)numTelnetWait.Minimum;
            if (waitSeconds > (int)numTelnetWait.Maximum)
                waitSeconds = (int)numTelnetWait.Maximum;
            numTelnetWait.Value = waitSeconds;
            txtTelnetPlayers.Text = _config.TelnetPlayersCommand;
            chkPalworldIni.Checked = _config.PalworldReadFromIni;
            txtPalworldHost.Text = string.IsNullOrWhiteSpace(_config.PalworldHost) ? "127.0.0.1" : _config.PalworldHost;
            numPalworldPort.Value = Clamp(numPalworldPort, _config.PalworldPort);
            txtPalworldPassword.Text = _config.PalworldAdminPassword;
            numPalworldWait.Value = Clamp(numPalworldWait, _config.PalworldShutdownWaitSeconds);
            txtPalworldMessage.Text = _config.PalworldShutdownMessage;
        }

        private string EffectiveShutdownName()
        {
            string method = (_config.ShutdownMethod ?? string.Empty).Trim();
            if (method.Equals("Palworld", StringComparison.OrdinalIgnoreCase))
                return "Palworld";
            if (method.Equals("Telnet", StringComparison.OrdinalIgnoreCase) || _config.TelnetEnabled)
                return "Telnet";
            return "None";
        }

        private static int ShutdownIndex(string name)
        {
            if (name == "Telnet")
                return 1;
            if (name == "Palworld")
                return 2;
            return 0;
        }

        private static int Clamp(NumericUpDown box, int value)
        {
            if (value < (int)box.Minimum)
                return (int)box.Minimum;
            if (value > (int)box.Maximum)
                return (int)box.Maximum;
            return value;
        }

        private void btnBrowse_Click(object? sender, EventArgs e)
        {
            using OpenFileDialog dialog = new();
            dialog.Filter = "Executable Files (*.exe)|*.exe";
            dialog.InitialDirectory = AppDomain.CurrentDomain.BaseDirectory;
            if (dialog.ShowDialog(this) == DialogResult.OK)
                txtExePath.Text = dialog.FileName;
        }

        private void btnBrowseSteamCmd_Click(object? sender, EventArgs e)
        {
            using OpenFileDialog dialog = new();
            dialog.Filter = "SteamCMD Executable|steamcmd.exe";
            dialog.InitialDirectory = AppDomain.CurrentDomain.BaseDirectory;
            if (dialog.ShowDialog(this) == DialogResult.OK)
                txtSteamCmdPath.Text = dialog.FileName;
        }

        private void btnSave_Click(object? sender, EventArgs e)
        {
            if (!string.IsNullOrWhiteSpace(txtExePath.Text) && !File.Exists(txtExePath.Text))
            {
                MessageBox.Show(this, "Please select a valid .exe file or leave empty.", "Invalid Exe Path", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            if (!string.IsNullOrWhiteSpace(txtLaunchOptions.Text) && txtLaunchOptions.Text.Contains("-configfile="))
            {
                string configFile = ExtractConfigFile(txtLaunchOptions.Text);
                if (!string.IsNullOrEmpty(configFile))
                {
                    string exeDir = Path.GetDirectoryName(txtExePath.Text) ?? string.Empty;
                    string configFilePath = Path.IsPathRooted(configFile) ? configFile : Path.Combine(exeDir, configFile);
                    if (!File.Exists(configFilePath))
                    {
                        MessageBox.Show(this, $"The config file '{configFile}' does not exist in the .exe's directory ({exeDir}).", "Invalid Config File", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        return;
                    }
                }
            }

            if (numRestartDelay.Value <= 0)
            {
                MessageBox.Show(this, "Restart delay must be a positive number.", "Invalid Restart Delay", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            string newExePath = txtExePath.Text ?? string.Empty;
            // Windows ignores case in paths, so "Game.exe" and "game.exe" are the same program.
            bool exePathChanged = !string.Equals(_config.ExePath ?? string.Empty, newExePath, StringComparison.OrdinalIgnoreCase);
            if (exePathChanged && _serverIsRunning)
            {
                AppLog.Warn("Config", "Settings were not saved. The exe path cannot change while the server is running.");
                MessageBox.Show(
                    this,
                    "The server is still running, so the exe path was not changed and the settings were not saved.\n\nStop the server first, or put the old exe path back. Changing it now would drop the saved process id and lose track of the server.",
                    "Server is running",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                return;
            }

            try
            {
                NoteSetting("ExePath", _config.ExePath, newExePath);
                NoteSetting("LaunchOptions", _config.LaunchOptions, txtLaunchOptions.Text ?? string.Empty);
                NoteSetting("RestartDelaySeconds", _config.RestartDelaySeconds.ToString(), ((int)numRestartDelay.Value).ToString());
                NoteSetting("AppID", _config.AppID.ToString(), ((int)numAppID.Value).ToString());
                NoteSetting("SteamCmdPath", _config.SteamCmdPath, txtSteamCmdPath.Text ?? string.Empty);
                NoteSetting("ApiPort", _config.ApiPort.ToString(), ((int)numApiPort.Value).ToString());
                NoteSetting("TelnetHost", _config.TelnetHost, txtTelnetHost.Text?.Trim() ?? string.Empty);
                NoteSetting("TelnetPort", _config.TelnetPort.ToString(), ((int)numTelnetPort.Value).ToString());
                NoteSetting("TelnetShutdownCommand", _config.TelnetShutdownCommand, txtTelnetShutdown.Text?.Trim() ?? string.Empty);
                NoteSetting("TelnetShutdownWaitSeconds", _config.TelnetShutdownWaitSeconds.ToString(), ((int)numTelnetWait.Value).ToString());
                NoteSetting("TelnetPlayersCommand", _config.TelnetPlayersCommand, txtTelnetPlayers.Text?.Trim() ?? string.Empty);
                NoteSetting("ShutdownMethod", _config.ShutdownMethod, SelectedShutdownName());
                NoteSetting("PalworldHost", _config.PalworldHost, txtPalworldHost.Text?.Trim() ?? string.Empty);
                NoteSetting("PalworldPort", _config.PalworldPort.ToString(), ((int)numPalworldPort.Value).ToString());
                NoteSetting("PalworldReadFromIni", _config.PalworldReadFromIni.ToString(), chkPalworldIni.Checked.ToString());
                NoteSetting("PalworldShutdownWaitSeconds", _config.PalworldShutdownWaitSeconds.ToString(), ((int)numPalworldWait.Value).ToString());
                NoteSetting("PalworldShutdownMessage", _config.PalworldShutdownMessage, txtPalworldMessage.Text?.Trim() ?? string.Empty);
                string newCommandList = (txtTelnetCommands.Text ?? string.Empty).Replace("\r\n", "\n");
                string oldCommandList = string.Join("\n", _config.TelnetCommands ?? new List<string>());
                NoteSetting("TelnetCommands", oldCommandList, newCommandList);
                string newToken = txtApiToken.Text?.Trim() ?? string.Empty;
                if (!string.Equals(_config.ApiToken ?? string.Empty, newToken, StringComparison.Ordinal))
                    AppLog.Info("Config", "ApiToken changed. The value is not written to the log.");
                string newTelnetPassword = txtTelnetPassword.Text ?? string.Empty;
                if (!string.Equals(_config.TelnetPassword ?? string.Empty, newTelnetPassword, StringComparison.Ordinal))
                    AppLog.Info("Config", "TelnetPassword changed. The value is not written to the log.");
                string newPalworldPassword = txtPalworldPassword.Text ?? string.Empty;
                if (!string.Equals(_config.PalworldAdminPassword ?? string.Empty, newPalworldPassword, StringComparison.Ordinal))
                    AppLog.Info("Config", "PalworldAdminPassword changed. The value is not written to the log.");

                _config.ExePath = newExePath;
                _config.LaunchOptions = txtLaunchOptions.Text ?? string.Empty;
                _config.RestartDelaySeconds = (int)numRestartDelay.Value;
                _config.AppID = (int)numAppID.Value;
                _config.SteamCmdPath = txtSteamCmdPath.Text ?? string.Empty;
                _config.EnableLogging = true;
                _config.ApiPort = (int)numApiPort.Value; // 0 turns the local API off.
                _config.ApiToken = newToken;
                _config.TelnetHost = string.IsNullOrWhiteSpace(txtTelnetHost.Text) ? "127.0.0.1" : txtTelnetHost.Text.Trim();
                _config.TelnetPort = (int)numTelnetPort.Value;
                _config.TelnetPassword = newTelnetPassword;
                _config.TelnetCommands = (txtTelnetCommands.Text ?? string.Empty)
                    .Split(new[] { "\r\n", "\n" }, StringSplitOptions.None)
                    .Select(line => line.Trim())
                    .Where(line => line.Length > 0)
                    .ToList();
                _config.TelnetShutdownCommand = txtTelnetShutdown.Text?.Trim() ?? string.Empty;
                _config.TelnetShutdownWaitSeconds = (int)numTelnetWait.Value;
                _config.TelnetPlayersCommand = txtTelnetPlayers.Text?.Trim() ?? string.Empty;
                _config.ShutdownMethod = SelectedShutdownName();
                _config.TelnetEnabled = _config.ShutdownMethod == "Telnet";
                _config.PalworldHost = string.IsNullOrWhiteSpace(txtPalworldHost.Text) ? "127.0.0.1" : txtPalworldHost.Text.Trim();
                _config.PalworldPort = (int)numPalworldPort.Value;
                _config.PalworldAdminPassword = newPalworldPassword;
                _config.PalworldReadFromIni = chkPalworldIni.Checked;
                _config.PalworldShutdownWaitSeconds = (int)numPalworldWait.Value;
                _config.PalworldShutdownMessage = txtPalworldMessage.Text?.Trim() ?? string.Empty;
                if (exePathChanged)
                    _config.LastStartedPID = 0; // The old PID belonged to the previous exe.

                string json = JsonSerializer.Serialize(_config, new JsonSerializerOptions { WriteIndented = true });
                File.WriteAllText(_configPath, json);
                AppLog.Info("Config", "Settings saved to " + _configPath + ". EnableLogging is stored but the log file is always written.");
                MessageBox.Show(this, "Settings saved successfully.", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
                DialogResult = DialogResult.OK;
                Close();
            }
            catch (Exception ex)
            {
                AppLog.Error("Config", "Could not save settings.", ex);
                MessageBox.Show(this, $"Error saving settings: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private string SelectedShutdownName()
        {
            return cmbShutdown.SelectedIndex switch
            {
                1 => "Telnet",
                2 => "Palworld",
                _ => "None"
            };
        }

        private async void btnTestPalworld_Click(object? sender, EventArgs e)
        {
            btnTestPalworld.Enabled = false;
            try
            {
                var trial = new Config
                {
                    ExePath = txtExePath.Text ?? string.Empty,
                    PalworldHost = txtPalworldHost.Text,
                    PalworldPort = (int)numPalworldPort.Value,
                    PalworldAdminPassword = txtPalworldPassword.Text ?? string.Empty,
                    PalworldReadFromIni = chkPalworldIni.Checked
                };
                PalworldRest.Endpoint endpoint = PalworldRest.Resolve(trial);
                PalworldRest.Result result = await PalworldRest.GetInfo(endpoint, CancellationToken.None);
                if (result.Ok)
                    MessageBox.Show(this, "Connected.\n\n" + result.Body, "Palworld REST", MessageBoxButtons.OK, MessageBoxIcon.Information);
                else
                    MessageBox.Show(this, result.Error, "Palworld REST", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (Exception ex)
            {
                AppLog.Error("Palworld", "Test connection failed.", ex);
                MessageBox.Show(this, ex.Message, "Palworld REST", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                btnTestPalworld.Enabled = true;
            }
        }

        private static void NoteSetting(string name, string? oldValue, string newValue)
        {
            oldValue ??= string.Empty;
            if (string.Equals(oldValue, newValue, StringComparison.Ordinal))
                return;
            AppLog.Info("Config", $"{name} changed from \"{oldValue}\" to \"{newValue}\".");
        }

        private async void btnTestTelnet_Click(object? sender, EventArgs e)
        {
            btnTestTelnet.Enabled = false;
            try
            {
                // Uses the values on screen, even if they have not been saved yet.
                GameTelnet.Result result = await GameTelnet.RunAsync(
                    txtTelnetHost.Text,
                    (int)numTelnetPort.Value,
                    txtTelnetPassword.Text,
                    Array.Empty<string>(),
                    TimeSpan.FromSeconds(2),
                    "Telnet",
                    CancellationToken.None);

                if (result.Connected)
                {
                    string shown = string.IsNullOrWhiteSpace(result.Text) ? "(no text)" : result.Text;
                    MessageBox.Show(this, "Connected.\n\n" + shown, "Telnet", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                else
                {
                    MessageBox.Show(this, "Could not connect.\n\n" + result.Error, "Telnet", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
            catch (Exception ex)
            {
                AppLog.Error("Telnet", "Test connection failed.", ex);
                MessageBox.Show(this, ex.Message, "Telnet", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                btnTestTelnet.Enabled = true;
            }
        }

        private void btnCancel_Click(object? sender, EventArgs e)
        {
            DialogResult = DialogResult.Cancel;
            Close();
        }

        private string ExtractConfigFile(string launchOptions)
        {
            const string configFlag = "-configfile=";
            int index = launchOptions.IndexOf(configFlag, StringComparison.OrdinalIgnoreCase);
            if (index == -1)
                return string.Empty;

            int start = index + configFlag.Length;
            int end = launchOptions.IndexOf(' ', start);
            return end == -1 ? launchOptions[start..] : launchOptions[start..end];
        }
    }
}
