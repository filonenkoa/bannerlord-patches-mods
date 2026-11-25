using System;
using System.IO;
using System.Runtime.InteropServices;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;

namespace NativeBattleGuard
{
    /// <summary>
    /// Native Battle Guard for Bannerlord v1.5.7.
    ///
    /// Three native battle-effect paths read the mission's main-agent pointer without checking it
    /// for null. The managed Mission.OnAgentRemoved() sets MainAgent to null when the player agent is
    /// removed (knocked out / killed) and the battle keeps running, so the next shield-break or
    /// agent-effect tick dereferences null and the process dies with 0xC0000005 inside
    /// TaleWorlds.Native.dll.
    ///
    /// Proven fault addresses in the installed 1.5.7 build:
    ///   1) TaleWorlds.Native.dll+0x5DCB60  (FUN_1805dc8b0, shield-break effect)
    ///        ... 5DCB59: mov rax,[rax+0xEF0]  ; rax = main agent, may be null
    ///        ... 5DCB60: movsxd rax,[rax+0x34] ; crash: read from 0x34
    ///        caller: FUN_1805f62e0, which receives agent index -1 for the main agent.
    ///   2) TaleWorlds.Native.dll+0x675AF1  (FUN_180675340, agent effect block)
    ///        675AE3: mov rcx,[rax+0xEF0]      ; main agent, may be null
    ///        675AF1: mov rax,[rcx+0xF8]        ; crash: read from 0xF8
    ///        the same block checks that pointer elsewhere but not in this branch.
    ///   3) TaleWorlds.Native.dll+0x651E55  (sub_00651B40, agent effect block)
    ///        651E47: mov rax,[r15+0xAD8]      ; r15 = agent slot, rax = its mission
    ///        651E4E: mov rcx,[rax+0xEF0]      ; main agent, may be null
    ///        651E55: mov rax,[rcx+0xF8]        ; crash: read from 0xF8
    ///        the function already has an effect-skip branch at 0x651E41 -> 0x65244D.
    ///
    /// The guard does not change game logic. It makes all three blocks skip themselves when the
    /// pointer is null, and it verifies the exact original instruction bytes before touching
    /// anything, so it refuses to run on a different game build instead of corrupting unknown code.
    /// </summary>
    public class SubModule : MBSubModuleBase
    {
        private static bool _announced;

        protected override void OnSubModuleLoad()
        {
            base.OnSubModuleLoad();

            string detail;
            bool ok = NativePatcher.Install(out detail);

            NativeLog.Write(ok ? "INSTALL OK: " + detail : "INSTALL FAILED: " + detail);
        }

        protected override void OnSubModuleUnloaded()
        {
            base.OnSubModuleUnloaded();

            try
            {
                NativePatcher.Uninstall();
            }
            catch
            {
                // Only meaningful when the module is disabled mid-session.
            }
        }

        public override void OnBeforeMissionBehaviorInitialize(Mission mission)
        {
            base.OnBeforeMissionBehaviorInitialize(mission);

            // Evidence hook: this fires before Mission.OnAgentRemoved() clears MainAgent, so the log
            // records exactly when and why the main agent left the battle.
            if (mission != null)
            {
                try
                {
                    mission.AddMissionBehavior(new MainAgentWatch());
                }
                catch
                {
                }
            }

            if (_announced)
            {
                return;
            }

            _announced = true;

            try
            {
                if (NativePatcher.IsInstalled)
                {
                    InformationManager.DisplayMessage(new InformationMessage(
                        "[Native Guard] Active. The three null main-agent crash sites are guarded.",
                        Colors.Cyan));
                }
                else
                {
                    InformationManager.DisplayMessage(new InformationMessage(
                        "[Native Guard] NOT active. See Modules/NativeBattleGuard/NativeBattleGuard.log.",
                        Colors.Red));
                }
            }
            catch
            {
                // Messages are cosmetic.
            }
        }
    }

    /// <summary>
    /// Writes one line to NativeBattleGuard.log whenever the mission's main agent is removed from a
    /// battle. This runs before the vanilla code nulls Mission.MainAgent, so it is direct evidence
    /// of whether the crash condition was caused by a player knockout/death.
    /// </summary>
    internal sealed class MainAgentWatch : MissionBehavior
    {
        public override MissionBehaviorType BehaviorType
        {
            get { return MissionBehaviorType.Other; }
        }

