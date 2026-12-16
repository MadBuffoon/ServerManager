using System.Diagnostics;
using System.Runtime.InteropServices;

namespace ServerManager
{
    // PalServer.exe keeps running and also starts PalServer-Win64-Shipping-Cmd.exe.
    // A stop is finished only when the launched process and every process it started have exited.
    internal static class ProcessTree
    {
        private const uint SnapshotProcesses = 2;

        public static async Task<bool> WaitUntilGoneAsync(Process root, TimeSpan timeout)
        {
            int rootId;
            try
            {
                rootId = root.Id;
            }
            catch (InvalidOperationException)
            {
                return true;
            }

            var watched = new HashSet<int> { rootId };
            DateTime deadline = DateTime.UtcNow + timeout;
            while (true)
            {
                RememberFamily(rootId, watched);
                if (watched.All(pid => !IsAlive(pid)))
                    return true;
                if (DateTime.UtcNow >= deadline)
                    return watched.All(pid => !IsAlive(pid));
                await Task.Delay(500);
            }
        }

        private static void RememberFamily(int rootId, HashSet<int> watched)
        {
            Dictionary<int, int> parentOf = SnapshotParents();
            if (parentOf.Count == 0)
                return;

            bool added = true;
            while (added)
            {
                added = false;
                foreach ((int pid, int parent) in parentOf)
                {
                    if (watched.Contains(parent) && watched.Add(pid))
                        added = true;
                }
            }
        }

        private static bool IsAlive(int pid)
        {
            try
            {
                using Process process = Process.GetProcessById(pid);
                return !process.HasExited;
            }
            catch (Exception)
            {
                return false;
            }
        }

        // pid -> parent pid. Empty if Windows will not give us the list.
        private static Dictionary<int, int> SnapshotParents()
        {
            var parents = new Dictionary<int, int>();
            IntPtr snapshot = CreateToolhelp32Snapshot(SnapshotProcesses, 0);
            if (snapshot == IntPtr.Zero || snapshot == new IntPtr(-1))
                return parents;

            try
            {
                var entry = new PROCESSENTRY32 { dwSize = (uint)Marshal.SizeOf<PROCESSENTRY32>() };
                if (!Process32First(snapshot, ref entry))
                    return parents;

                do
                {
                    parents[(int)entry.th32ProcessID] = (int)entry.th32ParentProcessID;
                    entry.dwSize = (uint)Marshal.SizeOf<PROCESSENTRY32>();
                }
                while (Process32Next(snapshot, ref entry));
            }
            finally
            {
                CloseHandle(snapshot);
            }

            return parents;
        }

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr CreateToolhelp32Snapshot(uint flags, uint processId);

        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Auto)]
        private static extern bool Process32First(IntPtr snapshot, ref PROCESSENTRY32 entry);

        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Auto)]
        private static extern bool Process32Next(IntPtr snapshot, ref PROCESSENTRY32 entry);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool CloseHandle(IntPtr handle);

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
        private struct PROCESSENTRY32
        {
            public uint dwSize;
            public uint cntUsage;
            public uint th32ProcessID;
            public IntPtr th32DefaultHeapID;
            public uint th32ModuleID;
            public uint cntThreads;
            public uint th32ParentProcessID;
            public int pcPriClassBase;
            public uint dwFlags;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)]
            public string szExeFile;
        }
    }
}
