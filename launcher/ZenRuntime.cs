using System;using System.ComponentModel;using System.Diagnostics;using System.IO;using System.Linq;using System.Runtime.InteropServices;
internal static class ZenRuntime {
	[DllImport("kernel32", SetLastError = true)]
	private static extern IntPtr VirtualAllocEx(IntPtr h, IntPtr address, UIntPtr size, uint allocation, uint protection);

	[DllImport("kernel32", SetLastError = true)]
	private static extern bool VirtualProtectEx(IntPtr h, IntPtr address, UIntPtr size, uint protection, out uint previous);

	[DllImport("kernel32", SetLastError = true)]
	private static extern bool ReadProcessMemory(IntPtr h, IntPtr address, byte[] bytes, IntPtr size, out IntPtr count);

	[DllImport("kernel32", SetLastError = true)]
	private static extern bool WriteProcessMemory(IntPtr h, IntPtr address, byte[] bytes, IntPtr size, out IntPtr count);

	[DllImport("kernel32", SetLastError = true)]
	private static extern bool FlushInstructionCache(IntPtr h, IntPtr address, UIntPtr size);

	private static byte[] Read(IntPtr h, int a, int n)
	{
		byte[] array = new byte[n];
		IntPtr count;
		if (!ReadProcessMemory(h, (IntPtr)a, array, (IntPtr)n, out count) || count.ToInt64() != n)
		{
			throw new Win32Exception();
		}
		return array;
	}

	private static void Write(IntPtr h, int a, byte[] b)
	{
		UIntPtr size = (UIntPtr)(uint)b.Length;
		uint previous;
		if (!VirtualProtectEx(h, (IntPtr)a, size, 64u, out previous))
		{
			throw new Win32Exception();
		}
		try
		{
			IntPtr count;
			if (!WriteProcessMemory(h, (IntPtr)a, b, (IntPtr)b.Length, out count) || count.ToInt64() != b.Length || !FlushInstructionCache(h, (IntPtr)a, size))
			{
				throw new Win32Exception();
			}
			if (!Read(h, a, b.Length).SequenceEqual(b))
			{
				throw new IOException("Foundation patch verification failed.");
			}
		}
		finally
		{
			uint previous2;
			if (!VirtualProtectEx(h, (IntPtr)a, size, previous, out previous2))
			{
				throw new Win32Exception();
			}
		}
	}

