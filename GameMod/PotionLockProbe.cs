using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;

// Read-only audit: never suppress spawning or modify persistence.
internal static class PotionLockProbe {
 static Action<string> log;
 static bool active;
 static int errors, spawned;
 static readonly HashSet<int> seen = new();
 static readonly Dictionary<string,int> families = new();
 static readonly Dictionary<string,int> units = new();
 static readonly Dictionary<string,int> usable = new();
 static PropertyInfo uid, family, kind, birth;
 static readonly Dictionary<int,string> birthRows=new();
 public static void Install(Harmony h, Action<string> writer) {
  log=writer;
  try {
   var a=Assembly.Load("CodeBase");
   var t=a.GetType("CodeBase.Components.Lab.LabPotionsPopulator",true);
   var e=a.GetType("CodeBase.Services.ConfigsService.PotionManifestEntry",true);
   uid=e.GetProperty("Uid"); family=e.GetProperty("LabelFamily"); kind=e.GetProperty("Kind"); birth=e.GetProperty("BirthUnits");
   if(uid==null || family==null || kind==null || birth==null) throw new MissingMemberException("Manifest properties");
   var spawn=AccessTools.Method(t,"TrySpawn");
   if(spawn==null || spawn.ReturnType!=typeof(bool) || spawn.GetParameters()[0].ParameterType!=e) throw new InvalidOperationException("Spawn signature");
   h.Patch(AccessTools.Method(t,"Populate"),prefix:new HarmonyMethod(typeof(PotionLockProbe).GetMethod(nameof(Begin))));
   h.Patch(spawn,postfix:new HarmonyMethod(typeof(PotionLockProbe).GetMethod(nameof(Spawn))));
   h.Patch(AccessTools.Method(t,"Report",new[]{typeof(int),typeof(int),typeof(int),typeof(int)}),postfix:new HarmonyMethod(typeof(PotionLockProbe).GetMethod(nameof(Report))));
   log("POTION LOCK AUDIT PATCH OK (read only)");
  } catch(Exception ex){log("POTION LOCK AUDIT INSTALL ERROR "+ex.Message);}
 }
 public static void Begin(){active=true;errors=spawned=0;seen.Clear();birthRows.Clear();families.Clear();units.Clear();usable.Clear();}
 static void Add(Dictionary<string,int> d,string key){int n;d.TryGetValue(key,out n);d[key]=n+1;}
 public static void Spawn(object __0,bool __result){
  if(!active || !__result || __0==null)return;
  spawned++;
  try {
   int id=(int)uid.GetValue(__0); if(!seen.Add(id))return;
   string f=family.GetValue(__0).ToString(), k=kind.GetValue(__0).ToString();
   Add(families,k+"/"+f);
   var arr=birth.GetValue(__0); if(arr==null)return;
   var t=arr.GetType(); var length=t.GetProperty("Length"); var item=t.GetProperty("Item",new[]{typeof(int)});
   if(length==null || item==null)throw new MissingMemberException("BirthUnits array access");
   int n=Convert.ToInt32(length.GetValue(arr)); if(n<0 || n>256)throw new InvalidOperationException("BirthUnits length "+n);
   var distinct=new HashSet<string>(); var row=new List<string>();
   for(int i=0;i<n;i++){string u=item.GetValue(arr,new object[]{i}).ToString();Add(units,f+"/"+u);distinct.Add(u);row.Add(u);}
   birthRows[id]=k+"|"+f+"|"+string.Join(",",row);
   foreach(string u in distinct)Add(usable,k+"/"+u);
  }catch(Exception ex){if(++errors<=3)log("POTION LOCK AUDIT READ ERROR "+ex.GetBaseException().Message);}
 }
 public static void Report(){if(!active)return;active=false;foreach(var row in birthRows)log("ESSENCE CATALOG uid="+row.Key+" data="+row.Value);log("ESSENCE CATALOG SUMMARY rows="+birthRows.Count+" errors="+errors);log($"POTION LOCK AUDIT SUMMARY spawned={spawned} unique={seen.Count} errors={errors}");foreach(var p in families)log("POTION LOCK FAMILY "+p.Key+"="+p.Value);foreach(var p in units)log("POTION LOCK BIRTH UNITS "+p.Key+"="+p.Value);foreach(var p in usable)log("POTION LOCK USABLE "+p.Key+"="+p.Value);}
}
