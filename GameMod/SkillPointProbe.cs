using System;
using System.Reflection;
using HarmonyLib;

// Read-only calibration: never alters experience, points, or purchases.
internal static class SkillPointProbe {
 static Action<string> log = _=>{};
 static Func<bool> locked=()=>false;
 static Action<int> observe=_=>{};
 static bool ready;
 static int lastEarned=-1, lastMax=-1;
 public static void Install(Harmony h, Action<string> writer, Func<bool> isLocked, Action<int> onEarned) {
  log=writer; locked=isLocked; observe=onEarned;
  var a=Assembly.Load("CodeBase");
  var t=a.GetType("CodeBase.Services.ConfigsService.ExperienceConfig",true)!;
  foreach(var name in new[]{"get_MaxSkillPoints","GetSkillPointsEarned"}) {
   try {
    var m=AccessTools.Method(t,name) ?? throw new MissingMethodException(name);
    h.Patch(m,postfix:new HarmonyMethod(typeof(SkillPointProbe).GetMethod(name=="get_MaxSkillPoints"?nameof(Max):nameof(Earned))));
    log("SKILL POINT PROBE PATCH OK "+name);
   } catch(Exception e) { log("SKILL POINT PROBE PATCH ERROR "+e); }
  }
  var skills=a.GetType("CodeBase.Services.DataMediatorService.SkillsDataMediator",true)!;
  try {
   foreach(var name in new[]{"CanPurchase","get_CanPurchaseAny","CalculatePointsUnspent","CalculateDisplayedPointsUnspent"}) {
    var m=AccessTools.Method(skills,name) ?? throw new MissingMethodException(name);
    h.Patch(m,postfix:new HarmonyMethod(typeof(SkillPointProbe).GetMethod(name.StartsWith("Calculate")?nameof(ZeroPoints):nameof(DenyPurchase))));
    log("SKILL LOCK PATCH OK "+name);
   }
   var ui=a.GetType("CodeBase.Components.UI.SkillNodePurchaseWriter",true)!;
   h.Patch(AccessTools.Method(ui,"AdvancedButton_OnUp") ?? throw new MissingMethodException("AdvancedButton_OnUp"),prefix:new HarmonyMethod(typeof(SkillPointProbe).GetMethod(nameof(PurchaseClick))));
   ready=true;
  } catch(Exception e) { log("SKILL LOCK PATCH ERROR "+e); }

 }
 public static void ZeroPoints(ref int __result) { if(locked()) __result=0; }
 public static void DenyPurchase(ref bool __result) { if(locked()) __result=false; }
 public static bool PurchaseClick(object __instance) {
  if(!locked()) return true;
  try {
   var facade=Read(__instance,"_facade");
   var id=Read(facade,"Id");
   var data=Read(__instance,"_dataMediator");
   var skills=Read(data,"Skills");
   return id!=null && skills!=null && skills.GetType().GetMethod("IsOwned")?.Invoke(skills,new[]{id}) is bool owned && owned;
  } catch { return false; }
 }
 static DateTime nextSample=DateTime.MinValue;
 static string lastSample="";
 static IntPtr lastPointer;
 static object Read(object o,string name) => o?.GetType().GetProperty(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)?.GetValue(o);
 public static void Sample(object mediator) {
  if(DateTime.UtcNow<nextSample) return;
  nextSample=DateTime.UtcNow.AddSeconds(1);
  try {
   var pointer=((Il2CppInterop.Runtime.InteropTypes.Il2CppObjectBase)mediator).Pointer;
   if(pointer!=lastPointer) { lastPointer=pointer; lastSample=""; }
   var config=Read(mediator,"_experienceConfig");
   var max=Read(config,"MaxSkillPoints");
   var earned=Read(mediator,"PointsEarned");
   var spent=Read(mediator,"PointsSpent");
   if(ready && SaveModeTest.Mode!="new_game_plus" && locked() && max is int limit && limit==63 && earned is int points) observe(points);
   var unspent=Read(Read(mediator,"PointsUnspent"),"CurrentValue");
   var displayed=Read(Read(mediator,"DisplayedPointsUnspent"),"CurrentValue");
   var sample=$"max={max ?? "null"} earned={earned ?? "null"} spent={spent ?? "null"} unspent={unspent ?? "null"} displayed={displayed ?? "null"}";
   if(sample!=lastSample) { lastSample=sample; log("SKILL POINT SAMPLE "+sample); }
  } catch(Exception e) { var msg="ERROR "+e.GetBaseException().Message; if(msg!=lastSample) { lastSample=msg; log("SKILL POINT SAMPLE "+msg); } }
 }
 public static void Max(int __result) { if(lastMax!=__result) { lastMax=__result; log("SKILL POINT MAX "+__result); } }
 public static void Earned(object __instance,int __0,int __result) {
  if(lastEarned==__result) return;
  lastEarned=__result;
  try {
   var p=__instance.GetType().GetProperty("MaxSkillPoints");
   if(p?.GetValue(__instance) is int max) Max(max);
   log($"SKILL POINT EARNED xp={__0} points={__result}");
  } catch(Exception e) { log("SKILL POINT PROBE ERROR "+e.Message); }
 }
}
