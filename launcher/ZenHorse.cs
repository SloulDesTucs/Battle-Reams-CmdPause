using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;

internal static class ZenHorse
{
 const int Base = 0x3f000000;
 static readonly byte[][] Originals={Program.Hex("e85b520500")};
 [DllImport("kernel32", SetLastError=true)] static extern IntPtr VirtualAllocEx(IntPtr h, IntPtr a, UIntPtr n, uint t, uint p);
 [DllImport("kernel32", SetLastError=true)] static extern bool VirtualFreeEx(IntPtr h, IntPtr a, UIntPtr n, uint t);
 [DllImport("kernel32", SetLastError=true)] static extern bool VirtualProtectEx(IntPtr h, IntPtr a, UIntPtr n, uint p, out uint old);
 [DllImport("kernel32", SetLastError=true)] static extern bool ReadProcessMemory(IntPtr h, IntPtr a, byte[] b, IntPtr n, out IntPtr read);
 [DllImport("kernel32", SetLastError=true)] static extern bool WriteProcessMemory(IntPtr h, IntPtr a, byte[] b, IntPtr n, out IntPtr written);
 [DllImport("kernel32", SetLastError=true)] static extern bool FlushInstructionCache(IntPtr h, IntPtr a, UIntPtr n);
 [DllImport("ntdll")] static extern int NtSuspendProcess(IntPtr h);
 [DllImport("ntdll")] static extern int NtResumeProcess(IntPtr h);
 static byte[] Read(IntPtr h,int a,int n) {
  byte[] b=new byte[n];IntPtr count;
  if(!ReadProcessMemory(h,(IntPtr)a,b,(IntPtr)n,out count)||count.ToInt64()!=n)throw new Win32Exception();
  return b;
 }
 static void Write(IntPtr h,int a,byte[] b) {
  uint old;IntPtr count;
  if(!VirtualProtectEx(h,(IntPtr)a,(UIntPtr)(uint)b.Length,0x40,out old))throw new Win32Exception();
  try {
   if(!WriteProcessMemory(h,(IntPtr)a,b,(IntPtr)b.Length,out count)||count.ToInt64()!=b.Length ||
      !FlushInstructionCache(h,(IntPtr)a,(UIntPtr)(uint)b.Length)||!Read(h,a,b.Length).SequenceEqual(b))
    throw new IOException("Horse summoning could not be verified in memory.");
  } finally {uint ignored;VirtualProtectEx(h,(IntPtr)a,(UIntPtr)(uint)b.Length,old,out ignored);}
 }
 public static void Validate(string dir) {
  if(!ZenEdition.IsInstalled(dir))throw new IOException("Unsupported Zen executable for horse summoning.");
 }
 public static void Enable(Process game) {
  game.Refresh();int gamebase=game.MainModule.BaseAddress.ToInt32();
  int[] Sites={gamebase+0x167c1c};
  byte[] blob;
  using(Stream s=Assembly.GetExecutingAssembly().GetManifestResourceStream("zen-horse.bin"))
  using(BinaryReader r=new BinaryReader(s))blob=r.ReadBytes((int)s.Length);
  int pe=BitConverter.ToInt32(blob,60),opt=pe+24;
  int imageSize=BitConverter.ToInt32(blob,opt+56),entry=BitConverter.ToInt32(blob,opt+16);
  if(BitConverter.ToInt32(blob,opt+28)!=Base||imageSize>0x10000||entry<0x1000||entry>=imageSize)
   throw new IOException("Invalid horse summoning payload.");
  IntPtr h=game.Handle;
  for(int i=0;i<Sites.Length;i++)if(!Read(h,Sites[i],Originals[i].Length).SequenceEqual(Originals[i]))throw new IOException("Horse summoning code differs from the supported game.");
  if(VirtualAllocEx(h,(IntPtr)Base,(UIntPtr)(uint)imageSize,0x3000,4)!=(IntPtr)Base)
   throw new IOException("The horse summoning option's memory address is unavailable.");
  bool installed=false,suspended=false;
  try {
   int sections=opt+BitConverter.ToUInt16(blob,pe+20);
   for(int i=0;i<BitConverter.ToUInt16(blob,pe+6);i++) {
    int s=sections+40*i,rva=BitConverter.ToInt32(blob,s+12),n=BitConverter.ToInt32(blob,s+16),offset=BitConverter.ToInt32(blob,s+20);
    if(rva<0||n<0||rva+n>imageSize||offset<0||offset+n>blob.Length)throw new IOException("Invalid horse summoning section.");
    if(n==0)continue;
    Write(h,Base+rva,blob.Skip(offset).Take(n).ToArray());
    uint ignored,protection=(BitConverter.ToUInt32(blob,s+36)&0x20000000)!=0?0x20u:2u;
    if(!VirtualProtectEx(h,(IntPtr)(Base+rva),(UIntPtr)(uint)n,protection,out ignored))throw new Win32Exception();
   }
   Write(h,Base+16384,BitConverter.GetBytes(gamebase));
   Write(h,Base+16388,BitConverter.GetBytes(gamebase+0x1bce7c));
   if(NtSuspendProcess(h)<0)throw new IOException("Could not pause game threads to safely enable the horse summoning option.");
   suspended=true;
   for(int i=0;i<Sites.Length;i++)if(!Read(h,Sites[i],Originals[i].Length).SequenceEqual(Originals[i]))throw new IOException("Horse summoning code changed during launch.");
   int[] targets={entry};
   int attempted=-1;
   try {
    for(int i=0;i<Sites.Length;i++) {
     byte[] jump=Enumerable.Repeat((byte)0x90,Originals[i].Length).ToArray();
     jump[0]=0xe8;BitConverter.GetBytes(Base+targets[i]-Sites[i]-5).CopyTo(jump,1);
     attempted=i;Write(h,Sites[i],jump);
    }
    installed=true;
   } catch {for(int i=attempted;i>=0;i--)Write(h,Sites[i],Originals[i]);throw;}
  } finally {
   if(suspended)NtResumeProcess(h);
   if(!installed)VirtualFreeEx(h,(IntPtr)Base,UIntPtr.Zero,0x8000);
  }
 }
}