        public override void OnAgentRemoved(Agent affectedAgent, Agent affectorAgent, AgentState agentState, KillingBlow killingBlow)
        {
            try
            {
                Mission mission = Mission.Current;
                if (mission != null && affectedAgent != null && ReferenceEquals(mission.MainAgent, affectedAgent))
                {
                    NativeLog.Write("MAIN AGENT REMOVED: state=" + agentState + ", mode=" + mission.Mode);
                }
            }
            catch
            {
                // Diagnostics must never affect the battle.
            }
        }
    }

    internal static class NativeLog
    {
        private static readonly object Sync = new object();

        internal static string Path
        {
            get
            {
                string dir = null;

                try
                {
                    dir = System.IO.Path.GetDirectoryName(typeof(NativeLog).Assembly.Location);
                }
                catch
                {
                }

                if (string.IsNullOrEmpty(dir))
                {
                    dir = AppDomain.CurrentDomain.BaseDirectory;
                }
                else if (string.Equals(System.IO.Path.GetFileName(dir), "Win64_Shipping_Client", StringComparison.OrdinalIgnoreCase))
                {
                    // Keep the log in the module root, not in bin\Win64_Shipping_Client.
                    string bin = System.IO.Path.GetDirectoryName(dir);
                    if (!string.IsNullOrEmpty(bin))
                    {
                        dir = System.IO.Path.GetDirectoryName(bin) ?? dir;
                    }
                }

                return System.IO.Path.Combine(dir, "NativeBattleGuard.log");
            }
        }

        internal static void Write(string line)
        {
            try
            {
                lock (Sync)
                {
                    File.AppendAllText(Path, "[" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "] " + line + Environment.NewLine);
                }
            }
            catch
            {
                // Logging must never break module loading.
            }
        }
    }

    /// <summary>
    /// Writes three small code caves and redirects the three faulting native blocks into them.
    /// Every cave reproduces exactly the instructions it replaced; the only added behavior is a
    /// null test that skips the block's own work.
    /// </summary>
    internal static class NativePatcher
    {
        private const string NativeDllName = "TaleWorlds.Native.dll";

        // RVA of the patched block starts in the installed v1.5.7 TaleWorlds.Native.dll.
        private const int SiteARva = 0x5DCB59;      // length 11: mov rax,[rax+0xEF0]; movsxd rax,[rax+0x34]
        private const int SiteBRva = 0x675AD5;      // length 7:  mov rax,[r15+0xAD8]
        private const int SiteCRva = 0x651E47;      // length 7:  mov rax,[r15+0xAD8]
        private const int SiteAResumeRva = 0x5DCB64;
        private const int SiteBResumeRva = 0x675AF1;
        private const int SiteCResumeRva = 0x651E5C;
        private const int SiteBSkipRva = 0x675D35;
        private const int SiteCSkipRva = 0x65244D;

        private const uint MEM_COMMIT = 0x1000;
        private const uint MEM_RESERVE = 0x2000;
        private const uint MEM_RELEASE = 0x8000;
        private const uint PAGE_EXECUTE_READWRITE = 0x40;

        private static readonly byte[] SiteAOriginal = Hex("48 8B 80 F0 0E 00 00 48 63 40 34");
        private static readonly byte[] SiteBOriginal = Hex("49 8B 87 D8 0A 00 00");
        private static readonly byte[] SiteCOriginal = Hex("49 8B 87 D8 0A 00 00");

        private static readonly object Sync = new object();

        private static IntPtr _nativeBase;
        private static IntPtr _cave;
        private static bool _siteAApplied;
        private static bool _siteBApplied;
        private static bool _siteCApplied;

        internal static bool IsInstalled
        {
            get
            {
                lock (Sync)
                {
                    return _siteAApplied && _siteBApplied && _siteCApplied;
                }
            }
        }

