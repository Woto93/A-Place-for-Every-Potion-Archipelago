using System;
using System.Reflection;
using HarmonyLib;
internal static class SafeReferenceProbe {
 static Action<string> log;
 static string Mode => SaveModeTest.Active ? SaveModeTest.Mode : "vanilla";
 static bool? lastPlus;
 static bool collecting;
 static int spawn,spawnOk,slot,slotOk,holder,holderOk,entry,entryOk;
 internal static void Install(Harmony h, Action<string> writer) {
  log=writer;
  var a=Assembly.Load("CodeBase");
  Add(h,a,"Components.Lab.LabPotionsPopulator","Populate",null,nameof(Begin),false);
  Add(h,a,"Components.Lab.LabPotionsPopulator","Report",new[]{typeof(int),typeof(int),typeof(int),typeof(int)},nameof(Report),false);
  Add(h,a,"Services.PotionsPersistenceService.PotionsPersistence","AdoptLab",new[]{typeof(int)},nameof(Adopt),false);
  Add(h,a,"Services.PotionsPersistenceService.PotionsPersistence","ClearAll",Type.EmptyTypes,nameof(Call),false);
  Add(h,a,"Components.Lab.LabPotionsPopulator","TrySpawn",null,nameof(Spawn),true);
  Add(h,a,"Components.Lab.LabPotionsPopulator","TrySpawnIntoSlot",null,nameof(Slot),true);
  Add(h,a,"Components.Lab.LabPotionsPopulator","TrySpawnOnHolder",null,nameof(Holder),true);
  Add(h,a,"Services.PotionsPersistenceService.PotionsPersistence","TryGetEntry",null,nameof(Entry),true);
  Add(h,a,"Services.PotionsPersistenceService.PotionsPersistence","BalanceLab",Type.EmptyTypes,nameof(Call),false);
  if(!SaveModeTest.Active) Add(h,a,"Services.PersistentDataService.GlobalProgress","get_IsNewGamePlus",Type.EmptyTypes,nameof(Plus),true);
 }
 static void Add(Harmony h,Assembly a,string type,string name,Type[] args,string hook,bool post) {
  try {
   var t=a.GetType("CodeBase."+type,true);
   var m=args==null?AccessTools.Method(t,name):AccessTools.Method(t,name,args);
   if(m==null || m.IsGenericMethod || m.IsAbstract) throw new MissingMethodException(type,name);
   var callback=typeof(SafeReferenceProbe).GetMethod(hook);
   if(post && m.ReturnType!=callback.GetParameters()[0].ParameterType) throw new InvalidOperationException("Return type mismatch");
   var hm=new HarmonyMethod(callback);
   if(post) h.Patch(m,postfix:hm); else h.Patch(m,prefix:hm);
   log("SAFE REFERENCE PATCH OK "+type+" "+m);
  }catch(Exception e){log("SAFE REFERENCE PATCH ERROR "+type+" "+name+" "+e.Message);}
 }
 public static void Call(MethodBase __originalMethod){log("SAFE REFERENCE CALL "+Mode+" "+__originalMethod.DeclaringType.Name+"."+__originalMethod.Name);}
 public static void Begin(){spawn=spawnOk=slot=slotOk=holder=holderOk=entry=entryOk=0;collecting=true;log("PLACEMENT BEGIN "+Mode);}
 public static void Spawn(bool __result){if(collecting){spawn++;if(__result)spawnOk++;}}
 public static void Slot(bool __result){if(collecting){slot++;if(__result)slotOk++;}}
 public static void Holder(bool __result){if(collecting){holder++;if(__result)holderOk++;}}
 public static void Entry(bool __result){if(collecting){entry++;if(__result)entryOk++;}}
 public static void Report(int __0,int __1,int __2,int __3){collecting=false;log($"SAFE REFERENCE REPORT {Mode} args={__0},{__1},{__2},{__3}");log($"PLACEMENT SUMMARY {Mode} spawn={spawnOk}/{spawn} slot={slotOk}/{slot} holder={holderOk}/{holder} persistence={entryOk}/{entry}");}
 public static void Adopt(int __0){log($"SAFE REFERENCE ADOPT {Mode} lab={__0}");}
 public static void Plus(bool __result){if(lastPlus!=__result){lastPlus=__result;log($"SAFE REFERENCE GLOBAL {Mode} IsNewGamePlus={__result}");}}
}
