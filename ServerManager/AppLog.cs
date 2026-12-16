using System.Text;

namespace ServerManager
{
    // One log file for the whole app. The file is always written.
    // Each line looks like: 2026-12-16 14:03:01.234 [INFO] [Server] Started PID 1200.
    internal static class AppLog
    {
        private static readonly object Gate = new();
        private static readonly string DirectoryPath = AppDomain.CurrentDomain.BaseDirectory;
        private static readonly string LogPath = Path.Combine(DirectoryPath, "ServerManager_log.txt");
        private static readonly string PreviousPath = Path.Combine(DirectoryPath, "ServerManager_log.prev.txt");

        // The window sets this so the same line can appear in the text box. DEBUG stays in the file only.
        public static Action<string, string>? ShowOnScreen;

        public static void Info(string area, string message) => Write("INFO", area, message);
        public static void Warn(string area, string message) => Write("WARN", area, message);
        public static void Debug(string area, string message) => Write("DEBUG", area, message);

        public static void Error(string area, string message, Exception? ex = null)
        {
            Write("ERROR", area, message);
            if (ex == null)
                return;

            // ToString() includes the message, the stack, and any inner exceptions.
            foreach (string line in ex.ToString().Split(new[] { "\r\n", "\n" }, StringSplitOptions.None))
                Write("ERROR", area, line);
        }

        public static void Write(string level, string area, string message)
        {
            string safeArea = string.IsNullOrWhiteSpace(area) ? "App" : area.Trim();
            string safeMessage = message ?? string.Empty;
            string line = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} [{level}] [{safeArea}] {safeMessage}";

            lock (Gate)
            {
                try
                {
                    using var stream = new FileStream(
                        LogPath,
                        FileMode.Append,
                        FileAccess.Write,
                        FileShare.Read,
                        4096,
                        FileOptions.WriteThrough);
                    using var writer = new StreamWriter(stream, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
                    writer.WriteLine(line);
                    writer.Flush();
                    stream.Flush(flushToDisk: true);
                }
                catch (Exception ex)
                {
                    // Cannot write the file. Still try to show the problem on screen.
                    line += " (log file write failed: " + ex.Message + ")";
                }
            }

            try
            {
                ShowOnScreen?.Invoke(level, line);
            }
            catch (Exception)
            {
                // The window is closing. The file already has the line.
            }
        }

        // Called once, when the window is about to open. A command-line flag must not call this.
        public static void BeginSession()
        {
            lock (Gate)
            {
                try
                {
                    if (File.Exists(LogPath))
                    {
                        if (File.Exists(PreviousPath))
                            File.Delete(PreviousPath);
                        File.Move(LogPath, PreviousPath);
                    }

                    using var created = new FileStream(LogPath, FileMode.Create, FileAccess.Write, FileShare.Read);
                }
                catch (Exception)
                {
                    // If rotation fails we still append to whatever file is there.
                }
            }
        }

        public static string[] ReadTail(int lines)
        {
            lock (Gate)
            {
                if (!File.Exists(LogPath))
                    return Array.Empty<string>();

                using var stream = new FileStream(LogPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
                using var reader = new StreamReader(stream);
                string[] all = reader.ReadToEnd().Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries);
                if (all.Length <= lines)
                    return all;
                return all[^lines..];
            }
        }

        public static string MaskToken(string? token)
        {
            if (string.IsNullOrEmpty(token))
                return "(not set)";
            return $"(set, {token.Length} characters)";
        }
    }
}
