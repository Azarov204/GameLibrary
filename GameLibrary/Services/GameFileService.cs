using System;
using System.IO;
using System.Runtime.InteropServices;

namespace GameLibrary.Services
{
    public static class GameFileService
    {
        // Native Windows picker: explicitly keep .lnk files instead of silently
        // replacing them with their targets (which can lose launch arguments).
        public static string? PickGameFile(IntPtr ownerHandle)
        {
            const int capacity = 32768;
            const uint flags = 0x00080000 // OFN_EXPLORER
                             | 0x00100000 // OFN_NODEREFERENCELINKS
                             | 0x00001000 // OFN_FILEMUSTEXIST
                             | 0x00000800 // OFN_PATHMUSTEXIST
                             | 0x00000008 // OFN_NOCHANGEDIR
                             | 0x00000004; // OFN_HIDEREADONLY
            IntPtr fileBuffer = IntPtr.Zero;
            IntPtr filter = IntPtr.Zero;
            IntPtr title = IntPtr.Zero;
            try
            {
                fileBuffer = Marshal.AllocHGlobal(capacity * sizeof(char));
                Marshal.WriteInt16(fileBuffer, 0);
                filter = Marshal.StringToHGlobalUni(
                    "Games and shortcuts (*.exe;*.lnk)\0*.exe;*.lnk\0\0");
                title = Marshal.StringToHGlobalUni("Choose a game");

                var options = new OpenFileName
                {
                    lStructSize = (uint)Marshal.SizeOf<OpenFileName>(),
                    hwndOwner = ownerHandle,
                    lpstrFilter = filter,
                    nFilterIndex = 1,
                    lpstrFile = fileBuffer,
                    nMaxFile = capacity,
                    lpstrTitle = title,
                    Flags = flags
                };

                if (GetOpenFileName(ref options))
                    return Marshal.PtrToStringUni(fileBuffer);

                uint error = CommDlgExtendedError();
                if (error != 0)
                    throw new InvalidOperationException(
                        $"The Windows file picker failed (0x{error:X}).");
                return null; // User cancelled.
            }
            finally
            {
                if (fileBuffer != IntPtr.Zero) Marshal.FreeHGlobal(fileBuffer);
                if (filter != IntPtr.Zero) Marshal.FreeHGlobal(filter);
                if (title != IntPtr.Zero) Marshal.FreeHGlobal(title);
            }
        }

        // Keep the original .lnk path for launch, but use the target for duplicate checks.
        public static string ResolveExecutablePath(string path)
        {
            string fullPath = Path.GetFullPath(path);
            if (string.Equals(Path.GetExtension(fullPath), ".exe",
                              StringComparison.OrdinalIgnoreCase))
                return fullPath;

            if (!string.Equals(Path.GetExtension(fullPath), ".lnk",
                               StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Choose an .exe or .lnk file.");

            object? shell = null;
            object? shortcut = null;
            try
            {
                Type shellType = Type.GetTypeFromProgID("WScript.Shell")
                    ?? throw new InvalidOperationException("Windows shortcut support is unavailable.");
                shell = Activator.CreateInstance(shellType)
                    ?? throw new InvalidOperationException("Unable to open the Windows shell.");
                shortcut = ((dynamic)shell).CreateShortcut(fullPath);
                string target = Environment.ExpandEnvironmentVariables(
                    (string)((dynamic)shortcut!).TargetPath);
                if (string.IsNullOrWhiteSpace(target) ||
                    !string.Equals(Path.GetExtension(target), ".exe",
                                   StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException("The shortcut must point to a Windows executable.");
                return Path.GetFullPath(target);
            }
            finally
            {
                if (shortcut != null && Marshal.IsComObject(shortcut))
                    Marshal.FinalReleaseComObject(shortcut);
                if (shell != null && Marshal.IsComObject(shell))
                    Marshal.FinalReleaseComObject(shell);
            }
        }

        public static bool IsSameGameFile(string? existingPath, string selectedPath,
                                          string resolvedSelectedPath)
        {
            if (string.IsNullOrWhiteSpace(existingPath)) return false;
            if (PathsEqual(existingPath, selectedPath) ||
                PathsEqual(existingPath, resolvedSelectedPath)) return true;
            try
            {
                return PathsEqual(ResolveExecutablePath(existingPath), resolvedSelectedPath);
            }
            catch (Exception)
            {
                // An old/missing/invalid shortcut should not break the add dialog.
                return false;
            }
        }

        private static bool PathsEqual(string first, string second)
        {
            try
            {
                first = Path.GetFullPath(first);
                second = Path.GetFullPath(second);
            }
            catch (Exception)
            {
                // Fall back to comparing the stored strings if normalization fails.
            }
            return string.Equals(first, second, StringComparison.OrdinalIgnoreCase);
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct OpenFileName
        {
            public uint lStructSize;
            public IntPtr hwndOwner, hInstance, lpstrFilter, lpstrCustomFilter;
            public uint nMaxCustFilter, nFilterIndex;
            public IntPtr lpstrFile;
            public uint nMaxFile;
            public IntPtr lpstrFileTitle;
            public uint nMaxFileTitle;
            public IntPtr lpstrInitialDir, lpstrTitle;
            public uint Flags;
            public ushort nFileOffset, nFileExtension;
            public IntPtr lpstrDefExt, lCustData, lpfnHook, lpTemplateName, pvReserved;
            public uint dwReserved, FlagsEx;
        }

        [DllImport("comdlg32.dll", EntryPoint = "GetOpenFileNameW", ExactSpelling = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GetOpenFileName(ref OpenFileName options);

        [DllImport("comdlg32.dll", ExactSpelling = true)]
        private static extern uint CommDlgExtendedError();
    }
}
