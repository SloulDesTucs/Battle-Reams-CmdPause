using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;

internal static class Campaign
{
 const int Base = 0x31000000, Site = 0x4cad95;
 static readonly int[] Sites={Site,0x4c94e7,0x4cadd6,0x4cb6a4,0x4cb642,0x5481ea};
 static readonly byte[][] Originals={Program.Hex("ff7424108b4934"),Program.Hex("e9c6feffff"),Program.Hex("8b4934e9fe67ffff"),Program.Hex("558becff751c"),Program.Hex("558becff7520"),Program.Hex("e8a888ffff")};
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
    throw new IOException("Campaign option could not be verified in memory.");
  } finally {uint ignored;VirtualProtectEx(h,(IntPtr)a,(UIntPtr)(uint)b.Length,old,out ignored);}
 }
 public static void Validate(string dir) {
  CampaignLater.Validate(dir);
  if(Program.Hash(File.ReadAllBytes(Program.Exe(dir)))!=Program.Data.patched_sha256)
   throw new IOException("Install CmdPause before enabling the campaign option.");
  string[] files={"Dragon 3D_F.dll","Dragon 3E_F.dll","Cinematic_3_4_F.dll"};
  string[] hashes={"d99ea0b8befdcb0d62b20946379d4b0f62c79d3cfcc5d5e7d5e5df63707f5985","0e7177438b0acade91d8beabf1e6b2023829d3ce15b1f7304e0f4b8510de71d7","33f5b2308d8b78dd716eb3569f5525b4970ab755f8cf77aaf7c1e78c4ca500f5"};
  for(int i=0;i<files.Length;i++)
   if(Program.Hash(File.ReadAllBytes(Path.Combine(dir,"Scripts",files[i])))!=hashes[i])
    throw new IOException("The campaign option does not support this version of "+files[i]+". No campaign files were changed.");
 }
 public static void Enable(Process game) {
  byte[] blob;
  using(Stream s=Assembly.GetExecutingAssembly().GetManifestResourceStream("campaign.bin"))
  using(BinaryReader r=new BinaryReader(s))blob=r.ReadBytes((int)s.Length);
  int pe=BitConverter.ToInt32(blob,60),opt=pe+24;
  int imageSize=BitConverter.ToInt32(blob,opt+56),entry=BitConverter.ToInt32(blob,opt+16);
  if(BitConverter.ToInt32(blob,opt+28)!=Base||imageSize>0x10000||entry<0x1000||entry>=imageSize)
   throw new IOException("Invalid campaign payload.");
  IntPtr h=game.Handle;
  for(int i=0;i<Sites.Length;i++)if(!Read(h,Sites[i],Originals[i].Length).SequenceEqual(Originals[i]))throw new IOException("Campaign code differs from the supported game.");
  if(VirtualAllocEx(h,(IntPtr)Base,(UIntPtr)(uint)imageSize,0x3000,4)!=(IntPtr)Base)
   throw new IOException("The campaign option's memory address is unavailable.");
  bool installed=false,suspended=false;
  try {
   int sections=opt+BitConverter.ToUInt16(blob,pe+20);
   for(int i=0;i<BitConverter.ToUInt16(blob,pe+6);i++) {
    int s=sections+40*i,rva=BitConverter.ToInt32(blob,s+12),n=BitConverter.ToInt32(blob,s+16),offset=BitConverter.ToInt32(blob,s+20);
    if(rva<0||n<0||rva+n>imageSize||offset<0||offset+n>blob.Length)throw new IOException("Invalid campaign section.");
    if(n==0)continue;
    Write(h,Base+rva,blob.Skip(offset).Take(n).ToArray());
    uint ignored,protection=(BitConverter.ToUInt32(blob,s+36)&0x20000000)!=0?0x20u:2u;
    if(!VirtualProtectEx(h,(IntPtr)(Base+rva),(UIntPtr)(uint)n,protection,out ignored))throw new Win32Exception();
   }
   if(NtSuspendProcess(h)<0)throw new IOException("Could not pause game threads to safely enable the campaign option.");
   suspended=true;
   for(int i=0;i<Sites.Length;i++)if(!Read(h,Sites[i],Originals[i].Length).SequenceEqual(Originals[i]))throw new IOException("Campaign code changed during launch.");
   int[] targets={entry,CampaignHooks.Get,CampaignHooks.Control,CampaignHooks.Move,CampaignHooks.Position,CampaignHooks.KeepLoad};
   int attempted=-1;
   try {
    for(int i=0;i<Sites.Length;i++) {
     byte[] jump=Enumerable.Repeat((byte)0x90,Originals[i].Length).ToArray();
     jump[0]=(byte)(Sites[i]==0x5481ea?0xe8:0xe9);BitConverter.GetBytes(Base+targets[i]-Sites[i]-5).CopyTo(jump,1);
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
