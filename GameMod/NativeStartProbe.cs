using System;
using System.Reflection;
using HarmonyLib;
internal static class NativeStartProbe {
 static Action<string> log;
 static object progress;
 static bool prepared;
 static object Read(object o,string name){return o?.GetType().GetProperty(name,BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic)?.GetValue(o);}
 static void Snapshot(object instance,string phase){
  try {
   var service=Read(instance,"_persistentDataService");
   if(service!=null){foreach(var m in service.GetType().GetMethods())if(m.Name=="Get" && m.IsGenericMethodDefinition && m.GetGenericArguments().Length==1 && m.GetParameters().Length==0){progress=m.MakeGenericMethod(Assembly.Load("CodeBase").GetType("CodeBase.Services.PersistentDataService.GlobalProgress",true)).Invoke(service,null);break;}}
   log($"NATIVE PROGRESS {phase} games={Read(progress,"NewGamesStarted")} highest={Read(progress,"HighestCompletedLab")} first={Read(progress,"IsFirstLaunch")} reward={Read(progress,"LabRewardShown")}");
   var lab=Read(Read(instance,"_dataMediator"),"Lab");
   log($"NATIVE LAB {phase} current={Read(lab,"CurrentLabNumber")} unlocked={Read(lab,"UnlockedLabNumber")} new={Read(lab,"NewGameLabNumber")}");
  }catch(Exception e){log("NATIVE PROGRESS ERROR "+phase+" "+e);}
 }
 public static void Before(object __instance,MethodBase __originalMethod){
  Snapshot(__instance,__originalMethod.Name+" before");
  if(prepared || !SaveModeTest.Active || SaveModeTest.Mode=="new_game" || __originalMethod.Name!="Enter")return;
  try {
   if(!(Read(progress,"NewGamesStarted") is int games) || games!=0 || !(Read(progress,"IsFirstLaunch") is bool first) || !first)return;
   var p=progress.GetType().GetProperty("NewGamesStarted");
   if(p==null || !p.CanWrite)throw new MissingMemberException("NewGamesStarted setter");
   p.SetValue(progress,1);prepared=true;
   // Only the existing isolated fresh NG+ preparation path is changed.
   var firstProperty=progress.GetType().GetProperty("IsFirstLaunch");
   if(firstProperty==null || !firstProperty.CanWrite)throw new MissingMemberException("IsFirstLaunch setter");
   firstProperty.SetValue(progress,false);
   log("NATIVE FIRST LAUNCH CORRECTION before=True after="+Read(progress,"IsFirstLaunch"));
   if(Read(progress,"HighestCompletedLab") is int highest && highest==0){
    var highestProperty=progress.GetType().GetProperty("HighestCompletedLab");
    if(highestProperty==null || !highestProperty.CanWrite)throw new MissingMemberException("HighestCompletedLab setter");
    highestProperty.SetValue(progress,1);
    log("NATIVE COMPLETED LAB CORRECTION before=0 after="+Read(progress,"HighestCompletedLab"));
   }
   if(Read(progress,"LabRewardShown") is bool reward && !reward){
    var rewardProperty=progress.GetType().GetProperty("LabRewardShown");
    if(rewardProperty==null || !rewardProperty.CanWrite)throw new MissingMemberException("LabRewardShown setter");
    rewardProperty.SetValue(progress,true);
    log("NATIVE REWARD CORRECTION before=False after="+Read(progress,"LabRewardShown"));
   }
   log("NATIVE NG+ PREPARE games=0 -> "+Read(progress,"NewGamesStarted"));
  }catch(Exception e){log("NATIVE NG+ PREPARE ERROR "+e);}
 }
 public static void After(object __instance,MethodBase __originalMethod){Snapshot(__instance,__originalMethod.Name+" after");}
 internal static void Install(Harmony h,Action<string> writer){
  log=writer;var a=Assembly.Load("CodeBase");
  var g=a.GetType("CodeBase.Services.PersistentDataService.GlobalProgress",true);
  h.Patch(AccessTools.Method(g,"get_IsNewGamePlus"),postfix:new HarmonyMethod(typeof(NativeStartProbe).GetMethod(nameof(Plus))));
  var t=a.GetType("CodeBase.Services.GameStateMachineService.NewGameState",true);
  foreach(var m in t.GetMethods(BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.DeclaredOnly))if(m.Name=="Enter"||m.Name=="ResetPlaythrough"||m.Name=="CountNewGame") {h.Patch(m,prefix:new HarmonyMethod(typeof(NativeStartProbe).GetMethod(m.Name=="ResetPlaythrough" && m.GetParameters().Length==2 ? nameof(Reset) : m.Name=="Enter" && m.GetParameters().Length==1 ? nameof(Enter) : nameof(Trace))));h.Patch(m,prefix:new HarmonyMethod(typeof(NativeStartProbe).GetMethod(nameof(Before))),postfix:new HarmonyMethod(typeof(NativeStartProbe).GetMethod(nameof(After))));log("START PROBE PATCH OK "+m+" params="+string.Join(",",Array.ConvertAll(m.GetParameters(),p=>p.Name)));}
 }
 public static void Reset(ref bool __0,ref bool __1){
  if(!SaveModeTest.Active)return;
  bool old0=__0,old1=__1;
  __0=SaveModeTest.Mode!="new_game";
  __1=SaveModeTest.Mode=="new_game_plus";
  log($"NATIVE RESET mode={SaveModeTest.Mode} original={old0},{old1} effective={__0},{__1}");
 }
 public static void Enter(ref bool __0){
  if(!SaveModeTest.Active)return;
  bool old=__0;__0=SaveModeTest.Mode=="new_game_plus";
  log($"NATIVE ENTER mode={SaveModeTest.Mode} original={old} effective={__0}");
 }
 static bool? last;
 public static void Plus(ref bool __result){bool original=__result;if(last!=original){last=original;log("NATIVE PLUS original="+original+" effective="+__result+" mode="+SaveModeTest.Mode);}}
 public static void Trace(MethodBase __originalMethod,object[] __args){log("NATIVE START "+__originalMethod.Name+" args="+string.Join(",",__args));}
}
