using System;using System.ComponentModel;using System.Diagnostics;using System.IO;using System.Linq;using System.Reflection;using System.Runtime.InteropServices;using System.Collections.Generic;
internal static class ZenFoundations {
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

 static byte[] Branch(int site,int target,int n){byte[] b=Enumerable.Repeat((byte)0x90,n).ToArray();b[0]=0xe9;BitConverter.GetBytes(target-site-5).CopyTo(b,1);return b;}
 internal static void Enable(Process game){
  const int Base=0x3d000000;int delta=game.MainModule.BaseAddress.ToInt32()-0x400000;IntPtr h=game.Handle;
  int[] sites={0x58d30c,0x58e606,0x633747,0x633372},targets={Base+0x1000,Base+0x1198,Base+0x11ad,Base+0x1300};
  int[] originalTargets={0x6ec670,0x5e4da5,0x615dca};byte[][] originals=new byte[4][];byte[][] patches=new byte[4][];
  for(int i=0;i<4;i++){
   byte[] expected=i==3?new byte[]{0x50,0x68,0x64,0xef,0x74,0}:new byte[5];
   if(i<3){expected[0]=0xe8;BitConverter.GetBytes(originalTargets[i]-sites[i]-5).CopyTo(expected,1);}
   if(i==3)BitConverter.GetBytes(0x74ef64+delta).CopyTo(expected,2);
   originals[i]=Read(h,sites[i]+delta,expected.Length);if(!expected.SequenceEqual(originals[i]))throw new IOException("Zen foundation code differs from the supported build.");
   patches[i]=Branch(sites[i]+delta,targets[i],expected.Length);if(i<3)patches[i][0]=0xe8;
  }
  byte[] b;using(Stream stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("zen-foundations.bin"))using(BinaryReader r=new BinaryReader(stream))b=r.ReadBytes((int)stream.Length);
  int pe=BitConverter.ToInt32(b,60),opt=pe+24,size=BitConverter.ToInt32(b,opt+56),table=opt+BitConverter.ToUInt16(b,pe+20);
  if(BitConverter.ToInt32(b,opt+28)!=Base||size>0x10000)throw new IOException("Invalid Zen foundation payload.");
  if(VirtualAllocEx(h,(IntPtr)Base,(UIntPtr)(uint)size,0x3000,0x40)!=(IntPtr)Base)throw new IOException("Zen foundation memory is occupied. Restart the game.");
  for(int i=0;i<BitConverter.ToUInt16(b,pe+6);i++){int z=table+40*i,rva=BitConverter.ToInt32(b,z+12),n=BitConverter.ToInt32(b,z+16),offset=BitConverter.ToInt32(b,z+20);if(n>0)Write(h,Base+rva,b.Skip(offset).Take(n).ToArray());}
  Write(h,Base+0x4000,BitConverter.GetBytes(game.MainModule.BaseAddress.ToInt32()));
  Write(h,Base+0x4010,BitConverter.GetBytes(0x5e4da5+delta));Write(h,Base+0x4014,BitConverter.GetBytes(0x615dca+delta));
  // The new engine branches around a failure block on visible ground.
  // Bypass that block only during the explicit paused placement call.
  byte[] fog=Program.Hex("9c833d0440003d00750c9d506800000000e9000000009de900000000");
  BitConverter.GetBytes(0x74ef64+delta).CopyTo(fog,13);
  BitConverter.GetBytes(0x633378+delta-(Base+0x1300+22)).CopyTo(fog,18);
  BitConverter.GetBytes(0x63338a+delta-(Base+0x1300+28)).CopyTo(fog,24);
  Write(h,Base+0x1300,fog);
  if(NtSuspendProcess(h)<0)throw new IOException("Cannot safely install Zen foundations.");int attempted=-1;
  try{for(int i=0;i<4;i++){if(!Read(h,sites[i]+delta,originals[i].Length).SequenceEqual(originals[i]))throw new IOException("Zen code changed during patching.");attempted=i;Write(h,sites[i]+delta,patches[i]);}}
  catch{for(int i=attempted;i>=0;i--)Write(h,sites[i]+delta,originals[i]);throw;}finally{NtResumeProcess(h);}
 }
}
