namespace ServerManager
{
    partial class SettingsForm
    {
        private System.ComponentModel.IContainer components = null;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        private void InitializeComponent()
{
    components = new System.ComponentModel.Container();
    txtExePath = new TextBox();
    btnBrowse = new Button();
    txtLaunchOptions = new TextBox();
    numRestartDelay = new NumericUpDown();
    numAppID = new NumericUpDown();
    txtSteamCmdPath = new TextBox();
    btnBrowseSteamCmd = new Button();
    btnSave = new Button();
    btnCancel = new Button();
    labelExePath = new Label();
    labelLaunchOptions = new Label();
    labelRestartDelay = new Label();
    labelAppID = new Label();
    labelSteamCmdPath = new Label();
    chkEnableLogging = new CheckBox();
    labelEnableLogging = new Label();
    numApiPort = new NumericUpDown();
    txtApiToken = new TextBox();
    labelApiPort = new Label();
    labelApiToken = new Label();
    chkTelnet = new CheckBox();
    labelTelnet = new Label();
    cmbShutdown = new ComboBox();
    txtTelnetHost = new TextBox();
    labelTelnetHost = new Label();
    numTelnetPort = new NumericUpDown();
    labelTelnetPort = new Label();
    txtTelnetPassword = new TextBox();
    labelTelnetPassword = new Label();
    txtTelnetCommands = new TextBox();
    labelTelnetCommands = new Label();
    txtTelnetShutdown = new TextBox();
    labelTelnetShutdown = new Label();
    numTelnetWait = new NumericUpDown();
    labelTelnetWait = new Label();
    btnTestTelnet = new Button();
    txtTelnetPlayers = new TextBox();
    labelTelnetPlayers = new Label();
    chkPalworldIni = new CheckBox();
    labelPalworldIni = new Label();
    txtPalworldHost = new TextBox();
    labelPalworldHost = new Label();
    numPalworldPort = new NumericUpDown();
    labelPalworldPort = new Label();
    txtPalworldPassword = new TextBox();
    labelPalworldPassword = new Label();
    numPalworldWait = new NumericUpDown();
    labelPalworldWait = new Label();
    txtPalworldMessage = new TextBox();
    labelPalworldMessage = new Label();
    btnTestPalworld = new Button();
    SuspendLayout();
    // 
    // txtExePath
    // 
    txtExePath.Location = new Point(100, 20);
    txtExePath.Size = new Size(300, 23);
    txtExePath.Name = "txtExePath";
    txtExePath.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
    // 
    // btnBrowse
    // 
    btnBrowse.Location = new Point(410, 20);
    btnBrowse.Size = new Size(75, 23);
    btnBrowse.Text = "Browse";
    btnBrowse.Click += btnBrowse_Click;
    btnBrowse.Anchor = AnchorStyles.Top | AnchorStyles.Right;
    // 
    // txtLaunchOptions
    // 
    txtLaunchOptions.Location = new Point(100, 50);
    txtLaunchOptions.Size = new Size(300, 23);
    txtLaunchOptions.Name = "txtLaunchOptions";
    txtLaunchOptions.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
    // 
    // numRestartDelay
    // 
    numRestartDelay.Location = new Point(100, 80);
    numRestartDelay.Size = new Size(100, 23);
    numRestartDelay.Minimum = 1;
    numRestartDelay.Maximum = 3600;
    numRestartDelay.Name = "numRestartDelay";
    numRestartDelay.Anchor = AnchorStyles.Top | AnchorStyles.Left;
    // 
    // numAppID
    // 
    numAppID.Location = new Point(100, 110);
    numAppID.Size = new Size(100, 23);
    numAppID.Minimum = 0;
    numAppID.Maximum = 9999999;
    numAppID.Name = "numAppID";
    numAppID.Anchor = AnchorStyles.Top | AnchorStyles.Left;
    // 
    // txtSteamCmdPath
    // 
    txtSteamCmdPath.Location = new Point(100, 140);
    txtSteamCmdPath.Size = new Size(300, 23);
    txtSteamCmdPath.Name = "txtSteamCmdPath";
    txtSteamCmdPath.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
    // 
    // btnBrowseSteamCmd
    // 
    btnBrowseSteamCmd.Location = new Point(410, 140);
    btnBrowseSteamCmd.Size = new Size(75, 23);
    btnBrowseSteamCmd.Text = "Browse";
    btnBrowseSteamCmd.Click += btnBrowseSteamCmd_Click;
    btnBrowseSteamCmd.Anchor = AnchorStyles.Top | AnchorStyles.Right;
    // 
    // chkEnableLogging
    // 
    chkEnableLogging.Location = new Point(165, 170);
    chkEnableLogging.Enabled = false;
    chkEnableLogging.Size = new Size(20, 20);
    chkEnableLogging.Name = "chkEnableLogging";
    chkEnableLogging.Text = "";
    chkEnableLogging.Anchor = AnchorStyles.Top | AnchorStyles.Left;
    // 
    // labelEnableLogging
    // 
    labelEnableLogging.Location = new Point(20, 170);
    labelEnableLogging.Size = new Size(140, 23);
    labelEnableLogging.Text = "Log file (always on)";
    labelEnableLogging.Anchor = AnchorStyles.Top | AnchorStyles.Left;
    // 
    // btnSave
    // 
    btnSave.Location = new Point(150, 810);
    btnSave.Size = new Size(75, 23);
    btnSave.Text = "Save";
    btnSave.Click += btnSave_Click;
    btnSave.Anchor = AnchorStyles.Top | AnchorStyles.Left;
    // 
    // btnCancel
    // 
    btnCancel.Location = new Point(250, 810);
    btnCancel.Size = new Size(75, 23);
    btnCancel.Text = "Cancel";
    btnCancel.Click += btnCancel_Click;
    btnCancel.Anchor = AnchorStyles.Top | AnchorStyles.Left;
    // 
    // labelExePath
    // 
    labelExePath.Location = new Point(20, 20);
    labelExePath.Size = new Size(70, 23);
    labelExePath.Text = "Exe Path:";
    labelExePath.Anchor = AnchorStyles.Top | AnchorStyles.Left;
    // 
    // labelLaunchOptions
    // 
    labelLaunchOptions.Location = new Point(20, 50);
    labelLaunchOptions.Size = new Size(70, 23);
    labelLaunchOptions.Text = "Launch Options:";
    labelLaunchOptions.Anchor = AnchorStyles.Top | AnchorStyles.Left;
    // 
    // labelRestartDelay
    // 
    labelRestartDelay.Location = new Point(20, 80);
    labelRestartDelay.Size = new Size(70, 23);
    labelRestartDelay.Text = "Restart Delay:";
    labelRestartDelay.Anchor = AnchorStyles.Top | AnchorStyles.Left;
    // 
    // labelAppID
    // 
    labelAppID.Location = new Point(20, 110);
    labelAppID.Size = new Size(70, 23);
    labelAppID.Text = "App ID:";
    labelAppID.Anchor = AnchorStyles.Top | AnchorStyles.Left;
    // 
    // labelSteamCmdPath
    // 
    labelSteamCmdPath.Location = new Point(20, 140);
    labelSteamCmdPath.Size = new Size(70, 23);
    labelSteamCmdPath.Text = "SteamCMD Path:";
    labelSteamCmdPath.Anchor = AnchorStyles.Top | AnchorStyles.Left;
    // 
    // numApiPort
    // 
    numApiPort.Location = new Point(100, 200);
    numApiPort.Size = new Size(100, 23);
    numApiPort.Minimum = 0;
    numApiPort.Maximum = 65535;
    numApiPort.Name = "numApiPort";
    numApiPort.Anchor = AnchorStyles.Top | AnchorStyles.Left;
    // 
    // txtApiToken
    // 
    txtApiToken.Location = new Point(100, 230);
    txtApiToken.Size = new Size(300, 23);
    txtApiToken.Name = "txtApiToken";
    txtApiToken.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
    // 
    // labelApiPort
    // 
    labelApiPort.Location = new Point(20, 200);
    labelApiPort.Size = new Size(70, 23);
    labelApiPort.Text = "API port:";
    labelApiPort.Anchor = AnchorStyles.Top | AnchorStyles.Left;
    // 
    // labelApiToken
    // 
    labelApiToken.Location = new Point(20, 230);
    labelApiToken.Size = new Size(70, 23);
    labelApiToken.Text = "API token:";
    labelApiToken.Anchor = AnchorStyles.Top | AnchorStyles.Left;
    // 
    // chkTelnet
    // 
    chkTelnet.Visible = false;
    chkTelnet.Location = new Point(180, 270);
    chkTelnet.Size = new Size(20, 20);
    chkTelnet.Name = "chkTelnet";
    chkTelnet.Anchor = AnchorStyles.Top | AnchorStyles.Left;
    // 
    // cmbShutdown
    // 
    cmbShutdown.Location = new Point(180, 268);
    cmbShutdown.Size = new Size(180, 23);
    cmbShutdown.DropDownStyle = ComboBoxStyle.DropDownList;
    cmbShutdown.Items.AddRange(new object[] { "None", "Telnet", "Palworld REST API" });
    cmbShutdown.SelectedIndex = 0;
    cmbShutdown.Name = "cmbShutdown";
    cmbShutdown.Anchor = AnchorStyles.Top | AnchorStyles.Left;
    // 
    // labelTelnet
    // 
    labelTelnet.Location = new Point(20, 268);
    labelTelnet.Size = new Size(150, 23);
    labelTelnet.Text = "Shutdown method:";
    labelTelnet.Anchor = AnchorStyles.Top | AnchorStyles.Left;
    // 
    // txtTelnetHost
    // 
    txtTelnetHost.Location = new Point(180, 300);
    txtTelnetHost.Size = new Size(160, 23);
    txtTelnetHost.Name = "txtTelnetHost";
    txtTelnetHost.Anchor = AnchorStyles.Top | AnchorStyles.Left;
    // 
    // labelTelnetHost
    // 
    labelTelnetHost.Location = new Point(20, 300);
    labelTelnetHost.Size = new Size(150, 23);
    labelTelnetHost.Text = "Telnet host:";
    labelTelnetHost.Anchor = AnchorStyles.Top | AnchorStyles.Left;
    // 
    // numTelnetPort
    // 
    numTelnetPort.Location = new Point(400, 300);
    numTelnetPort.Size = new Size(80, 23);
    numTelnetPort.Minimum = 1;
    numTelnetPort.Maximum = 65535;
    numTelnetPort.Value = 8081;
    numTelnetPort.Name = "numTelnetPort";
    numTelnetPort.Anchor = AnchorStyles.Top | AnchorStyles.Left;
    // 
    // labelTelnetPort
    // 
    labelTelnetPort.Location = new Point(350, 300);
    labelTelnetPort.Size = new Size(45, 23);
    labelTelnetPort.Text = "Port:";
    labelTelnetPort.Anchor = AnchorStyles.Top | AnchorStyles.Left;
    // 
    // txtTelnetPassword
    // 
    txtTelnetPassword.Location = new Point(180, 330);
    txtTelnetPassword.Size = new Size(300, 23);
    txtTelnetPassword.Name = "txtTelnetPassword";
    txtTelnetPassword.UseSystemPasswordChar = true;
    txtTelnetPassword.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
    // 
    // labelTelnetPassword
    // 
    labelTelnetPassword.Location = new Point(20, 330);
    labelTelnetPassword.Size = new Size(150, 23);
    labelTelnetPassword.Text = "Telnet password:";
    labelTelnetPassword.Anchor = AnchorStyles.Top | AnchorStyles.Left;
    // 
    // txtTelnetCommands
    // 
    txtTelnetCommands.Location = new Point(180, 383);
    txtTelnetCommands.Size = new Size(300, 70);
    txtTelnetCommands.Multiline = true;
    txtTelnetCommands.ScrollBars = ScrollBars.Vertical;
    txtTelnetCommands.Name = "txtTelnetCommands";
    txtTelnetCommands.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
    // 
    // labelTelnetCommands
    // 
    labelTelnetCommands.Location = new Point(20, 360);
    labelTelnetCommands.Size = new Size(460, 23);
    labelTelnetCommands.Text = "Commands before shutdown (one per line):";
    labelTelnetCommands.Anchor = AnchorStyles.Top | AnchorStyles.Left;
    // 
    // txtTelnetShutdown
    // 
    txtTelnetShutdown.Location = new Point(180, 463);
    txtTelnetShutdown.Size = new Size(160, 23);
    txtTelnetShutdown.Name = "txtTelnetShutdown";
    txtTelnetShutdown.Anchor = AnchorStyles.Top | AnchorStyles.Left;
    // 
    // labelTelnetShutdown
    // 
    labelTelnetShutdown.Location = new Point(20, 463);
    labelTelnetShutdown.Size = new Size(150, 23);
    labelTelnetShutdown.Text = "Shutdown command:";
    labelTelnetShutdown.Anchor = AnchorStyles.Top | AnchorStyles.Left;
    // 
    // numTelnetWait
    // 
    numTelnetWait.Location = new Point(180, 493);
    numTelnetWait.Size = new Size(80, 23);
    numTelnetWait.Minimum = 1;
    numTelnetWait.Maximum = 3600;
    numTelnetWait.Value = 60;
    numTelnetWait.Name = "numTelnetWait";
    numTelnetWait.Anchor = AnchorStyles.Top | AnchorStyles.Left;
    // 
    // labelTelnetWait
    // 
    labelTelnetWait.Location = new Point(20, 493);
    labelTelnetWait.Size = new Size(150, 23);
    labelTelnetWait.Text = "Wait for exit (seconds):";
    labelTelnetWait.Anchor = AnchorStyles.Top | AnchorStyles.Left;
    // 
    // btnTestTelnet
    // 
    txtTelnetPlayers.Location = new Point(180, 523);
    txtTelnetPlayers.Size = new Size(160, 23);
    txtTelnetPlayers.Name = "txtTelnetPlayers";
    txtTelnetPlayers.Anchor = AnchorStyles.Top | AnchorStyles.Left;
    // 
    // labelTelnetPlayers
    // 
    labelTelnetPlayers.Location = new Point(20, 523);
    labelTelnetPlayers.Size = new Size(150, 23);
    labelTelnetPlayers.Text = "Telnet players command:";
    labelTelnetPlayers.Anchor = AnchorStyles.Top | AnchorStyles.Left;
    // 
    // btnTestTelnet
    // 
    btnTestTelnet.Location = new Point(180, 553);
    btnTestTelnet.Size = new Size(120, 23);
    btnTestTelnet.Text = "Test connection";
    btnTestTelnet.Name = "btnTestTelnet";
    btnTestTelnet.Click += btnTestTelnet_Click;
    btnTestTelnet.Anchor = AnchorStyles.Top | AnchorStyles.Left;
    // 
    // chkPalworldIni
    // 
    chkPalworldIni.Location = new Point(180, 600);
    chkPalworldIni.Size = new Size(20, 20);
    chkPalworldIni.Name = "chkPalworldIni";
    chkPalworldIni.Checked = true;
    chkPalworldIni.Anchor = AnchorStyles.Top | AnchorStyles.Left;
    // 
    // labelPalworldIni
    // 
    labelPalworldIni.Location = new Point(20, 598);
    labelPalworldIni.Size = new Size(155, 36);
    labelPalworldIni.Text = "Read Palworld port and password from ini:";
    labelPalworldIni.Anchor = AnchorStyles.Top | AnchorStyles.Left;
    // 
    // txtPalworldHost
    // 
    txtPalworldHost.Location = new Point(180, 640);
    txtPalworldHost.Size = new Size(160, 23);
    txtPalworldHost.Name = "txtPalworldHost";
    txtPalworldHost.Anchor = AnchorStyles.Top | AnchorStyles.Left;
    // 
    // labelPalworldHost
    // 
    labelPalworldHost.Location = new Point(20, 640);
    labelPalworldHost.Size = new Size(150, 23);
    labelPalworldHost.Text = "Palworld REST host:";
    labelPalworldHost.Anchor = AnchorStyles.Top | AnchorStyles.Left;
    // 
    // numPalworldPort
    // 
    numPalworldPort.Location = new Point(400, 640);
    numPalworldPort.Size = new Size(80, 23);
    numPalworldPort.Minimum = 1;
    numPalworldPort.Maximum = 65535;
    numPalworldPort.Value = 8212;
    numPalworldPort.Name = "numPalworldPort";
    numPalworldPort.Anchor = AnchorStyles.Top | AnchorStyles.Left;
    // 
    // labelPalworldPort
    // 
    labelPalworldPort.Location = new Point(350, 640);
    labelPalworldPort.Size = new Size(45, 23);
    labelPalworldPort.Text = "Port:";
    labelPalworldPort.Anchor = AnchorStyles.Top | AnchorStyles.Left;
    // 
    // txtPalworldPassword
    // 
    txtPalworldPassword.Location = new Point(180, 670);
    txtPalworldPassword.Size = new Size(300, 23);
    txtPalworldPassword.Name = "txtPalworldPassword";
    txtPalworldPassword.UseSystemPasswordChar = true;
    txtPalworldPassword.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
    // 
    // labelPalworldPassword
    // 
    labelPalworldPassword.Location = new Point(20, 670);
    labelPalworldPassword.Size = new Size(150, 23);
    labelPalworldPassword.Text = "Admin password:";
    labelPalworldPassword.Anchor = AnchorStyles.Top | AnchorStyles.Left;
    // 
    // numPalworldWait
    // 
    numPalworldWait.Location = new Point(180, 700);
    numPalworldWait.Size = new Size(80, 23);
    numPalworldWait.Minimum = 1;
    numPalworldWait.Maximum = 600;
    numPalworldWait.Value = 15;
    numPalworldWait.Name = "numPalworldWait";
    numPalworldWait.Anchor = AnchorStyles.Top | AnchorStyles.Left;
    // 
    // labelPalworldWait
    // 
    labelPalworldWait.Location = new Point(20, 700);
    labelPalworldWait.Size = new Size(155, 32);
    labelPalworldWait.Text = "Shutdown warning (seconds):";
    labelPalworldWait.Anchor = AnchorStyles.Top | AnchorStyles.Left;
    // 
    // txtPalworldMessage
    // 
    txtPalworldMessage.Location = new Point(180, 740);
    txtPalworldMessage.Size = new Size(300, 23);
    txtPalworldMessage.Name = "txtPalworldMessage";
    txtPalworldMessage.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
    // 
    // labelPalworldMessage
    // 
    labelPalworldMessage.Location = new Point(20, 740);
    labelPalworldMessage.Size = new Size(150, 23);
    labelPalworldMessage.Text = "Warning message:";
    labelPalworldMessage.Anchor = AnchorStyles.Top | AnchorStyles.Left;
    // 
    // btnTestPalworld
    // 
    btnTestPalworld.Location = new Point(180, 773);
    btnTestPalworld.Size = new Size(140, 23);
    btnTestPalworld.Text = "Test Palworld API";
    btnTestPalworld.Name = "btnTestPalworld";
    btnTestPalworld.Click += btnTestPalworld_Click;
    btnTestPalworld.Anchor = AnchorStyles.Top | AnchorStyles.Left;
    // 
    // SettingsForm
    // 
    AutoScaleDimensions = new SizeF(7F, 15F);
    AutoScaleMode = AutoScaleMode.Font;
    AutoScroll = true;
    ClientSize = new Size(520, 860);
    MinimumSize = new Size(420, 500);
    FormBorderStyle = FormBorderStyle.Sizable;
    Controls.Add(labelSteamCmdPath);
    Controls.Add(btnBrowseSteamCmd);
    Controls.Add(txtSteamCmdPath);
    Controls.Add(labelAppID);
    Controls.Add(numAppID);
    Controls.Add(labelRestartDelay);
    Controls.Add(numRestartDelay);
    Controls.Add(labelExePath);
    Controls.Add(labelLaunchOptions);
    Controls.Add(txtExePath);
    Controls.Add(btnBrowse);
    Controls.Add(txtLaunchOptions);
    Controls.Add(labelEnableLogging);
    Controls.Add(chkEnableLogging);
    Controls.Add(labelApiPort);
    Controls.Add(numApiPort);
    Controls.Add(labelApiToken);
    Controls.Add(txtApiToken);
    Controls.Add(labelTelnet);
    Controls.Add(chkTelnet);
    Controls.Add(labelTelnetHost);
    Controls.Add(txtTelnetHost);
    Controls.Add(labelTelnetPort);
    Controls.Add(numTelnetPort);
    Controls.Add(labelTelnetPassword);
    Controls.Add(txtTelnetPassword);
    Controls.Add(labelTelnetCommands);
    Controls.Add(txtTelnetCommands);
    Controls.Add(labelTelnetShutdown);
    Controls.Add(txtTelnetShutdown);
    Controls.Add(labelTelnetWait);
    Controls.Add(numTelnetWait);
    Controls.Add(labelTelnetPlayers);
    Controls.Add(txtTelnetPlayers);
    Controls.Add(btnTestTelnet);
    Controls.Add(cmbShutdown);
    Controls.Add(labelPalworldIni);
    Controls.Add(chkPalworldIni);
    Controls.Add(labelPalworldHost);
    Controls.Add(txtPalworldHost);
    Controls.Add(labelPalworldPort);
    Controls.Add(numPalworldPort);
    Controls.Add(labelPalworldPassword);
    Controls.Add(txtPalworldPassword);
    Controls.Add(labelPalworldWait);
    Controls.Add(numPalworldWait);
    Controls.Add(labelPalworldMessage);
    Controls.Add(txtPalworldMessage);
    Controls.Add(btnTestPalworld);
    Controls.Add(btnSave);
    Controls.Add(btnCancel);
    Name = "SettingsForm";
    Text = "Settings";
    FormBorderStyle = FormBorderStyle.Sizable;
    MaximizeBox = false;
    MinimizeBox = false;
    StartPosition = FormStartPosition.CenterParent;
    ResumeLayout(false);
    PerformLayout();
}
        private TextBox txtExePath;
        private Button btnBrowse;
        private TextBox txtLaunchOptions;
        private NumericUpDown numRestartDelay;
        private NumericUpDown numAppID; // Added
        private TextBox txtSteamCmdPath; // Added
        private Button btnBrowseSteamCmd; // Added
        private Button btnSave;
        private Button btnCancel;
        private Label labelExePath;
        private Label labelLaunchOptions;
        private Label labelRestartDelay;
        private Label labelAppID; // Added
        private Label labelSteamCmdPath; // Added
        private CheckBox chkEnableLogging;
        private Label labelEnableLogging;
        private NumericUpDown numApiPort;
        private TextBox txtApiToken;
        private Label labelApiPort;
        private Label labelApiToken;
        private CheckBox chkTelnet;
        private Label labelTelnet;
        private TextBox txtTelnetHost;
        private Label labelTelnetHost;
        private NumericUpDown numTelnetPort;
        private Label labelTelnetPort;
        private TextBox txtTelnetPassword;
        private Label labelTelnetPassword;
        private TextBox txtTelnetCommands;
        private Label labelTelnetCommands;
        private TextBox txtTelnetShutdown;
        private Label labelTelnetShutdown;
        private NumericUpDown numTelnetWait;
        private Label labelTelnetWait;
        private Button btnTestTelnet;
        private ComboBox cmbShutdown;
        private TextBox txtTelnetPlayers;
        private Label labelTelnetPlayers;
        private CheckBox chkPalworldIni;
        private Label labelPalworldIni;
        private TextBox txtPalworldHost;
        private Label labelPalworldHost;
        private NumericUpDown numPalworldPort;
        private Label labelPalworldPort;
        private TextBox txtPalworldPassword;
        private Label labelPalworldPassword;
        private NumericUpDown numPalworldWait;
        private Label labelPalworldWait;
        private TextBox txtPalworldMessage;
        private Label labelPalworldMessage;
        private Button btnTestPalworld;

    }
}