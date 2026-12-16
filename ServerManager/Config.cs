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
        // Kept so old config files still load. It does not turn the log file on or off.
        // The file is always written. See AppLog.
        public bool EnableLogging { get; set; } = true;
        // 0 means the local API is off. 8790 is a good port to turn it on.
        public int ApiPort { get; set; } = 0;
        // If this is not empty, HTTP calls must send the header X-Api-Token.
        public string ApiToken { get; set; } = string.Empty;

        // Optional telnet console used to save and shut a game down cleanly. Off unless turned on.
        public bool TelnetEnabled { get; set; } = false;
        public string TelnetHost { get; set; } = "127.0.0.1";
        public int TelnetPort { get; set; } = 8081;
        public string TelnetPassword { get; set; } = string.Empty;
        // Sent in order, before TelnetShutdownCommand. One command per entry. Example for 7 Days to Die: saveworld.
        public List<string> TelnetCommands { get; set; } = new();
        public string TelnetShutdownCommand { get; set; } = "shutdown";
        // How long to wait for the game to exit after the telnet shutdown command. Big worlds can be slow.
        public int TelnetShutdownWaitSeconds { get; set; } = 60;
    }
}