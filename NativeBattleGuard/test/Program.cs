using System;
using System.Runtime.InteropServices;

namespace NativeBattleGuardHarness
{
    internal static class Program
    {
        private const uint DONT_RESOLVE_DLL_REFERENCES = 0x1;

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern IntPtr LoadLibraryExW(string fileName, IntPtr file, uint flags);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool FreeLibrary(IntPtr module);

        private static int Main(string[] args)
        {
            string nativePath = args.Length > 0
                ? args[0]
                : @"G:\Games\Mount & Blade II Bannerlord\bin\Win64_Shipping_Client\TaleWorlds.Native.dll";

            IntPtr module = LoadLibraryExW(nativePath, IntPtr.Zero, DONT_RESOLVE_DLL_REFERENCES);
            if (module == IntPtr.Zero)
            {
                Console.WriteLine("LoadLibraryEx failed: " + Marshal.GetLastWin32Error());
                return 2;
            }

            Console.WriteLine("Mapped TaleWorlds.Native.dll at 0x{0:X}", module.ToInt64());

            string detail;
            bool ok = NativeBattleGuard.NativePatcher.Install(out detail);
            Console.WriteLine("Install: " + ok + " | " + detail);
            Console.WriteLine("IsInstalled: " + NativeBattleGuard.NativePatcher.IsInstalled);

            if (ok)
            {
                Console.WriteLine("siteA bytes: " + Bytes(At(module, 0x5DCB59), 11));
                Console.WriteLine("siteB bytes: " + Bytes(At(module, 0x675AD5), 7));
                Console.WriteLine("siteC bytes: " + Bytes(At(module, 0x651E47), 7));
            }

            NativeBattleGuard.NativePatcher.Uninstall();
            Console.WriteLine("After uninstall siteA: " + Bytes(At(module, 0x5DCB59), 11));
            Console.WriteLine("After uninstall siteB: " + Bytes(At(module, 0x675AD5), 7));
            Console.WriteLine("After uninstall siteC: " + Bytes(At(module, 0x651E47), 7));

            FreeLibrary(module);

            return ok ? 0 : 1;
        }

        private static IntPtr At(IntPtr module, int offset)
        {
            return new IntPtr(module.ToInt64() + offset);
        }

        private static string Bytes(IntPtr address, int count)
        {
            string text = string.Empty;
            for (int i = 0; i < count; i++)
            {
                text += Marshal.ReadByte(address, i).ToString("X2") + " ";
            }

            return text.TrimEnd();
        }
    }
}
