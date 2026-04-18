namespace ServerManager
{
    public class Config
    {
        public string ExePath { get; set; } = string.Empty;
        public string LaunchOptions { get; set; } = string.Empty;
        public int RestartDelaySeconds { get; set; } = 10;
        public int LastStartedPID { get; set; } = 0;
        public DateTime StartTime { get; set; } = DateTime.MinValue;
        public bool AutoRestart { get; set; } = true;
        public int AppID { get; set; } = 0; // Steam App ID
        public string SteamCmdPath { get; set; } = string.Empty; // steamcmd.exe path
        public bool EnableLogging { get; set; } = false; // Disalbe logging by default
    }
}