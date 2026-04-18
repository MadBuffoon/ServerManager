using System.Text.Json;

namespace ServerManager
{
    public partial class SettingsForm : Form
    {
        private readonly Config _config;
        private readonly string _configPath;

        public SettingsForm(Config config, string configPath, Form parent)
        {
            InitializeComponent();
            _config = config ?? throw new ArgumentNullException(nameof(config));
            _configPath = configPath ?? throw new ArgumentNullException(nameof(configPath));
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
            chkEnableLogging.Checked = _config.EnableLogging;
            chkEnableLogging.CheckedChanged += chkEnableLogging_CheckedChanged;
        }

        private void btnBrowse_Click(object? sender, EventArgs e)
{
    using OpenFileDialog dialog = new();
    dialog.Filter = "Executable Files (*.exe)|*.exe";
    dialog.InitialDirectory = AppDomain.CurrentDomain.BaseDirectory; // Start in ServerManager.exe directory
    if (dialog.ShowDialog(this) == DialogResult.OK)
    {
        txtExePath.Text = dialog.FileName;
    }
}

private void btnBrowseSteamCmd_Click(object? sender, EventArgs e)
{
    using OpenFileDialog dialog = new();
    dialog.Filter = "SteamCMD Executable|steamcmd.exe";
    dialog.InitialDirectory = AppDomain.CurrentDomain.BaseDirectory; // Start in ServerManager.exe directory
    if (dialog.ShowDialog(this) == DialogResult.OK)
    {
        txtSteamCmdPath.Text = dialog.FileName;
    }
}

private void btnSave_Click(object? sender, EventArgs e)
{
    if (!string.IsNullOrWhiteSpace(txtExePath.Text) && !File.Exists(txtExePath.Text))
    {
        MessageBox.Show("Please select a valid .exe file or leave empty.", "Invalid Exe Path", MessageBoxButtons.OK, MessageBoxIcon.Error);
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
                MessageBox.Show($"The config file '{configFile}' does not exist in the .exe's directory ({exeDir}).", "Invalid Config File", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
        }
    }

    if (numRestartDelay.Value <= 0)
    {
        MessageBox.Show("Restart delay must be a positive number.", "Invalid Restart Delay", MessageBoxButtons.OK, MessageBoxIcon.Error);
        return;
    }

    try
    {
        bool exePathChanged = _config.ExePath != txtExePath.Text;
        _config.ExePath = txtExePath.Text ?? string.Empty;
        _config.LaunchOptions = txtLaunchOptions.Text ?? string.Empty;
        _config.RestartDelaySeconds = (int)numRestartDelay.Value;
        _config.AppID = (int)numAppID.Value;
        _config.SteamCmdPath = txtSteamCmdPath.Text ?? string.Empty;
        _config.EnableLogging = chkEnableLogging.Checked;
        if (exePathChanged)
        {
            _config.LastStartedPID = 0; // Reset PID if ExePath changes
        }
        string json = JsonSerializer.Serialize(_config, new JsonSerializerOptions { WriteIndented = true });
        File.WriteAllText(_configPath, json);
        MessageBox.Show("Settings saved successfully.", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
        DialogResult = DialogResult.OK;
        Close();
    }
    catch (Exception ex)
    {
        MessageBox.Show($"Error saving settings: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        chkEnableLogging.Checked = false;
    }
}
        private void btnCancel_Click(object? sender, EventArgs e)
        {
            DialogResult = DialogResult.Cancel;
            Close();
        }
        
        private void chkEnableLogging_CheckedChanged(object? sender, EventArgs e)
        {
            _config.EnableLogging = chkEnableLogging.Checked;
            string json = JsonSerializer.Serialize(_config, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(_configPath, json);
        }
        
        private string ExtractConfigFile(string launchOptions)
        {
            const string configFlag = "-configfile=";
            int index = launchOptions.IndexOf(configFlag, StringComparison.OrdinalIgnoreCase);
            if (index == -1) return string.Empty;

            int start = index + configFlag.Length;
            int end = launchOptions.IndexOf(' ', start);
            return end == -1 ? launchOptions[start..] : launchOptions[start..end];
        }
    }
}