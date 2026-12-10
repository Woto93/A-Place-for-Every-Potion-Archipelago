using System;
using System.Linq;
using System.Runtime.InteropServices;
using System.Reflection;
using System.Collections.Concurrent;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;
using Il2CppInterop.Runtime.Injection;
public static class Traps {
 static readonly string[] Names={"Drop Everything",null,"Jump Lock","Sprint Lock",null,"Auto Shelve Lock","Separator Lock",null};
 static readonly ConcurrentQueue<(int,int)> Pending=new();
 static readonly float[] Until=new float[8];
 static readonly int[] Hooks=new int[8];
 static readonly Dictionary<MethodBase,int> Gates=new();
 static object picker;
 static MethodInfo drop;
 static int dropRemaining; static float nextDrop, dropReady;
 static volatile bool completed;
 static readonly ConcurrentQueue<int> DeathPending=new();
 internal static void Complete(){if(completed)return;completed=true;log("TRAP GOAL PROTECTION enabled");}
 internal static void TestDeath(){if(DebugMenu&&!completed){log("DEATHLINK MANUAL TEST");Death(30);}}
 internal static void Death(int duration){if(!completed)DeathPending.Enqueue(duration);}

 internal static bool DebugMenu;
 internal static string Name(int i)=>Names[i];
 internal static bool Enabled(int i)=>i>=0&&i<Names.Length&&Names[i]!=null;
 internal static void Trace(string message)=>log(message);
 internal static void Test(int i){if(completed||!DebugMenu||!Enabled(i))return;Pending.Enqueue((i,20));log("TRAP REQUEST manual "+Names[i]);}
 internal static void Reset(){dropRemaining=0;Array.Clear(Until,0,Until.Length);while(Pending.TryDequeue(out _)){}while(DeathPending.TryDequeue(out _)){}log("TRAP RESET");}
 static Action<string> log=_=>{};
 internal static void Accept(int previous,long[] ordered,int duration,Action<string> writer){
  if(completed)return;
  for(int i=previous;i<ordered.Length;i++){long n=ordered[i]-120090000L;if(n>=0&&n<8&&Enabled((int)n)){Pending.Enqueue(((int)n,duration));writer("TRAP RECEIVED index="+i+" name="+Names[n]);}}
 }
 static readonly bool[] Reported=new bool[8];
 static void Hit(int i){if(!Reported[i]){Reported[i]=true;log("TRAP HOOK CALL "+Names[i]);}}
 static bool Active(int i)=>!completed&&Until[i]>Time.realtimeSinceStartup;
 internal static bool ShelveBlocked=>Active(5);
 internal static bool CollectBlocked=>dropRemaining>0;
 internal static void Install(Harmony h,Action<string> writer,bool debug){
  DebugMenu=debug;log=writer;var a=Assembly.Load("CodeBase");
  // Only patch known boolean gates or explicitly named void action methods. Never change saved skills.
  foreach(var t in a.GetTypes()){
   if(t.FullName==null || !t.FullName.StartsWith("CodeBase."))continue;
   bool hero=t.FullName.Contains(".Hero.");
   foreach(var m in t.GetMethods(BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.DeclaredOnly)){
    if(m.IsAbstract||m.IsGenericMethod)continue;
    int id=-1;string n=m.Name;
    if(t.Name=="HeroJumper" && n=="TryPerformJump" && m.GetParameters().Length==0 && m.ReturnType==typeof(void))id=2;
    if((t.Name=="HeroSprintToggler"||t.Name=="HeroMover") && (n=="get_IsSprintRequested"||n=="get_IsSprinting"||n=="WasSprintTapped") && m.GetParameters().Length==0 && m.ReturnType==typeof(bool))id=3;
    if(t.Name=="HeroApronShelver" && n=="Update" && m.ReturnType==typeof(void))id=5;
    if(t.Name=="EssenceLoopCirculator" && n=="Update" && m.ReturnType==typeof(void))id=6;
    if(n=="get_AutoShelveEnabled" && m.GetParameters().Length==0 && m.ReturnType==typeof(bool))id=5;
    if(t.FullName.Contains(".EssenceSeparator.") && n=="get_IsUnlocked")id=6;
    
    if(id>=0 && (m.ReturnType==typeof(bool)||m.ReturnType==typeof(void))){try{
     Gates[m]=id; if(m.ReturnType==typeof(bool)&&n.StartsWith("Try"))h.Patch(m,prefix:new HarmonyMethod(typeof(Traps).GetMethod(nameof(TryGate))));else if(m.ReturnType==typeof(bool))h.Patch(m,postfix:new HarmonyMethod(typeof(Traps).GetMethod(nameof(BoolGate))){priority=Priority.Last});else h.Patch(m,prefix:new HarmonyMethod(typeof(Traps).GetMethod(nameof(VoidGate))));Hooks[id]++;log("TRAP HOOK "+Names[id]+" "+t.FullName+"::"+n);
    }catch(Exception e){Gates.Remove(m);log("TRAP HOOK ERROR "+e.Message);}}
    if(t.Name=="HeroConfig" && n=="get_WalkSpeed" && m.ReturnType==typeof(float) && m.GetParameters().Length==0){try{h.Patch(m,postfix:new HarmonyMethod(typeof(Traps).GetMethod(nameof(CaptureWalkSpeed))));}catch(Exception e){log("TRAP WALK CAPTURE ERROR "+e.Message);}}
    if(t.Name=="HeroMover" && n=="get_IsSprinting" && m.ReturnType==typeof(bool) && m.GetParameters().Length==0)sprintState=m;
    if(t.Name=="HeroMover" && n=="ApplySpeed" && m.ReturnType==typeof(Vector2) && m.GetParameters().Length==1 && m.GetParameters()[0].ParameterType==typeof(Vector2)){try{h.Patch(m,postfix:new HarmonyMethod(typeof(Traps).GetMethod(nameof(PlanarSpeed))){priority=Priority.Last});Hooks[3]++;log("TRAP MOVEMENT HOOK "+m);}catch(Exception e){log("TRAP HOOK ERROR "+e.Message);}}
    if(t.Name=="HeroMover" && (n=="Update"||n=="FixedUpdate"||n=="Movement") && m.ReturnType==typeof(void)){try{h.Patch(m,prefix:new HarmonyMethod(typeof(Traps).GetMethod(nameof(MeasureBefore))),postfix:new HarmonyMethod(typeof(Traps).GetMethod(nameof(MeasureAfter))));log("TRAP MOVEMENT PROBE "+m);}catch(Exception e){log("TRAP PROBE ERROR "+e.Message);}}
    if(t.Name=="HeroMover"||t.Name=="HeroSprintToggler")log("TRAP MOVEMENT CANDIDATE "+t.FullName+"::"+m);
    if(t.Name=="HeroPotionPicker" && n=="TryDrop" && m.ReturnType==typeof(void) && m.GetParameters().Length==0){drop=m;}
    if(t.Name=="HeroPotionPicker" && n=="Update" && m.ReturnType==typeof(void) && m.GetParameters().Length==0){try{h.Patch(m,postfix:new HarmonyMethod(typeof(Traps).GetMethod(nameof(CapturePicker))));Hooks[0]++;log("TRAP PICKER CAPTURE "+m);}catch(Exception e){log("TRAP CAPTURE ERROR "+e.Message);}}
    if((hero||t.FullName.Contains(".Hand.")) && (n.Contains("Drop")||n.Contains("Release")))log("TRAP DROP CANDIDATE "+t.FullName+"::"+m);
   }
  }
  if(drop==null)Hooks[0]=0;
  for(int i=0;i<8;i++)if(Enabled(i))log("TRAP SUPPORT "+Names[i]+" hooks="+Hooks[i]);
  ClassInjector.RegisterTypeInIl2Cpp<TrapView>();var go=new GameObject("APFEP Traps");UnityEngine.Object.DontDestroyOnLoad(go);go.AddComponent<TrapView>();
 }
 public static void CapturePicker(object __instance){picker=__instance;}
 public static void BoolGate(MethodBase __originalMethod,ref bool __result){if(Gates.TryGetValue(__originalMethod,out int i)&&Active(i)){Hit(i);__result=false;}}
 public static bool TryGate(MethodBase __originalMethod,ref bool __result){if(VoidGate(__originalMethod))return true;__result=false;return false;}
 public static bool VoidGate(MethodBase __originalMethod){if(!Gates.TryGetValue(__originalMethod,out int i)||!Active(i))return true;Hit(i);return false;}
 static float walkSpeed;
 static MethodInfo sprintState;
 static float nextMeasure;
 public static void CaptureWalkSpeed(float __result){if(__result>0 && !float.IsNaN(__result) && !float.IsInfinity(__result))walkSpeed=__result;}
 public static void PlanarSpeed(object __instance,ref Vector2 __result){
  float before=__result.magnitude;
  if(Active(3)&&walkSpeed>0&&before>walkSpeed){Hit(3);__result=Vector2.ClampMagnitude(__result,walkSpeed);}
  else if(!Active(3)&&ProgressiveQoL.SprintLevel>0&&IsNativeSprinting(__instance)){__result*=ProgressiveQoL.SprintMultiplier;}
  if(Active(3)&&before>0&&Time.realtimeSinceStartup>=nextMeasure){nextMeasure=Time.realtimeSinceStartup+1f;log("TRAP PLANAR SPEED before="+before+" after="+__result.magnitude+" walk="+walkSpeed);}
 }
 static bool sprintProbeFailed;
 static bool IsNativeSprinting(object instance){
  if(sprintState==null||sprintProbeFailed)return false;
  try{return sprintState.Invoke(instance,null) is bool active && active;}catch(Exception e){sprintProbeFailed=true;log("QOL SPRINT STATE ERROR "+e.Message);return false;}
 }
 public static void MeasureBefore(object __instance,out Vector3 __state){__state=Vector3.zero;if(__instance is Component c) __state=c.transform.position;}
 public static void MeasureAfter(object __instance,Vector3 __state,MethodBase __originalMethod){if(!Active(3)||Time.realtimeSinceStartup<nextMeasure)return;if(__instance is Component c){var d=c.transform.position-__state;float planar=Mathf.Sqrt(d.x*d.x+d.z*d.z);if(planar>0){nextMeasure=Time.realtimeSinceStartup+1f;log("TRAP MOVEMENT OBSERVED "+__originalMethod.Name+" horizontalDelta="+planar+" dt="+Time.deltaTime);}}}

