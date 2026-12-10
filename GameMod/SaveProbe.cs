using System;
using System.Reflection;
using System.Collections.Generic;
using HarmonyLib;
internal static class SaveProbe {
 static Action<string> log=_=>{};
 static readonly HashSet<string> seen=new();
 public static void Install(Harmony h,Action<string> writer) {
  log=writer;
  try {
   var t=Assembly.Load("CodeBase").GetType("CodeBase.Services.SaveLoadService.SaveLoadService",true)!;
   foreach(var name in new[]{"SaveDirectoryPath","KeyToFilePath","TempFilePath","BackupFilePath"}) {
    try { h.Patch(AccessTools.Method(t,name) ?? throw new MissingMethodException(name),postfix:new HarmonyMethod(typeof(SaveProbe).GetMethod(nameof(PathSeen)))); log("SAVE PROBE PATCH OK "+name); }
    catch(Exception e) { log("SAVE PROBE PATCH ERROR "+name+" "+e.Message); }
   }
  } catch(Exception e) { log("SAVE PROBE ERROR "+e.Message); }
 }
 public static void PathSeen(MethodBase __originalMethod,string __result) {
  try { lock(seen) { var entry=__originalMethod.Name+" "+__result; if(seen.Count<100 && seen.Add(entry)) log("SAVE PROBE PATH "+entry); } } catch { }
 }
}
