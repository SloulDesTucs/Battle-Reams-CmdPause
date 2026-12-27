using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;

// Legacy Direct3D rejects render targets wider/taller than 2048, even when
// DirectDraw accepts the display mode. Lift only the two dimension checks in
// the child's loaded system module. No Windows DLL or game file is modified.
// Technique documented by UCyborg/LegacyD3DResolutionHack (MIT-0).
internal static class LegacyGraphics
{
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct StartupInfo {
        public int size; public string reserved, desktop, title;
        public int x, y, width, height, charsX, charsY, fill, flags;
        public short show, reservedSize;
        public IntPtr reservedPtr, input, output, error;
    }
    [StructLayout(LayoutKind.Sequential)]
    struct ProcessInfo { public IntPtr process, thread; public uint pid, tid; }
    // Launcher is compiled x86. DEBUG_EVENT's union begins at byte 12.
    [StructLayout(LayoutKind.Explicit, Size = 96)]
    struct DebugEvent {
        [FieldOffset(0)] public uint code;
        [FieldOffset(4)] public uint pid;
        [FieldOffset(8)] public uint tid;
        [FieldOffset(12)] public uint exceptionCode;
        [FieldOffset(12)] public IntPtr file;
        [FieldOffset(16)] public IntPtr dllBase;
        [FieldOffset(92)] public uint firstChance;
    }
    [DllImport("kernel32.dll", CharSet=CharSet.Unicode, SetLastError=true)]
    static extern bool CreateProcess(string exe, StringBuilder command, IntPtr pa, IntPtr ta,
        bool inherit, uint flags, IntPtr env, string dir, ref StartupInfo si, out ProcessInfo pi);
    [DllImport("kernel32.dll", SetLastError=true)] static extern bool WaitForDebugEvent(out DebugEvent ev, uint timeout);
    [DllImport("kernel32.dll", SetLastError=true)] static extern bool ContinueDebugEvent(uint pid, uint tid, uint status);
    [DllImport("kernel32.dll", SetLastError=true)] static extern bool DebugActiveProcessStop(uint pid);
    [DllImport("kernel32.dll", SetLastError=true)] static extern bool DebugSetProcessKillOnExit(bool kill);
    [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr handle);
    [DllImport("kernel32.dll")] static extern bool TerminateProcess(IntPtr process, uint code);
    [DllImport("kernel32.dll", CharSet=CharSet.Unicode, SetLastError=true)]
    static extern uint GetFinalPathNameByHandle(IntPtr file, StringBuilder path, uint size, uint flags);
    [DllImport("kernel32.dll", CharSet=CharSet.Unicode)] static extern uint GetSystemDirectory(StringBuilder path, uint size);
    [DllImport("kernel32.dll", SetLastError=true)]
    static extern bool ReadProcessMemory(IntPtr process, IntPtr address, byte[] bytes, int count, out IntPtr read);
    [DllImport("kernel32.dll", SetLastError=true)]
    static extern bool WriteProcessMemory(IntPtr process, IntPtr address, byte[] bytes, int count, out IntPtr written);
    [DllImport("kernel32.dll", SetLastError=true)]
    static extern bool VirtualProtectEx(IntPtr process, IntPtr address, UIntPtr size, uint protect, out uint old);
    [DllImport("kernel32.dll", SetLastError=true)]
    static extern bool FlushInstructionCache(IntPtr process, IntPtr address, UIntPtr size);

    internal static bool NeedsFix(string ini)
    {
        Match section = Regex.Match(ini, @"(?ims)^\[VideoState\]\s*\r?\n(.*?)(?=^\[|\z)");
        foreach (string key in new[] { "Width", "Height" }) {
            Match m = Regex.Match(section.Groups[1].Value, @"(?im)^\s*" + key + @"\s*=\s*(\d+)");
            int value;
            if (m.Success && int.TryParse(m.Groups[1].Value, out value) && value > 2048) return true;
        }
        return false;
    }