        internal static bool Install(out string detail)
        {
            lock (Sync)
            {
                detail = string.Empty;

                try
                {
                    _nativeBase = GetModuleHandleW(NativeDllName);
                    if (_nativeBase == IntPtr.Zero)
                    {
                        detail = "TaleWorlds.Native.dll is not loaded.";
                        return false;
                    }

                    if (!BytesMatch(Add(_nativeBase, SiteARva), SiteAOriginal))
                    {
                        detail = "site A byte signature does not match this TaleWorlds.Native.dll build; nothing was changed.";
                        return false;
                    }

                    if (!BytesMatch(Add(_nativeBase, SiteBRva), SiteBOriginal))
                    {
                        detail = "site B byte signature does not match this TaleWorlds.Native.dll build; nothing was changed.";
                        return false;
                    }

                    if (!BytesMatch(Add(_nativeBase, SiteCRva), SiteCOriginal))
                    {
                        detail = "site C byte signature does not match this TaleWorlds.Native.dll build; nothing was changed.";
                        return false;
                    }

                    _cave = AllocateNear(_nativeBase, 0x1000);
                    if (_cave == IntPtr.Zero)
                    {
                        detail = "could not allocate executable memory near TaleWorlds.Native.dll.";
                        return false;
                    }

                    IntPtr caveA = _cave;
                    IntPtr caveB = Add(_cave, 0x200);
                    IntPtr caveC = Add(_cave, 0x400);

                    byte[] caveABytes = BuildCaveA(caveA, _nativeBase);
                    byte[] caveBBytes = BuildCaveB(caveB, _nativeBase);
                    byte[] caveCBytes = BuildCaveC(caveC, _nativeBase);

                    Marshal.Copy(caveABytes, 0, caveA, caveABytes.Length);
                    Marshal.Copy(caveBBytes, 0, caveB, caveBBytes.Length);
                    Marshal.Copy(caveCBytes, 0, caveC, caveCBytes.Length);
                    FlushInstructionCache(GetCurrentProcess(), _cave, (UIntPtr)0x1000);

                    byte[] patchA = BuildJumpPatch(Add(_nativeBase, SiteARva), caveA, SiteAOriginal.Length);
                    byte[] patchB = BuildJumpPatch(Add(_nativeBase, SiteBRva), caveB, SiteBOriginal.Length);
                    byte[] patchC = BuildJumpPatch(Add(_nativeBase, SiteCRva), caveC, SiteCOriginal.Length);

                    if (!WriteBytes(Add(_nativeBase, SiteARva), patchA))
                    {
                        detail = "could not write site A patch.";
                        FreeCave();
                        return false;
                    }

                    _siteAApplied = true;

                    if (!WriteBytes(Add(_nativeBase, SiteBRva), patchB))
                    {
                        // Roll back site A so the process never runs half-guarded.
                        WriteBytes(Add(_nativeBase, SiteARva), SiteAOriginal);
                        _siteAApplied = false;
                        detail = "could not write site B patch.";
                        FreeCave();
                        return false;
                    }

                    _siteBApplied = true;

                    if (!WriteBytes(Add(_nativeBase, SiteCRva), patchC))
                    {
                        // Roll back sites A and B so the process never runs half-guarded.
                        WriteBytes(Add(_nativeBase, SiteBRva), SiteBOriginal);
                        WriteBytes(Add(_nativeBase, SiteARva), SiteAOriginal);
                        _siteBApplied = false;
                        _siteAApplied = false;
                        detail = "could not write site C patch.";
                        FreeCave();
                        return false;
                    }

                    _siteCApplied = true;

                    detail = string.Format(
                        "TaleWorlds.Native.dll base 0x{0:X}; caves at 0x{1:X}/0x{2:X}/0x{3:X}; sites A @+0x{4:X}, B @+0x{5:X} and C @+0x{6:X} guarded.",
                        _nativeBase.ToInt64(), caveA.ToInt64(), caveB.ToInt64(), caveC.ToInt64(),
                        SiteARva, SiteBRva, SiteCRva);

                    return true;
                }
                catch (Exception ex)
                {
                    detail = "exception: " + ex;
                    return false;
                }
            }
        }

        internal static void Uninstall()
        {
            lock (Sync)
            {
                if (_nativeBase == IntPtr.Zero)
                {
                    return;
                }

                if (_siteCApplied)
                {
                    WriteBytes(Add(_nativeBase, SiteCRva), SiteCOriginal);
                    _siteCApplied = false;
                }

                if (_siteBApplied)
                {
                    WriteBytes(Add(_nativeBase, SiteBRva), SiteBOriginal);
                    _siteBApplied = false;
                }

                if (_siteAApplied)
                {
                    WriteBytes(Add(_nativeBase, SiteARva), SiteAOriginal);
                    _siteAApplied = false;
                }

                FreeCave();
            }
        }

