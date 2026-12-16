using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace ServerManager;

static class Program
{
    private static Mutex? _instanceMutex;
    private static bool _ownsInstanceMutex;

    // Attach to the console that launched us (PowerShell, cmd). A WinForms exe has none of its own.
    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool AttachConsole(int dwProcessId);

    private const int AttachParentProcess = -1;

    /// <summary>
    ///  The main entry point for the application.
    /// </summary>
    [STAThread]
    static int Main(string[] args)
    {
        // Flags talk to the copy that is already open. They must not take the single-instance lock.
        if (TryGetCommand(args, out string command))
            return RunCommand(command);

        ApplicationConfiguration.Initialize();

        if (!TryTakeInstanceLock())
        {
            MessageBox.Show(
                "Server Manager is already running for this folder.\n\nClose the other copy first so they don't both control the same server.",
                "Server Manager",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
            return 1;
        }

        // Fresh log for this run. The previous file is kept as ServerManager_log.prev.txt.
        // Do this only after we own the lock, so a second copy cannot wipe the open window's log.
        AppLog.BeginSession();
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (_, e) => AppLog.Error("App", "Unhandled UI exception.", e.Exception);
        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
        {
            if (e.ExceptionObject is Exception ex)
                AppLog.Error("App", "Unhandled exception. Terminating=" + e.IsTerminating + ".", ex);
            else
                AppLog.Error("App", "Unhandled exception: " + e.ExceptionObject);
        };

        try
        {
            Application.Run(new Form1());
            return 0;
        }
        finally
        {
            if (_ownsInstanceMutex)
            {
                _instanceMutex?.ReleaseMutex();
                _instanceMutex?.Dispose();
            }
        }
    }

    // --status, --start, --stop, --restart, --update. Anything else with -- is a usage error.
    private static bool TryGetCommand(string[] args, out string command)
    {
        command = string.Empty;
        // --console saveworld   or   --console "say hello"
        if (args.Length >= 2 && args[0].Equals("--console", StringComparison.OrdinalIgnoreCase))
        {
            command = "console " + string.Join(' ', args.Skip(1));
            return true;
        }

        if (args.Length != 1 || !args[0].StartsWith('-'))
            return false;

        command = args[0].Trim().ToLowerInvariant() switch
        {
            "--status" => "status",
            "--start" => "start",
            "--stop" => "stop",
            "--restart" => "restart",
            "--update" => "update",
            "--players" => "players",
            "--help" or "-h" or "/?" => "help",
            _ => "unknown"
        };
        return true;
    }

    private static int RunCommand(string command)
    {
        AttachToParentConsole();

        if (command == "help")
        {
            Console.WriteLine("ServerManager.exe");
            Console.WriteLine("  (no arguments)  open the window");
            Console.WriteLine("  --status        print status JSON");
            Console.WriteLine("  --start         start the server");
            Console.WriteLine("  --stop          stop the server");
            Console.WriteLine("  --restart       stop, wait, then start");
            Console.WriteLine("  --update        SteamCMD update");
            Console.WriteLine("  --players       list online players");
            Console.WriteLine("  --console TEXT  telnet command, or a Palworld announcement");
            return 0;
        }

        if (command == "unknown")
        {
            Console.WriteLine("{\"ok\":false,\"message\":\"Unknown argument. Use --status, --players, --start, --stop, --restart, --update, or --console.\"}");
            return 1;
        }

        if (!LocalControl.TrySend(command, out string json, out string failure))
        {
            Console.WriteLine(JsonSerializer.Serialize(new { ok = false, message = failure }));
            Console.Out.Flush();
            return 1;
        }

        Console.WriteLine(json);
        Console.Out.Flush();
        try
        {
            using JsonDocument doc = JsonDocument.Parse(json);
            if (doc.RootElement.TryGetProperty("ok", out JsonElement ok) && ok.ValueKind == JsonValueKind.True)
                return 0;
        }
        catch (JsonException)
        {
            // Printed the text we got. Treat it as a failure.
        }

        return 1;
    }

    private static void AttachToParentConsole()
    {
        if (!AttachConsole(AttachParentProcess))
            return;

        try
        {
            Console.SetOut(new StreamWriter(Console.OpenStandardOutput()) { AutoFlush = true });
            Console.SetError(new StreamWriter(Console.OpenStandardError()) { AutoFlush = true });
        }
        catch (IOException)
        {
            // No console to write to. The status file and the local API still work.
        }
    }

    // One instance per program folder. The config file lives in that folder,
    // so a second copy would fight over the same server and the same saved PID.
    private static bool TryTakeInstanceLock()
    {
        string folder = AppDomain.CurrentDomain.BaseDirectory
            .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
            .ToLowerInvariant();

        // A mutex name cannot contain a path, so use a hash of the folder.
        string name = @"Global\ServerManager_" + Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(folder)));

        try
        {
            _instanceMutex = new Mutex(false, name);
        }
        catch (UnauthorizedAccessException)
        {
            return false;
        }

        try
        {
            _ownsInstanceMutex = _instanceMutex.WaitOne(TimeSpan.Zero);
            return _ownsInstanceMutex;
        }
        catch (AbandonedMutexException)
        {
            // The previous copy crashed and left the lock behind. We own it now.
            _ownsInstanceMutex = true;
            return true;
        }
    }
}