    internal static Process Start(string folder)
    {
        string exe = Program.Exe(folder);
        if (!NeedsFix(File.ReadAllText(Path.Combine(folder, "Battle_Realms.ini"))))
            return Process.Start(new ProcessStartInfo(exe) { WorkingDirectory=folder, UseShellExecute=true });
        return StartWithLimitFix(exe, folder);
    }

    internal static Process StartWithLimitFix(string exe, string folder)
    {
        if (IntPtr.Size != 4) throw new InvalidOperationException("Legacy startup requires the 32-bit launcher.");
        var system = new StringBuilder(1024);
        if (GetSystemDirectory(system, 1024) == 0) throw new Win32Exception();
        // GetSystemDirectory may report System32 under WOW64 while the file
        // handle resolves to SysWOW64 after filesystem redirection.
        string native32 = Environment.Is64BitOperatingSystem
            ? Environment.GetFolderPath(Environment.SpecialFolder.SystemX86) : system.ToString();
        string expected = Path.Combine(native32, "d3dim700.dll");
        var si = new StartupInfo(); si.size = Marshal.SizeOf(typeof(StartupInfo));
        ProcessInfo pi;
        if (!CreateProcess(exe, new StringBuilder("\"" + exe + "\""), IntPtr.Zero, IntPtr.Zero,
            false, 2 /* DEBUG_ONLY_THIS_PROCESS */, IntPtr.Zero, folder, ref si, out pi)) throw new Win32Exception();
        bool detached = false, exited = false;
        try {
            if (!DebugSetProcessKillOnExit(false)) throw new Win32Exception();
            var timer = Stopwatch.StartNew();
            while (timer.Elapsed.TotalSeconds < 60) {
                DebugEvent ev;
                if (!WaitForDebugEvent(out ev, 500)) {
                    int error = Marshal.GetLastWin32Error();
                    if (error != 121) throw new Win32Exception(error);
                    continue;
                }
                bool fixedModule = false;
                uint status = 0x10002; // DBG_CONTINUE
                try {
                    if (ev.code == 6 && ev.file != IntPtr.Zero) {
                        var path = new StringBuilder(32768);
                        uint length = GetFinalPathNameByHandle(ev.file, path, (uint)path.Capacity, 0);
                        string name = path.ToString();
                        if (name.StartsWith(@"\\?\")) name = name.Substring(4);
                        if (length > 0 && length < path.Capacity && string.Equals(name, expected, StringComparison.OrdinalIgnoreCase)) {
                            PatchModule(pi.process, ev.dllBase);
                            fixedModule = true;
                        }
                    } else if (ev.code == 1) {
                        if (ev.exceptionCode != 0x80000003 && ev.exceptionCode != 0x4000001f)
                            status = 0x80010001; // pass ordinary exceptions to the game's handler
                    } else if (ev.code == 5) exited = true;
                } finally {
                    if ((ev.code == 3 || ev.code == 6) && ev.file != IntPtr.Zero) CloseHandle(ev.file);
                    if (!ContinueDebugEvent(ev.pid, ev.tid, status)) throw new Win32Exception();
                }
                if (exited) throw new IOException("Battle Realms exited before its high-resolution graphics could initialize.");
                if (fixedModule) {
                    Process game = Process.GetProcessById((int)pi.pid);
                    try {
                        // Retain a managed process handle before detaching,
                        // including when a very short-lived child exits next.
                        IntPtr retainedHandle = game.Handle;
                        if (!DebugActiveProcessStop(pi.pid)) throw new Win32Exception();
                        detached = true;
                        return game;
                    } catch { game.Dispose(); throw; }
                }
            }
            throw new IOException("The Legacy high-resolution fix could not initialize. Try a resolution at or below 2048 pixels.");
        } finally {
            // Only this newly created child is stopped on failure; never attach
            // to or terminate a match the player was already running.
            if (!detached && !exited) { TerminateProcess(pi.process, 1); DebugActiveProcessStop(pi.pid); }
            CloseHandle(pi.thread); CloseHandle(pi.process);
        }
    }

    static byte[] Read(IntPtr process, IntPtr address, int count)
    {
        var bytes = new byte[count]; IntPtr read;
        if (!ReadProcessMemory(process, address, bytes, count, out read) || read.ToInt64() != count)
            throw new Win32Exception();
        return bytes;
    }

    // Recognize both stack-displacement encodings of:
    // mov eax,2048; cmp [ebp+width],eax; ja failure;
    //               cmp [ebp+height],eax; ja same_failure.
    internal static List<int> FindChecks(byte[] code)
    {
        var result = new List<int>();
        for (int i=0; i+32<=code.Length; i++) {
            if (code[i]!=0xb8 || BitConverter.ToInt32(code,i+1)!=2048 || code[i+5]!=0x39) continue;
            int length = code[i+6]==0x45 ? 3 : code[i+6]==0x85 ? 6 : 0;
            if (length==0) continue;
            int cmp1=i+5, jump1=cmp1+length, cmp2=jump1+6, jump2=cmp2+length;
            if (code[jump1]!=0x0f || code[jump1+1]!=0x87 || code[cmp2]!=0x39 ||
                code[cmp2+1]!=code[cmp1+1] || code[jump2]!=0x0f || code[jump2+1]!=0x87) continue;
            int a=length==3 ? (sbyte)code[cmp1+2] : BitConverter.ToInt32(code,cmp1+2);
            int b=length==3 ? (sbyte)code[cmp2+2] : BitConverter.ToInt32(code,cmp2+2);
            long target1=(long)jump1+6+BitConverter.ToInt32(code,jump1+2);
            long target2=(long)jump2+6+BitConverter.ToInt32(code,jump2+2);
            if (Math.Abs((long)a-b)!=4 || target1!=target2 || target1<=jump2 || target1>=code.Length) continue;
            result.Add(i+1);
        }
        return result;
    }

    static void PatchModule(IntPtr process, IntPtr module)
    {
        byte[] header=Read(process,module,4096);
        int pe=BitConverter.ToInt32(header,0x3c);
        if (header[0]!='M' || header[1]!='Z' || pe<64 || pe>3500 || BitConverter.ToInt32(header,pe)!=0x4550 ||
            BitConverter.ToUInt16(header,pe+4)!=0x14c) throw new IOException("Unrecognized Legacy graphics module.");
        int sections=BitConverter.ToUInt16(header,pe+6), optional=BitConverter.ToUInt16(header,pe+20);
        int table=pe+24+optional, imageSize=BitConverter.ToInt32(header,pe+24+56);
        if (sections<1 || sections>32 || table+40*sections>header.Length || imageSize<4096 || imageSize>32*1024*1024)
            throw new IOException("Invalid Legacy graphics module layout.");
        var addresses=new List<IntPtr>();
        for (int i=0; i<sections; i++) {
            int entry=table+40*i;
            if ((BitConverter.ToUInt32(header,entry+36)&0x20000000)==0) continue;
            int size=BitConverter.ToInt32(header,entry+8), rva=BitConverter.ToInt32(header,entry+12);
            if (size<=0 || rva<0 || (long)rva+size>imageSize) throw new IOException("Invalid Legacy graphics code section.");
            byte[] code=Read(process,IntPtr.Add(module,rva),size);
            foreach (int offset in FindChecks(code)) addresses.Add(IntPtr.Add(module,rva+offset));
        }
        if (addresses.Count<1 || addresses.Count>2)
            throw new IOException("This Windows graphics module is not supported by the high-resolution fix. Choose a resolution at or below 2048 pixels.");
        foreach (IntPtr address in addresses) {
            uint old;
            if (!VirtualProtectEx(process,address,(UIntPtr)4,0x40,out old)) throw new Win32Exception();
            try {
                IntPtr written;
                if (!WriteProcessMemory(process,address,BitConverter.GetBytes(4096),4,out written) || written.ToInt64()!=4)
                    throw new Win32Exception();
                if (!FlushInstructionCache(process,address,(UIntPtr)4)) throw new Win32Exception();
            } finally {
                uint unused;
                if (!VirtualProtectEx(process,address,(UIntPtr)4,old,out unused)) throw new Win32Exception();
            }
            if (BitConverter.ToInt32(Read(process,address,4),0)!=4096) throw new IOException("Could not verify the high-resolution fix.");
        }
    }
}
