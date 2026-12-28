using System;using System.IO;using System.Collections.Generic;using System.Text.RegularExpressions;using Microsoft.Win32;
internal static class ZenEdition {
 internal const string SupportedHash="43e589ef4ec1f642f880ccd3a66f4b43aec1381dea956b648c26cba724a78a62";
 internal static bool IsInstalled(string folder){try{return Program.Hash(File.ReadAllBytes(Program.Exe(folder)))==SupportedHash;}catch{return false;}}
 static string Settings {get{return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Battle Realms - CmdPause");}}
 internal static void Remember(string folder){Directory.CreateDirectory(Settings);File.WriteAllText(Path.Combine(Settings,"zen-folder.txt"),folder);}
 internal static int ReadChoice(){try{return File.ReadAllText(Path.Combine(Settings,"edition.txt")).Trim()=="Legacy"?0:1;}catch{return 1;}}
 internal static void RememberChoice(int choice){Directory.CreateDirectory(Settings);File.WriteAllText(Path.Combine(Settings,"edition.txt"),choice==1?"Zen Edition":"Legacy");}
 internal static string FindFolder(){
  try{string saved=File.ReadAllText(Path.Combine(Settings,"zen-folder.txt")).Trim();if(IsInstalled(saved))return saved;}catch{}

  var roots=new List<string>();
  foreach(string key in new[]{@"HKEY_CURRENT_USER\Software\Valve\Steam",@"HKEY_LOCAL_MACHINE\SOFTWARE\WOW6432Node\Valve\Steam"}){
   object value=Registry.GetValue(key,key.Contains("CURRENT_USER")?"SteamPath":"InstallPath",null);if(value is string)roots.Add((string)value);
  }
  roots.Add(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),"Steam"));
  foreach(string root in roots.ToArray()){
   try{foreach(Match m in Regex.Matches(File.ReadAllText(Path.Combine(root,"steamapps","libraryfolders.vdf")),"\\\"path\\\"\\s+\\\"([^\\\"]+)\\\""))roots.Add(m.Groups[1].Value.Replace(@"\\",@"\"));}catch{}
  }
  foreach(string root in roots){string folder=Path.Combine(root,"steamapps","common","Battle Realms");if(IsInstalled(folder))return folder;}
  return "";
 }
}
