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

        public static bool TrySend(string command, out string json, out string failure)
        {
            json = string.Empty;
            failure = string.Empty;
            try
            {
                using var pipe = new NamedPipeClientStream(".", PipeName, PipeDirection.InOut);
                try
                {
                    // Only the connect is timed. Stop and update can take a long time, and the reply wait must not give up.
                    pipe.Connect(5000);
                }
                catch (TimeoutException)
                {
                    failure = "Server Manager is not running for this folder.";
                    return false;
                }

                // One line in, one line out. Do not wait for the pipe to close:
                // the window closing it makes Read throw and the JSON reply is lost.
                WriteLine(pipe, command);
                json = ReadLine(pipe);
                if (string.IsNullOrWhiteSpace(json))
                {
                    failure = "Server Manager did not send a reply.";
                    return false;
                }

                return true;
            }
            catch (Exception ex)
            {
                failure = ex.Message;
                return false;
            }
        }

        // Raw bytes, not StreamReader. A StreamReader reads ahead into its own buffer and can swallow the reply.
        internal static void WriteLine(PipeStream pipe, string text)
        {
            byte[] bytes = Encoding.UTF8.GetBytes(text + "\n");
            pipe.Write(bytes, 0, bytes.Length);
            pipe.Flush();
        }

        internal static async Task WriteLineAsync(PipeStream pipe, string text, CancellationToken token)
        {
            byte[] bytes = Encoding.UTF8.GetBytes(text + "\n");
            await pipe.WriteAsync(bytes, token);
            await pipe.FlushAsync(token);
        }

        internal static string ReadLine(PipeStream pipe)
        {
            using var buffer = new MemoryStream();
            int value;
            while ((value = pipe.ReadByte()) >= 0)
            {
                if (value == '\n')
                    break;
                if (value != '\r')
                    buffer.WriteByte((byte)value);
            }

            return Encoding.UTF8.GetString(buffer.ToArray());
        }

        internal static async Task<string> ReadLineAsync(PipeStream pipe, CancellationToken token)
        {
            using var buffer = new MemoryStream();
            var one = new byte[1];
            while (true)
            {
                int read = await pipe.ReadAsync(one, token);
                if (read == 0)
                    break;
                if (one[0] == (byte)'\n')
                    break;
                if (one[0] != (byte)'\r')
                    buffer.WriteByte(one[0]);
            }

            return Encoding.UTF8.GetString(buffer.ToArray());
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
