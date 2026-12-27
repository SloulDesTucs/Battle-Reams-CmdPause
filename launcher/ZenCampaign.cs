using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;

internal static class ZenCampaign
{
 const int Base=0x3e000000;
 static readonly int[] StaticSites={0x4d76ed,0x4d4e16,0x4d7a07,0x4d8931,0x4d881f,0x55fcc0,0x4d828c};
 static readonly byte[][] Originals={Program.Hex("558becff7514"),Program.Hex("51e863fdffff"),Program.Hex("e97385ffff"),Program.Hex("558bec8b4934"),Program.Hex("558becff7520"),Program.Hex("e84afff9ff"),Program.Hex("558becf30f104518")};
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
 public static void Validate(string folder) {
  if(!ZenEdition.IsInstalled(folder))throw new IOException("Unsupported Zen executable.");
  for(int i=0;i<ZenCampaignData.Files.Length;i++) {
   string path=Path.Combine(folder,"Scripts",ZenCampaignData.Files[i]);
   if(!File.Exists(path)||Program.Hash(File.ReadAllBytes(path))!=ZenCampaignData.Hashes[i])throw new IOException("Unsupported Zen campaign script: "+ZenCampaignData.Files[i]);
  }
 }
 static byte[] Jump(int source,int target,int n,bool call) {
  byte[] b=Enumerable.Repeat((byte)0x90,n).ToArray();b[0]=(byte)(call?0xe8:0xe9);BitConverter.GetBytes(target-source-5).CopyTo(b,1);return b;
 }
 public static void Enable(Process game,string folder) {
  Validate(folder);game.Refresh();int delta=checked(game.MainModule.BaseAddress.ToInt32()-0x400000);
  int[] sites=StaticSites.Select(x=>x+delta).ToArray();IntPtr h=game.Handle;
  byte[] blob;using(Stream s=Assembly.GetExecutingAssembly().GetManifestResourceStream("zen-campaign.bin"))using(BinaryReader r=new BinaryReader(s))blob=r.ReadBytes((int)s.Length);
  int pe=BitConverter.ToInt32(blob,60),opt=pe+24,imageSize=BitConverter.ToInt32(blob,opt+56);
  if(BitConverter.ToInt32(blob,opt+28)!=Base||imageSize>0x10000)throw new IOException("Invalid Zen campaign payload.");
  for(int i=0;i<sites.Length;i++)if(!Read(h,sites[i],Originals[i].Length).SequenceEqual(Originals[i]))throw new IOException("Zen campaign code differs from the supported build.");
  int total=imageSize+4096,loadTramp=Base+imageSize,posTramp=loadTramp+32,fadeTramp=loadTramp+64;
  if(VirtualAllocEx(h,(IntPtr)Base,(UIntPtr)(uint)total,0x3000,0x40)!=(IntPtr)Base)throw new IOException("Zen campaign memory unavailable.");
  bool installed=false,suspended=false;int attempted=-1;
  try {
   int sections=opt+BitConverter.ToUInt16(blob,pe+20);
   for(int i=0;i<BitConverter.ToUInt16(blob,pe+6);i++){
    int s=sections+i*40,rva=BitConverter.ToInt32(blob,s+12),n=BitConverter.ToInt32(blob,s+16),offset=BitConverter.ToInt32(blob,s+20);
    if(rva<0||n<0||rva+n>imageSize||offset<0||offset+n>blob.Length)throw new IOException("Invalid Zen campaign section.");
    if(n>0)Write(h,Base+rva,blob.Skip(offset).Take(n).ToArray());
   }
   Write(h,loadTramp,Originals[0].Concat(Jump(loadTramp+6,sites[0]+6,5,false)).ToArray());
   Write(h,posTramp,Originals[4].Concat(Jump(posTramp+6,sites[4]+6,5,false)).ToArray());
   Write(h,fadeTramp,Originals[6].Concat(Jump(fadeTramp+8,sites[6]+8,5,false)).ToArray());
   Write(h,Base+ZenCampaignData.OriginalFade,BitConverter.GetBytes(fadeTramp));
   Write(h,Base+ZenCampaignData.GameBase,BitConverter.GetBytes(game.MainModule.BaseAddress.ToInt32()));
   Write(h,Base+ZenCampaignData.OriginalLoad,BitConverter.GetBytes(loadTramp));
   Write(h,Base+ZenCampaignData.OriginalPosition,BitConverter.GetBytes(posTramp));
   if(NtSuspendProcess(h)<0)throw new IOException("Could not suspend Zen for campaign installation.");suspended=true;
   for(int i=0;i<sites.Length;i++)if(!Read(h,sites[i],Originals[i].Length).SequenceEqual(Originals[i]))throw new IOException("Zen campaign code changed during installation.");
   for(int i=0;i<sites.Length;i++){attempted=i;Write(h,sites[i],Jump(sites[i],Base+ZenCampaignData.Targets[i],Originals[i].Length,i==5));}
   installed=true;
  }catch{if(suspended)for(int i=attempted;i>=0;i--)Write(h,sites[i],Originals[i]);throw;}
  finally{if(suspended)NtResumeProcess(h);if(!installed)VirtualFreeEx(h,(IntPtr)Base,UIntPtr.Zero,0x8000);}
 }
}