 static void Apply(int i,int duration,float now){
  if(Hooks[i]==0){log("TRAP UNSUPPORTED "+Names[i]);return;}
  if(i==0){if(now<dropReady||dropRemaining>0)return; if(picker==null){log("TRAP DROP ERROR No active picker captured");return;}dropRemaining=12;nextDrop=now;dropReady=now+2f;log("TRAP DROP BATCH scheduled (12 native attempts)");return;}
  Reported[i]=false;
  float remaining=Math.Max(0,Until[i]-now);
  Until[i]=now+(Math.Max(remaining,Math.Min(remaining+duration,5*duration)));
  log("TRAP START "+Names[i]+" remaining="+(Until[i]-now));
 }
 internal static string Tick(){
  float now=Time.realtimeSinceStartup;
  if(completed){if(dropRemaining>0||Until.Any(x=>x>0)||!Pending.IsEmpty||!DeathPending.IsEmpty)Reset();return "";}
  while(Pending.TryDequeue(out var p)) Apply(p.Item1,p.Item2,now);
  while(DeathPending.TryDequeue(out var d)){
   foreach(int i in new[]{0,2,3,5,6})Apply(i,d,now);
   log("DEATHLINK APPLIED duration="+d);
  }
  if(completed){Reset();return "";}
  if(dropRemaining>0 && now>=nextDrop){try{if(picker==null)throw new Exception("No picker");drop.Invoke(picker,null);dropRemaining--;nextDrop=now+0.12f;log("TRAP DROP ATTEMPT remaining="+dropRemaining);}catch(Exception e){dropRemaining=0;log("TRAP DROP ERROR "+e.Message);}}
  for(int i=0;i<8;i++)if(Until[i]>0&&Until[i]<=now){Until[i]=0;log("TRAP EFFECT EXPIRED "+Names[i]);}
  return string.Join(" | ",Enumerable.Range(0,8).Where(Active).Select(i=>Names[i]+" "+Math.Ceiling(Until[i]-now)+"s"));
 }
}
public class TrapView:MonoBehaviour {
 public TrapView(IntPtr ptr):base(ptr){} string text="";
 [DllImport("user32.dll")] static extern short GetAsyncKeyState(int key);
 [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
 [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr window,out uint process);
 [DllImport("kernel32.dll")] static extern uint GetCurrentProcessId();
 readonly bool[] keys=new bool[10]; bool expanded,ready,inputError,mouseError,previousDown,mouseReady,cursorSaved;
 CursorLockMode oldLock; bool oldVisible; Type mouseType;
 void Toggle(){expanded=!expanded;Traps.Trace("TRAP MENU expanded="+expanded);if(expanded){oldLock=Cursor.lockState;oldVisible=Cursor.visible;cursorSaved=true;Cursor.lockState=CursorLockMode.None;Cursor.visible=true;}else RestoreCursor();}
 void RestoreCursor(){if(cursorSaved){Cursor.lockState=oldLock;Cursor.visible=oldVisible;cursorSaved=false;}}
 public void OnDisable(){RestoreCursor();}
 public void Update(){try{if(Traps.DebugMenu){PollKeys();PollMouse();}text=Traps.Tick();}catch(Exception e){if(!inputError){inputError=true;Traps.Trace("TRAP UPDATE ERROR "+e);}}}
 void PollKeys(){try{GetWindowThreadProcessId(GetForegroundWindow(),out uint pid);if(pid!=GetCurrentProcessId()){ready=false;return;}bool ctrl=(GetAsyncKeyState(0x11)&0x8000)!=0;for(int i=0;i<10;i++){bool down=(GetAsyncKeyState(0x70+i)&0x8000)!=0;if(ready&&ctrl&&down&&!keys[i]){Traps.Trace("TRAP KEY CTRL+F"+(i+1));if(i==7)Traps.TestDeath();else if(i<8)Traps.Test(i);else if(i==8)Traps.Reset();else Toggle();}keys[i]=down;}if(!ready){ready=true;Traps.Trace("TRAP KEY INPUT READY");}}catch(Exception e){if(!inputError){inputError=true;Traps.Trace("TRAP KEY ERROR "+e);}}}
 void PollMouse(){try{if(mouseType==null)mouseType=Assembly.Load("Unity.InputSystem").GetType("UnityEngine.InputSystem.Mouse");var mouse=mouseType?.GetProperty("current",BindingFlags.Public|BindingFlags.Static)?.GetValue(null);if(mouse==null)return;var button=mouseType.GetProperty("leftButton")?.GetValue(mouse);var position=mouseType.GetProperty("position")?.GetValue(mouse);if(button==null||position==null)return;bool down=(bool)button.GetType().GetProperty("isPressed").GetValue(button);bool click=mouseReady&&down&&!previousDown;previousDown=down;if(!mouseReady){mouseReady=true;Traps.Trace("TRAP MOUSE INPUT READY");}if(!click)return;var point=(Vector2)position.GetType().GetMethod("ReadValue",Type.EmptyTypes).Invoke(position,null);point.y=Screen.height-point.y;float x=Math.Max(0,Screen.width-250);if(new Rect(x,75,240,28).Contains(point)){Toggle();return;}if(!expanded)return;for(int i=0;i<8;i++)if(Traps.Enabled(i)&&new Rect(x+5,130+i*28,230,26).Contains(point)){Traps.Trace("TRAP BUTTON CLICK "+Traps.Name(i));Traps.Test(i);return;}if(new Rect(x+5,360,230,28).Contains(point)){Traps.Trace("TRAP BUTTON CLICK Reset");Traps.Reset();}}catch(Exception e){if(!mouseError){mouseError=true;Traps.Trace("TRAP MOUSE ERROR "+e);}}}
 public void OnGUI(){if(text.Length>0)GUI.Box(new Rect(12,12,Math.Min(900,Screen.width-24),55),text);if(!Traps.DebugMenu)return;float x=Math.Max(0,Screen.width-250);GUI.Box(new Rect(x,75,240,28),"Ctrl+F10 / Trap test");if(!expanded)return;GUI.Box(new Rect(x,105,240,310),"Manual traps (20 seconds)");for(int i=0;i<8;i++)if(Traps.Enabled(i))GUI.Box(new Rect(x+5,130+i*28,230,26),"F"+(i+1)+" "+Traps.Name(i));GUI.Box(new Rect(x+5,326,230,26),"Ctrl+F8 DeathLink test");GUI.Box(new Rect(x+5,360,230,28),"Reset traps (Ctrl+F9)");}
}
