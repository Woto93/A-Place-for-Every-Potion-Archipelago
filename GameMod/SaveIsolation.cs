using System;
using System.IO;
using System.Reflection;
using System.Threading;
using HarmonyLib;
internal static class SaveIsolation {
 static bool enabled, installed;
 static string directory;
 static Action<string> log=_=>{};
 public static bool Ready { get; private set; }
 public static void Install(Harmony h, ApClient client, Action<string> writer) {
  log=writer; enabled=client.Enabled;
  if(!enabled) return;
  var t=Assembly.Load("CodeBase").GetType("CodeBase.Services.SaveLoadService.SaveLoadService",true)!;
  foreach(var name in new[]{"SaveDirectoryPath","KeyToFilePath","TempFilePath","BackupFilePath"}) {
   var m=AccessTools.Method(t,name) ?? throw new MissingMethodException(name);
   h.Patch(m,postfix:new HarmonyMethod(typeof(SaveIsolation).GetMethod(nameof(Redirect))) { priority=Priority.Last });
   log("SAVE ISOLATION PATCH OK "+name);
  }
  installed=true;
 }
 public static void Bind(ApClient client,Action<string> writer) {
  if(!enabled || !installed) return;
  var until=DateTime.UtcNow.AddSeconds(15);
  string key;
  while((key=client.SaveKey())==null && DateTime.UtcNow<until) Thread.Sleep(100);
  directory=key==null ? "quarantine-"+Guid.NewGuid().ToString("N") : key;
  Ready=key!=null;
  writer("SAVE ISOLATION BOUND "+directory+" ready="+Ready);
 }
 public static void Redirect(MethodBase __originalMethod,ref string __result) {
  if(!enabled) return;
  if(directory==null) throw new InvalidOperationException("AP save identity not initialized");
  var path=__result.Replace('\\','/');
  const string marker="/A Place for Every Potion";
  int i=path.IndexOf(marker,StringComparison.OrdinalIgnoreCase);
  if(i<0) throw new IOException("Unrecognized game save path");
  int end=i+marker.Length;
  string root=path.Substring(0,end), tail=path.Substring(end).TrimStart('/');
  string prefix="Archipelago/"+directory;
  bool already=tail==prefix || tail.StartsWith(prefix+"/",StringComparison.Ordinal);
  if(already) tail=tail.Substring(prefix.Length).TrimStart('/');
  var name=Path.GetFileName(tail).TrimStart('.');
  if(name=="MachineSettings" || name.StartsWith("MachineSettings.",StringComparison.Ordinal) || name=="PlayerSettings" || name.StartsWith("PlayerSettings.",StringComparison.Ordinal)) {
   __result=Path.Combine(root,tail).Replace('\\','/');
   Directory.CreateDirectory(Path.GetDirectoryName(__result)!);
   lock(seen) if(seen.Add(__result)) log("SAVE SETTINGS SHARED "+__result);
   return;
  }
  if(tail.StartsWith("Archipelago/",StringComparison.Ordinal)) throw new IOException("Unexpected AP save identity");
  var target=Path.Combine(root,"Archipelago",directory,tail);
  if(Ready) SaveBackup.Bind(Path.Combine(root,"Archipelago",directory));
  Directory.CreateDirectory(__originalMethod.Name=="SaveDirectoryPath" ? target : Path.GetDirectoryName(target)!);
  __result=target.Replace('\\','/');
  lock(seen) if(seen.Add(__result)) log("SAVE ISOLATION PATH "+__originalMethod.Name+" "+__result);
 }
 static readonly System.Collections.Generic.HashSet<string> seen=new();
}