 [DllImport("ntdll")] static extern int NtSuspendProcess(IntPtr h);
 [DllImport("ntdll")] static extern int NtResumeProcess(IntPtr h);
 class Patch {public int Address;public byte[] Before,After;public Patch(int a,string b,string c){Address=a;Before=Hex(b);After=Hex(c);}}
 static byte[] Hex(string s){return Enumerable.Range(0,s.Length/2).Select(i=>Convert.ToByte(s.Substring(i*2,2),16)).ToArray();}
 static readonly Patch[] Patches={new Patch(0x4f6db0,"833ddc377e0000","39c09090909090"),new Patch(0x4f6ed7,"833ddc377e0000","39c09090909090"),new Patch(0x4f707d,"833ddc377e0000","39c09090909090"),new Patch(0x4f7277,"833ddc377e0000","39c09090909090"),new Patch(0x4f786f,"833ddc377e0000","39c09090909090"),new Patch(0x4f7915,"833ddc377e0000","39c09090909090"),new Patch(0x538b69,"e851540200","9090909090"),new Patch(0x538920,"833ddc377e0000","39c09090909090"),new Patch(0x538a6f,"833ddc377e0000","39c09090909090"),new Patch(0x5388bc,"833ddc377e0000","39c09090909090"),new Patch(0x5388e4,"833ddc377e0000","39c09090909090"),new Patch(0x538a3d,"833ddc377e0000","39c09090909090"),new Patch(0x538c17,"833ddc377e0000","39c09090909090"),new Patch(0x53824c,"833ddc377e0000","39c09090909090")};
 static byte[] Guard(int address,int site,byte[] original,int delta) {
  var b=new System.Collections.Generic.List<byte>();
  b.Add(0x9c); // preserve flags while testing session state
  b.AddRange(Hex("833d"));b.AddRange(BitConverter.GetBytes(0x8116dc+delta));b.Add(0);
  b.Add(0x75);int net=b.Count;b.Add(0);
  b.AddRange(Hex("833d"));b.AddRange(BitConverter.GetBytes(0x7e28a0+delta));b.Add(0);
  b.Add(0x74);int campaign=b.Count;b.Add(0);
  b.AddRange(Hex("833d"));b.AddRange(BitConverter.GetBytes(0x7e28a0+delta));b.Add(2);
  b.Add(0x75);int mode=b.Count;b.Add(0);
  int single=b.Count;b.Add(0x9d);
  bool call=original.Length==5;
  if(call)b.Add(0xc3);
  else {b.AddRange(Hex("39c0"));b.Add(0xe9);b.AddRange(BitConverter.GetBytes(site+original.Length-(address+b.Count+4)));}
  int normal=b.Count;b.Add(0x9d);
  if(call){int target=site+5+BitConverter.ToInt32(original,1);b.Add(0xe9);b.AddRange(BitConverter.GetBytes(target-(address+b.Count+4)));}
  else {b.AddRange(original);b.Add(0xe9);b.AddRange(BitConverter.GetBytes(site+original.Length-(address+b.Count+4)));}
  b[net]=(byte)(normal-net-1);b[mode]=(byte)(normal-mode-1);b[campaign]=(byte)(single-campaign-1);
  return b.ToArray();
 }
 internal static void Enable(Process game,string folder,bool skipLogos){
  if(!ZenEdition.IsInstalled(folder))throw new IOException("Unsupported Zen Edition executable. No patch applied.");
  game.Refresh();if(!string.Equals(Path.GetFullPath(game.MainModule.FileName),Path.GetFullPath(Program.Exe(folder)),StringComparison.OrdinalIgnoreCase))throw new IOException("The running game does not match the selected Zen installation.");
  int delta=checked(game.MainModule.BaseAddress.ToInt32()-0x400000);IntPtr h=game.Handle;
  Patch[] active=skipLogos?Patches.Concat(new[]{new Patch(0x4cd714,"e8e5f9ffff","9090909090")}).ToArray():Patches;
  byte[][] originals=new byte[active.Length][];
  for(int i=0;i<active.Length;i++){
   Patch p=active[i];byte[] expected=(byte[])p.Before.Clone();
   if(expected.Length==7)BitConverter.GetBytes(0x7e37dc+delta).CopyTo(expected,2);
   originals[i]=Read(h,p.Address+delta,expected.Length);
   if(!originals[i].SequenceEqual(expected))throw new IOException("Zen code differs from the supported build. No patch applied.");
  }
  IntPtr gates=VirtualAllocEx(h,IntPtr.Zero,(UIntPtr)4096,0x3000,0x40);
  if(gates==IntPtr.Zero)throw new Win32Exception();
  byte[][] replacements=new byte[active.Length][];
  for(int i=0;i<active.Length;i++) {
   if(i>=Patches.Length){replacements[i]=active[i].After;continue;}
   int target=gates.ToInt32()+i*128,site=active[i].Address+delta;
   Write(h,target,Guard(target,site,originals[i],delta));
   byte[] jump=Enumerable.Repeat((byte)0x90,originals[i].Length).ToArray();
   jump[0]=(byte)(originals[i].Length==5?0xe8:0xe9);
   BitConverter.GetBytes(target-site-5).CopyTo(jump,1);replacements[i]=jump;
  }
  if(NtSuspendProcess(h)<0)throw new IOException("Could not safely apply Zen tactical pause.");int attempted=-1;
  try{for(int i=0;i<active.Length;i++){
   if(!Read(h,active[i].Address+delta,originals[i].Length).SequenceEqual(originals[i]))throw new IOException("Zen code changed during installation.");
   attempted=i;Write(h,active[i].Address+delta,replacements[i]);
  }}catch{for(int i=attempted;i>=0;i--)Write(h,active[i].Address+delta,originals[i]);throw;}finally{NtResumeProcess(h);}
 }
}
