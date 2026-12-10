using System;
using System.IO;
using System.Reflection;
using HarmonyLib;
using BepInEx;
internal static class SaveModeTest {
 static string key="";
 static bool backedUp;
 static Action<string> writer=_=>{};
 internal static string Mode=""; internal static bool Lock;
 static string Intent=>Path.Combine(Paths.BepInExRootPath,"APFEP-next-save-v82c.txt");
 internal static bool Active=>key.Length==64;
 internal static string Key=>key;
 internal static void Prepare(string identity,string mode,bool locked){if(!Valid(identity))throw new IOException("Invalid identity");File.WriteAllLines(Intent+".tmp",new[]{identity,mode,locked?"1":"0"});File.Move(Intent+".tmp",Intent,true);}
 static bool Valid(string s){if(s==null||s.Length!=64)return false;foreach(char c in s)if(!Uri.IsHexDigit(c))return false;return true;}
 internal static void Install(Harmony h,Action<string> log){
  writer=log;
  if(!File.Exists(Intent))return;
  var lines=File.ReadAllLines(Intent);File.Delete(Intent);
  if(lines.Length!=3)throw new IOException("Invalid intent format"); string candidate=lines[0]; Mode=lines[1]; Lock=lines[2]=="1"; if(Mode!="new_game"&&Mode!="new_game_plus"&&Mode!="new_game_plus_fresh")throw new IOException("Invalid mode");
  if(!Valid(candidate))throw new IOException("Invalid save test intent");
  var t=Assembly.Load("CodeBase").GetType("CodeBase.Services.SaveLoadService.SaveLoadService",true);
  var names=new[]{"SaveDirectoryPath","KeyToFilePath","TempFilePath","BackupFilePath"};
  var methods=new MethodInfo[4];for(int i=0;i<4;i++)methods[i]=AccessTools.Method(t,names[i])??throw new MissingMethodException(names[i]);
  try{foreach(var m in methods)h.Patch(m,postfix:new HarmonyMethod(typeof(SaveModeTest).GetMethod(nameof(Redirect))){priority=Priority.Last});key=candidate;log("SAVE TEST BOUND "+key);}catch{foreach(var m in methods)h.Unpatch(m,typeof(SaveModeTest).GetMethod(nameof(Redirect)));throw;}
 }
 public static void Redirect(MethodBase __originalMethod,ref string __result){
  if(!Active)return;
  string path=__result.Replace('\\','/');const string marker="/A Place for Every Potion";int i=path.IndexOf(marker,StringComparison.OrdinalIgnoreCase);if(i<0)throw new IOException("Unknown save path");
  string root=path.Substring(0,i+marker.Length),tail=path.Substring(i+marker.Length).TrimStart('/');string prefix="Archipelago-MenuTest44/"+key;
  if(tail==prefix||tail.StartsWith(prefix+"/",StringComparison.Ordinal))tail=tail.Substring(prefix.Length).TrimStart('/');
  if(tail.StartsWith("Archipelago",StringComparison.Ordinal))throw new IOException("Unexpected save path");
  string name=Path.GetFileName(tail).TrimStart('.');bool settings=name=="MachineSettings"||name.StartsWith("MachineSettings.",StringComparison.Ordinal)||name=="PlayerSettings"||name.StartsWith("PlayerSettings.",StringComparison.Ordinal);
  if(!settings && !backedUp){lock(typeof(SaveModeTest)){if(!backedUp){LocalBackup.Create(Path.Combine(root,prefix),key,writer);backedUp=true;}}}
  string target=Path.Combine(root,settings?tail:prefix+"/"+tail);Directory.CreateDirectory(__originalMethod.Name=="SaveDirectoryPath"?target:Path.GetDirectoryName(target));__result=target.Replace('\\','/');
 }
}
