using System.Runtime.InteropServices;

namespace AutoTranslator.Gui;

internal static class CredentialStore
{
    private const string TargetName = "AutoTranslator/Gemini";
    private const int CredTypeGeneric = 1;
    private const int CredPersistLocalMachine = 2;

    public static string? Read()
    {
        if (!CredRead(TargetName, CredTypeGeneric, 0, out var credential))
        {
            return null;
        }

        try
        {
            var value = Marshal.PtrToStructure<Credential>(credential);
            if (value.CredentialBlob == IntPtr.Zero || value.CredentialBlobSize <= 0)
            {
                return null;
            }

            return Marshal.PtrToStringUni(value.CredentialBlob, value.CredentialBlobSize / 2);
        }
        finally
        {
            CredFree(credential);
        }
    }

    public static void Write(string key)
    {
        Delete();
        var blob = Marshal.StringToHGlobalUni(key);
        try
        {
            var credential = new Credential
            {
                Type = CredTypeGeneric,
                TargetName = TargetName,
                Comment = string.Empty,
                CredentialBlobSize = key.Length * 2,
                CredentialBlob = blob,
                Persist = CredPersistLocalMachine,
                TargetAlias = string.Empty,
                UserName = string.Empty,
            };
            if (!CredWrite(ref credential, 0))
            {
                throw new InvalidOperationException($"Could not store the API key (error {Marshal.GetLastWin32Error()}).");
            }
        }
        finally
        {
            Marshal.FreeHGlobal(blob);
        }
    }

    public static void Delete() => CredDelete(TargetName, CredTypeGeneric, 0);

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct Credential
    {
        public int Flags;
        public int Type;

        [MarshalAs(UnmanagedType.LPWStr)]
        public string TargetName;

        [MarshalAs(UnmanagedType.LPWStr)]
        public string Comment;

        public System.Runtime.InteropServices.ComTypes.FILETIME LastWritten;
        public int CredentialBlobSize;
        public IntPtr CredentialBlob;
        public int Persist;
        public int AttributeCount;
        public IntPtr Attributes;

        [MarshalAs(UnmanagedType.LPWStr)]
        public string TargetAlias;

        [MarshalAs(UnmanagedType.LPWStr)]
        public string UserName;
    }

    [DllImport("advapi32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern bool CredRead(string target, int type, int flags, out IntPtr credential);

    [DllImport("advapi32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern bool CredWrite(ref Credential credential, int flags);

    [DllImport("advapi32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern bool CredDelete(string target, int type, int flags);

    [DllImport("advapi32.dll")]
    private static extern void CredFree(IntPtr buffer);
}