        private static void FreeCave()
        {
            if (_cave != IntPtr.Zero)
            {
                VirtualFree(_cave, UIntPtr.Zero, MEM_RELEASE);
                _cave = IntPtr.Zero;
            }
        }

        /// <summary>
        /// Cave A reproduces:
        ///   mov rax,[rbx+0xAD8]
        ///   mov rax,[rax+0xEF0]
        ///   movsxd rax,[rax+0x34]
        /// and, when either pointer is null, stores -1 in eax so the effect falls back to the
        /// "unknown agent" sound instead of reading address 0x34.
        /// </summary>
        private static byte[] BuildCaveA(IntPtr cave, IntPtr nativeBase)
        {
            byte[] code = new byte[45];

            // 0..27: mov rax,[rbx+AD8]; test rax,rax; jz null; mov rax,[rax+EF0]; test rax,rax; jz null; movsxd rax,[rax+34]
            Array.Copy(Hex(
                "48 8B 83 D8 0A 00 00 " +
                "48 85 C0 " +
                "74 15 " +
                "48 8B 80 F0 0E 00 00 " +
                "48 85 C0 " +
                "74 09 " +
                "48 63 40 34"), 0, code, 0, 28);

            PutRel32Jump(code, 28, Add(cave, 28), Add(nativeBase, SiteAResumeRva));

            // 33..39: null: mov rax,-1
            Array.Copy(Hex("48 C7 C0 FF FF FF FF"), 0, code, 33, 7);

            PutRel32Jump(code, 40, Add(cave, 40), Add(nativeBase, SiteAResumeRva));

            return code;
        }

        /// <summary>
        /// Cave B reproduces the whole prologue of the guarded block:
        ///   mov rax,[r15+0xAD8]
        ///   mov rcx,[rax+0xEF0]
        ///   mov r10,[r15+0x810]
        ///   mov r8,[r10+0x248]
        /// and jumps back to the original continuation. If the main-agent pointer is null it jumps
        /// to the block's own "skip" target instead, so nothing is dereferenced.
        /// </summary>
        private static byte[] BuildCaveB(IntPtr cave, IntPtr nativeBase)
        {
            byte[] code = new byte[48];

            // 0..37: mov rax,[r15+AD8]; test rax,rax; jz skip; mov rcx,[rax+EF0]; test rcx,rcx;
            //        jz skip; mov r10,[r15+810]; mov r8,[r10+248]
            Array.Copy(Hex(
                "49 8B 87 D8 0A 00 00 " +
                "48 85 C0 " +
                "74 1F " +
                "48 8B 88 F0 0E 00 00 " +
                "48 85 C9 " +
                "74 13 " +
                "4D 8B 97 10 08 00 00 " +
                "4D 8B 82 48 02 00 00"), 0, code, 0, 38);

            PutRel32Jump(code, 38, Add(cave, 38), Add(nativeBase, SiteBResumeRva));
            PutRel32Jump(code, 43, Add(cave, 43), Add(nativeBase, SiteBSkipRva));

            return code;
        }

        /// <summary>
        /// Cave C reproduces the prologue of the guarded block:
        ///   mov rax,[r15+0xAD8]      ; agent slot -> mission
        ///   mov rcx,[rax+0xEF0]      ; mission -> main agent
        ///   mov rax,[rcx+0xF8]       ; main agent -> formation
        /// and resumes at 0x651E5C. If the mission or the main-agent pointer is null it jumps to
        /// 0x65244D, the block's own effect-skip target already used by the branch at 0x651E41.
        /// That path leaves the registers the same way the game's own skip does, because the
        /// skipped block does not modify any register used after the merge point.
        /// </summary>
        private static byte[] BuildCaveC(IntPtr cave, IntPtr nativeBase)
        {
            byte[] code = new byte[41];

            // 0..30: mov rax,[r15+AD8]; test rax,rax; jz skip; mov rcx,[rax+EF0]; test rcx,rcx;
            //        jz skip; mov rax,[rcx+F8]
            Array.Copy(Hex(
                "49 8B 87 D8 0A 00 00 " +
                "48 85 C0 " +
                "74 18 " +
                "48 8B 88 F0 0E 00 00 " +
                "48 85 C9 " +
                "74 0C " +
                "48 8B 81 F8 00 00 00"), 0, code, 0, 31);

            PutRel32Jump(code, 31, Add(cave, 31), Add(nativeBase, SiteCResumeRva));
            PutRel32Jump(code, 36, Add(cave, 36), Add(nativeBase, SiteCSkipRva));

            return code;
        }

