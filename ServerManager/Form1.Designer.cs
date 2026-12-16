namespace ServerManager
{
    partial class Form1
    {
        private System.ComponentModel.IContainer components = null;

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                components?.Dispose();
                _monitorTimer.Stop();
                _monitorTimer.Dispose();
                _uiTimer.Stop();
                _uiTimer.Dispose();
            }
            base.Dispose(disposing);
        }

        private void InitializeComponent()
        
{
    components = new System.ComponentModel.Container();
    btnSettings = new Button();
    btnUpdate = new Button();
    btnToggle = new Button();
    pnlStatus = new Panel();
    chkAutoRestart = new CheckBox();
    labelAutoRestart = new Label();
    txtLog = new TextBox();
    lblUptime = new Label();
    lblExePath = new Label();
    SuspendLayout();
    // 
    // btnSettings
    // 
    btnSettings.Location = new Point(12, 12);
    btnSettings.Size = new Size(75, 23);
    btnSettings.Text = "Settings";
    btnSettings.Click += btnSettings_Click;
    btnSettings.Anchor = AnchorStyles.Top | AnchorStyles.Left;
    // 
    // btnUpdate
    // 
    btnUpdate.Location = new Point(100, 12);
    btnUpdate.Size = new Size(75, 23);
    btnUpdate.Text = "Update";
    btnUpdate.Click += btnUpdate_Click;
    btnUpdate.Anchor = AnchorStyles.Top | AnchorStyles.Left;
    // 
    // btnToggle
    // 
    btnToggle.Location = new Point(558, 271);
    btnToggle.Size = new Size(110, 46);
    btnToggle.Text = "Start";
    btnToggle.Click += btnToggle_Click;
    btnToggle.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
    // 
    // pnlStatus
    // 
    pnlStatus.Location = new Point(506, 271);
    pnlStatus.Size = new Size(46, 46);
    pnlStatus.BackColor = Color.Red;
    pnlStatus.Name = "pnlStatus";
    pnlStatus.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
    // 
    // chkAutoRestart
    // 
    chkAutoRestart.Location = new Point(442, 290);
    chkAutoRestart.Size = new Size(20, 20);
    chkAutoRestart.Name = "chkAutoRestart";
    chkAutoRestart.Text = "";
    chkAutoRestart.CheckedChanged += chkAutoRestart_CheckedChanged;
    chkAutoRestart.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
    // 
    // labelAutoRestart
    // 
    labelAutoRestart.Location = new Point(412, 267);
    labelAutoRestart.Size = new Size(80, 23);
    labelAutoRestart.Text = "Auto Restart";
    labelAutoRestart.TextAlign = ContentAlignment.MiddleCenter;
    labelAutoRestart.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
    // 
    // txtLog
    // 
    txtLog.Location = new Point(12, 40);
    txtLog.Multiline = true;
    txtLog.ReadOnly = true;
    txtLog.ScrollBars = ScrollBars.Vertical;
    txtLog.Size = new Size(610, 215);
    txtLog.Name = "txtLog";
    txtLog.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
    
    // 
    // lblUptime
    // 
    lblUptime.Location = new Point(12, 260);
    lblUptime.Size = new Size(200, 23);
    lblUptime.Text = "Uptime: 00:00:00";
    lblUptime.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
    // 
    // lblExePath
    // 
    lblExePath.Location = new Point(12, 283);
    lblExePath.Size = new Size(200, 23);
    lblExePath.Text = "Not set";
    lblExePath.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
    // 
    // Form1
    // 
    AutoScaleDimensions = new SizeF(7F, 15F);
    AutoScaleMode = AutoScaleMode.Font;
    ClientSize = new Size(680, 320);
    MinimumSize = new Size(560, 360);
    FormBorderStyle = FormBorderStyle.Sizable;
    Controls.Add(btnUpdate);
    Controls.Add(labelAutoRestart);
    Controls.Add(chkAutoRestart);
    Controls.Add(pnlStatus);
    Controls.Add(btnToggle);
    Controls.Add(lblExePath);
    Controls.Add(lblUptime);
    Controls.Add(txtLog);
    Controls.Add(btnSettings);
    Name = "Form1";
    Text = "Server Manager";
    ResumeLayout(false);
    PerformLayout();
    
}
        private Button btnSettings;
        private Button btnUpdate;
        private Button btnToggle;
        private Panel pnlStatus;
        private CheckBox chkAutoRestart;
        private Label labelAutoRestart;
        private TextBox txtLog;
        private Label lblUptime;
        private Label lblExePath;

    }
}