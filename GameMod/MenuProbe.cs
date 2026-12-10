using System;
using System.Reflection;
using System.Linq;
using HarmonyLib;
internal static class MenuProbe {
 static Action<string> log=_=>{};
 public static void Install(Harmony h,Action<string> writer) {
  log=writer;
  var a=Assembly.Load("CodeBase");
  foreach(var name in new[]{"AdvancedButtonContinueStarter","AdvancedButtonNewGameStarter","ContinueButtonVisibilityUpdater","NewGamePlusTermSwitcher"}) {
   var t=a.GetType("CodeBase.Components.UI."+name);
   if(t==null) continue;
   foreach(var m in t.GetMethods(BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.DeclaredOnly).Where(m=>!m.IsGenericMethod && new[]{"Awake","Start","OnEnable","OnDisable","AdvancedButton_OnUp"}.Contains(m.Name))) Patch(h,m,nameof(Event));
  }
  var state=a.GetType("CodeBase.Services.GameStateMachineService.GameStateMachine");
  if(state!=null) foreach(var m in state.GetMethods().Where(m=>m.Name=="Enter" && !m.IsGenericMethod && m.GetParameters().Length==1)) Patch(h,m,nameof(State));
 }
 static void Patch(Harmony h,MethodInfo m,string hook) {try {h.Patch(m,prefix:new HarmonyMethod(typeof(MenuProbe).GetMethod(hook)));log("MENU PROBE PATCH OK "+m.DeclaringType!.Name+"::"+m.Name);}catch(Exception e){log("MENU PROBE PATCH ERROR "+m.Name+" "+e.Message);}}
 public static void Event(MethodBase __originalMethod,object __instance) {try {log("MENU EVENT "+__originalMethod.DeclaringType!.Name+"::"+__originalMethod.Name); var go=__instance.GetType().GetProperty("gameObject")?.GetValue(__instance); if(go!=null) {var tr=go.GetType().GetProperty("transform")?.GetValue(go); string path=""; for(int i=0;i<12 && tr!=null;i++){var n=tr.GetType().GetProperty("name")?.GetValue(tr);if(n==null)break;path="/"+n+path;tr=tr.GetType().GetProperty("parent")?.GetValue(tr);} log("MENU OBJECT "+path);}}catch(Exception e){log("MENU PROBE READ ERROR "+e.Message);}}
 public static void State(MethodBase __originalMethod,object __0) {try{log("MENU STATE ENTER "+__0);}catch{}}
}
