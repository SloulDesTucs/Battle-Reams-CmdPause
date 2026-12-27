using System;using System.Diagnostics;using System.IO;using System.Threading;using Microsoft.Win32;
internal static class ZenLaunch {
 internal static void Start(string folder,bool skip,bool campaign,bool horses){
  if(!ZenEdition.IsInstalled(folder))throw new IOException("This Zen Edition build is not supported.");
  if(campaign)ZenCampaign.Validate(folder);if(horses)ZenHorse.Validate(folder);
  if(Program.Running())throw new IOException("Battle Realms is already running.");
  string steam=Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam","SteamExe",null) as string;
  if(string.IsNullOrEmpty(steam)||!File.Exists(steam)){
   string install=Registry.GetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\WOW6432Node\Valve\Steam","InstallPath",null) as string;
   steam=Path.Combine(install??Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),"Steam"),"steam.exe");
  }
  if(!File.Exists(steam))throw new IOException("Steam could not be found. Install or open Steam before launching Zen Edition.");
  Process.Start(new ProcessStartInfo(steam,"-applaunch 1025600"){WorkingDirectory=Path.GetDirectoryName(steam),UseShellExecute=true});
  DateTime end=DateTime.UtcNow.AddSeconds(90);
  while(DateTime.UtcNow<end){
   foreach(Process game in Process.GetProcessesByName("Battle_Realms_F")){
    using(game){try{
     if(!string.Equals(Path.GetFullPath(game.MainModule.FileName),Path.GetFullPath(Program.Exe(folder)),StringComparison.OrdinalIgnoreCase))continue;
     ZenRuntime.Enable(game,folder,skip);ZenFoundations.Enable(game);if(campaign)ZenCampaign.Enable(game,folder);if(horses)ZenHorse.Enable(game);return;
    }catch(System.ComponentModel.Win32Exception){if(game.HasExited)continue;throw;}}
   }
   Thread.Sleep(100);
  }
  throw new IOException("Zen Edition did not start within 90 seconds. Open Steam and try again.");
 }
}