        private static byte[] BuildJumpPatch(IntPtr site, IntPtr cave, int originalLength)
        {
            byte[] patch = new byte[originalLength];
            for (int i = 0; i < patch.Length; i++)
            {
                patch[i] = 0x90;
            }

            PutRel32Jump(patch, 0, site, cave);
            return patch;
        }

        private static void PutRel32Jump(byte[] buffer, int offset, IntPtr instructionAddress, IntPtr target)
        {
            long delta = target.ToInt64() - (instructionAddress.ToInt64() + 5);
            if (delta < int.MinValue || delta > int.MaxValue)
            {
                throw new InvalidOperationException("Relative jump out of range.");
            }

            buffer[offset] = 0xE9;
            int rel = (int)delta;
            buffer[offset + 1] = (byte)(rel & 0xFF);
            buffer[offset + 2] = (byte)((rel >> 8) & 0xFF);
            buffer[offset + 3] = (byte)((rel >> 16) & 0xFF);
            buffer[offset + 4] = (byte)((rel >> 24) & 0xFF);
        }

        private static bool BytesMatch(IntPtr address, byte[] expected)
        {
            for (int i = 0; i < expected.Length; i++)
            {
                if (Marshal.ReadByte(address, i) != expected[i])
                {
                    return false;
                }
            }

            return true;
        }

        private static bool WriteBytes(IntPtr address, byte[] bytes)
        {
            uint oldProtect;
            if (!VirtualProtect(address, (UIntPtr)(uint)bytes.Length, PAGE_EXECUTE_READWRITE, out oldProtect))
            {
                return false;
            }

            try
            {
                Marshal.Copy(bytes, 0, address, bytes.Length);
            }
            finally
            {
                VirtualProtect(address, (UIntPtr)(uint)bytes.Length, oldProtect, out oldProtect);
            }

            FlushInstructionCache(GetCurrentProcess(), address, (UIntPtr)(uint)bytes.Length);
            return true;
        }

        /// <summary>
        /// Allocates one page within ±1 GB of the native image so the 32-bit relative jumps can reach
        /// it. Windows honours the hint when the range is free and rounds down to a page boundary.
        /// </summary>
        private static IntPtr AllocateNear(IntPtr baseAddress, int size)
        {
            long baseValue = baseAddress.ToInt64();
            const long step = 0x10000;

            for (long i = 0; i < 0x4000; i++)
            {
                if (i > 0)
                {
                    long below = baseValue - i * step;
                    if (below > 0x10000)
                    {
                        IntPtr p = VirtualAlloc((IntPtr)below, (UIntPtr)(uint)size, MEM_RESERVE | MEM_COMMIT, PAGE_EXECUTE_READWRITE);
                        if (p != IntPtr.Zero)
                        {
                            return p;
                        }
                    }
                }

                long above = baseValue + i * step;
                IntPtr q = VirtualAlloc((IntPtr)above, (UIntPtr)(uint)size, MEM_RESERVE | MEM_COMMIT, PAGE_EXECUTE_READWRITE);
                if (q != IntPtr.Zero)
                {
                    return q;
                }
            }

            return IntPtr.Zero;
        }

        private static IntPtr Add(IntPtr pointer, int offset)
        {
            return new IntPtr(pointer.ToInt64() + offset);
        }

        private static byte[] Hex(string text)
        {
            string[] parts = text.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            byte[] result = new byte[parts.Length];

            for (int i = 0; i < parts.Length; i++)
            {
                result[i] = Convert.ToByte(parts[i], 16);
            }

            return result;
        }

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern IntPtr GetModuleHandleW(string lpModuleName);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool VirtualProtect(IntPtr lpAddress, UIntPtr dwSize, uint flNewProtect, out uint lpflOldProtect);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr VirtualAlloc(IntPtr lpAddress, UIntPtr dwSize, uint flAllocationType, uint flProtect);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool VirtualFree(IntPtr lpAddress, UIntPtr dwSize, uint dwFreeType);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool FlushInstructionCache(IntPtr hProcess, IntPtr lpBaseAddress, UIntPtr dwSize);

        [DllImport("kernel32.dll")]
        private static extern IntPtr GetCurrentProcess();
    }
}
