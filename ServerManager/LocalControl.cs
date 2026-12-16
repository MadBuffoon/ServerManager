using System.IO.Pipes;
using System.Security.Cryptography;
using System.Text;

namespace ServerManager
{
    // The window listens on a named pipe. Command-line flags connect to that pipe.
    // A pipe does not need a port, so --status works even when the HTTP API is off.
    static class LocalControl
    {
        public static string PipeName { get; } = "ServerManager_" + FolderHash();

        public static bool TrySend(string command, out string json)
        {
            json = string.Empty;
            try
            {
                using var pipe = new NamedPipeClientStream(".", PipeName, PipeDirection.InOut);
                pipe.Connect(2000);

                using var writer = new StreamWriter(pipe, Encoding.UTF8, leaveOpen: true) { AutoFlush = true };
                using var reader = new StreamReader(pipe, Encoding.UTF8, leaveOpen: true);
                writer.WriteLine(command);
                json = reader.ReadToEnd();
                return !string.IsNullOrWhiteSpace(json);
            }
            catch (Exception)
            {
                // Timeout, or nothing is listening. The caller explains that.
                return false;
            }
        }

        // Same idea as the single-instance lock: one pipe per program folder.
        private static string FolderHash()
        {
            string folder = AppDomain.CurrentDomain.BaseDirectory
                .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
                .ToLowerInvariant();
            return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(folder)));
        }
    }
}
