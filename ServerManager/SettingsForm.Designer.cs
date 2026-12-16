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
    btnSave.Location = new Point(150, 560);
    btnSave.Size = new Size(75, 23);
    btnSave.Text = "Save";
    btnSave.Click += btnSave_Click;
    btnSave.Anchor = AnchorStyles.Top | AnchorStyles.Left;
    // 
    // btnCancel
    // 
    btnCancel.Location = new Point(250, 560);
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
    chkTelnet.Location = new Point(180, 270);
    chkTelnet.Size = new Size(20, 20);
    chkTelnet.Name = "chkTelnet";
    chkTelnet.Anchor = AnchorStyles.Top | AnchorStyles.Left;
    // 
    // labelTelnet
    // 
    labelTelnet.Location = new Point(20, 268);
    labelTelnet.Size = new Size(150, 23);
    labelTelnet.Text = "Telnet shutdown:";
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
    btnTestTelnet.Location = new Point(180, 523);
    btnTestTelnet.Size = new Size(120, 23);
    btnTestTelnet.Text = "Test connection";
    btnTestTelnet.Name = "btnTestTelnet";
    btnTestTelnet.Click += btnTestTelnet_Click;
    btnTestTelnet.Anchor = AnchorStyles.Top | AnchorStyles.Left;
    // 
    // SettingsForm
    // 
    AutoScaleDimensions = new SizeF(7F, 15F);
    AutoScaleMode = AutoScaleMode.Font;
    AutoScroll = true;
    ClientSize = new Size(520, 600);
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
    Controls.Add(btnTestTelnet);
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

    }
}