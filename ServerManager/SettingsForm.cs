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
                string newToken = txtApiToken.Text?.Trim() ?? string.Empty;
                if (!string.Equals(_config.ApiToken ?? string.Empty, newToken, StringComparison.Ordinal))
                    AppLog.Info("Config", "ApiToken changed. The value is not written to the log.");

                _config.ExePath = newExePath;
                _config.LaunchOptions = txtLaunchOptions.Text ?? string.Empty;
                _config.RestartDelaySeconds = (int)numRestartDelay.Value;
                _config.AppID = (int)numAppID.Value;
                _config.SteamCmdPath = txtSteamCmdPath.Text ?? string.Empty;
                _config.EnableLogging = true;
                _config.ApiPort = (int)numApiPort.Value; // 0 turns the local API off.
                _config.ApiToken = newToken;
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

        private static void NoteSetting(string name, string? oldValue, string newValue)
        {
            oldValue ??= string.Empty;
            if (string.Equals(oldValue, newValue, StringComparison.Ordinal))
                return;
            AppLog.Info("Config", $"{name} changed from \"{oldValue}\" to \"{newValue}\".");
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
