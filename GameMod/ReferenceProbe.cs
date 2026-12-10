using System;
using System.Reflection;
using HarmonyLib;
internal static class ReferenceProbe {
 static Action<string> log;
 static Assembly assembly;
 static string Mode => SaveModeTest.Active ? SaveModeTest.Mode : "vanilla";
 static object Read(object o,string n) { try { return o?.GetType().GetProperty(n,BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic)?.GetValue(o); } catch { return null; } }
 static string Values(object o,params string[] names) { return string.Join(" ",Array.ConvertAll(names,n=>n+"="+(Read(o,n)?.ToString()??"unavailable"))); }
 static object Get(object service,string type) {
  if(service==null)return null;
  foreach(var m in service.GetType().GetMethods()) if(m.Name=="Get" && m.IsGenericMethodDefinition && m.GetGenericArguments().Length==1 && m.GetParameters().Length==0) return m.MakeGenericMethod(assembly.GetType("CodeBase.Services.PersistentDataService."+type,true)).Invoke(service,null);
  return null;
 }
 internal static void Install(Harmony h,Action<string> writer) {
  log=writer; assembly=Assembly.Load("CodeBase");
  Patch(h,"Services.GameStateMachineService.ContinueGameState","Enter",nameof(State));
  Patch(h,"Services.GameStateMachineService.LoadLevelState","Enter",nameof(State));
  Patch(h,"Services.GameStateMachineService.LoadLevelState","Exit",nameof(State));
  Patch(h,"Services.GameStateMachineService.NewGameState","Enter",nameof(State));
  Patch(h,"Components.UI.NewGamePlusTermSwitcher","Awake",nameof(Menu));
  Patch(h,"Services.PotionsPersistenceService.PotionsPersistence","ClearAll",nameof(Trace));
  Patch(h,"Services.PotionsPersistenceService.PotionsPersistence","AdoptLab",nameof(Trace));
  Patch(h,"Components.Lab.LabPotionsPopulator","Populate",nameof(Trace));
  Patch(h,"Components.Lab.LabPotionsPopulator","Report",nameof(Report));
 }
 static void Patch(Harmony h,string type,string method,string hook) {
  try { var t=assembly.GetType("CodeBase."+type,true); foreach(var m in t.GetMethods(BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.DeclaredOnly)) if(m.Name==method && !m.IsGenericMethod) { h.Patch(m,postfix:new HarmonyMethod(typeof(ReferenceProbe).GetMethod(hook))); log("REFERENCE PATCH OK "+type+" "+m); } } catch(Exception e){log("REFERENCE PATCH ERROR "+type+" "+method+" "+e.Message);}
 }
 public static void State(object __instance,MethodBase __originalMethod) {
  try { var s=Read(__instance,"_persistentDataService"); var g=Get(s,"GlobalProgress"); var p=Get(s,"PlayerProgress"); string phase=Mode+" "+__originalMethod.DeclaringType.Name+"."+__originalMethod.Name;
   log("REFERENCE GLOBAL "+phase+" "+Values(g,"NewGamesStarted","GamesContinued","HighestCompletedLab","IsFirstLaunch","IsNewGamePlus","LabRewardShown","PotionsFinished","PotionsShelvedHome"));
   log("REFERENCE PLAYER "+phase+" "+Values(p,"GameStarted","LabCompleted","LabSummaryShown","LabManifestHash","DeclinedManifestHash","EarnedExperience","StartingExperience","LateLevelsCaughtUp","PaysRaisedSkillPrices","SeparatorLoopsCaughtUp")+" OwnedCount="+(Read(Read(p,"OwnedSkills"),"Count")?.ToString()??"unavailable"));
  }catch(Exception e){log("REFERENCE STATE ERROR "+e.Message);}
 }
 public static void Menu(object __instance) {try {var lab=Read(Read(__instance,"_dataMediator"),"Lab");log("REFERENCE MENU "+Mode+" "+Values(lab,"CurrentLabNumber","UnlockedLabNumber","NewGameLabNumber"));}catch(Exception e){log("REFERENCE MENU ERROR "+e.Message);}}
 public static void Trace(MethodBase __originalMethod) {log("REFERENCE CALL "+Mode+" "+__originalMethod.DeclaringType.Name+"."+__originalMethod.Name);}
 public static void Report(object __instance,int __0,int __1,int __2,int __3) {try {log("REFERENCE POPULATION "+Mode+" report="+__0+","+__1+","+__2+","+__3+" "+Values(__instance,"PotionCount","IsPopulated"));}catch(Exception e){log("REFERENCE REPORT ERROR "+e.Message);}}
}
