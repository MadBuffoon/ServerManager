using System.Security.Cryptography;
using System.Text;

namespace ServerManager;

static class Program
{
    private static Mutex? _instanceMutex;
    private static bool _ownsInstanceMutex;

    /// <summary>
    ///  The main entry point for the application.
    /// </summary>
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();

        if (!TryTakeInstanceLock())
        {
            MessageBox.Show(
                "Server Manager is already running for this folder.\n\nClose the other copy first so they don't both control the same server.",
                "Server Manager",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
            return;
        }

        try
        {
            Application.Run(new Form1());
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
