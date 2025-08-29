namespace ServerManager
{
    public class Config
    {
        public string ExePath { get; set; } = string.Empty;
        public string LaunchOptions { get; set; } = string.Empty;
        public int RestartDelaySeconds { get; set; } = 10;
        public int LastStartedPID { get; set; } = 0;
        public bool AutoRestart { get; set; } = true;
        public int AppID { get; set; } = 0; // New field for Steam App ID
        public string SteamCmdPath { get; set; } = string.Empty; // New field for steamcmd.exe path
    }
}