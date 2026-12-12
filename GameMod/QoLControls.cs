using System;
using System.Runtime.InteropServices;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;
using Il2CppInterop.Runtime.Injection;

internal static class QoLControls {
 internal static ConfigEntry<string> ShelveKey, CollectKey;
 internal static bool ShelveReady, CollectReady;
 internal static Action<string> Log = _=>{};
 internal static void Install(ConfigFile config, Action<string> log, Harmony harmony) {
  Log=log;
  ShelveKey=config.Bind("QoL.Keybinds","AutoShelve","F7","Windows key name (F1-F24, A-Z, 0-9, Mouse1-Mouse5) for global shelving");
  CollectKey=config.Bind("QoL.Keybinds","AutoCollect","F6","Windows key name (F1-F24, A-Z, 0-9, Mouse1-Mouse5) for global collection");
  var migrated=config.Bind("QoL.Keybinds","Phase7KeySwapApplied",false,"One-time migration of the old F6/F7 defaults");
  if(!migrated.Value){
   if(QoLKeys.Code(ShelveKey.Value)==0x75 && QoLKeys.Code(CollectKey.Value)==0x76){
    ShelveKey.Value="F7"; CollectKey.Value="F6";
    log("QOL KEY DEFAULTS MIGRATED F6=Collect F7=Shelve");
   }
   migrated.Value=true; config.Save();
  }
  // Native adapters remain opt-in until their runtime behavior is verified.
  if(config.Bind("Development","EnableExperimentalQoLAdapters",true).Value){
   try { QoLShelve.Install(harmony,log); ShelveReady=true; log("QOL SHELVE INSTALL OK"); } catch(Exception e){log("QOL SHELVE INSTALL ERROR "+e);}
   try { QoLCollect.Install(harmony,log); CollectReady=true; log("QOL COLLECT INSTALL OK"); } catch(Exception e){log("QOL COLLECT INSTALL ERROR "+e);}
  }
  log("QOL ADAPTER STATUS shelve="+ShelveReady+" collect="+CollectReady);
  ClassInjector.RegisterTypeInIl2Cpp<QoLView>();
  var go=new GameObject("APFEP QoL"); UnityEngine.Object.DontDestroyOnLoad(go); go.AddComponent<QoLView>();
 }
}
public class QoLView:MonoBehaviour {
 public QoLView(IntPtr ptr):base(ptr){}
 bool armed, reported, previousShelve, previousCollect;
 public void Update(){
  try {
   if(!QoLControls.ShelveReady&&!QoLControls.CollectReady)return;
   if(QoLControls.ShelveReady)QoLShelve.Audit();
   if(!QoLKeys.Focused()||Cursor.lockState!=CursorLockMode.Locked||Cursor.visible||Time.timeScale<=0){armed=false;return;}
   int s=QoLKeys.Code(QoLControls.ShelveKey.Value), c=QoLKeys.Code(QoLControls.CollectKey.Value);
   if(s==0||c==0||s==c){if(!reported){reported=true;QoLControls.Log("QOL INPUT INVALID OR DUPLICATE KEY");}return;}
   bool sd=QoLKeys.Down(s), cd=QoLKeys.Down(c);
   if(!armed){armed=true;previousShelve=sd;previousCollect=cd;QoLControls.Log("QOL INPUT READY");return;}
   bool sp=sd&&!previousShelve, cp=cd&&!previousCollect;
   previousShelve=sd;previousCollect=cd;
   if(QoLKeys.ModifierDown())return;
   if(sp){QoLControls.Log("QOL KEY SHELVE level="+ProgressiveQoL.ShelveLevel);if(QoLControls.ShelveReady)QoLControls.Log("QOL SHELVE RESULT moved="+QoLShelve.Activate());}
   if(cp){QoLControls.Log("QOL KEY COLLECT level="+ProgressiveQoL.CollectLevel);if(QoLControls.CollectReady)QoLControls.Log("QOL COLLECT RESULT moved="+QoLCollect.Activate());}
  }catch(Exception e){if(!reported){reported=true;QoLControls.Log("QOL INPUT ERROR "+e);}}
 }
 public void OnGUI(){
  if(Cursor.lockState!=CursorLockMode.Locked||Cursor.visible)return;
  string text="";bool de=NativeMenu.Language?.Value=="de";
  if(QoLControls.CollectReady&&ProgressiveQoL.CollectLevel>0)text="Auto Collect ["+QoLControls.CollectKey.Value+"]: "+Status(QoLCollect.Remaining,Traps.CollectBlocked,de);
  if(QoLControls.ShelveReady&&ProgressiveQoL.ShelveLevel>=2)text+=(text.Length>0?"\n":"")+"Auto Shelve ["+QoLControls.ShelveKey.Value+"]: "+Status(QoLShelve.Remaining,Traps.ShelveBlocked||QoLShelve.Blocked,de);
  if(text.Length>0)GUI.Box(new Rect(12,Math.Max(80,Screen.height-180),Math.Min(360,Screen.width-24),text.Contains("\n")?52:32),text);
 }
 static string Status(float remaining,bool blocked,bool de)=>blocked?(de?"Gesperrt":"Locked"):remaining>0?Math.Ceiling(remaining)+"s":de?"Bereit":"Ready";
}

// Managed-only keyboard helper; same foreground Win32 polling as TrapView.
internal static class QoLKeys {
 [DllImport("user32.dll")] static extern short GetAsyncKeyState(int key);
 [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
 [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr window,out uint process);
 [DllImport("kernel32.dll")] static extern uint GetCurrentProcessId();
 internal static bool Focused(){GetWindowThreadProcessId(GetForegroundWindow(),out uint pid);return pid==GetCurrentProcessId();}
 internal static bool Down(int key)=>(GetAsyncKeyState(key)&0x8000)!=0;
 internal static bool ModifierDown()=>Down(0x11)||Down(0x12)||Down(0x10);
 internal static int Code(string name){
  string k=(name??"").Trim().ToUpperInvariant();
  switch(k){case "MOUSE1":return 0x01;case "MOUSE2":return 0x02;case "MOUSE3":return 0x04;case "MOUSE4":return 0x05;case "MOUSE5":return 0x06;}
  if(k.Length==1&&((k[0]>='A'&&k[0]<='Z')||(k[0]>='0'&&k[0]<='9')))return k[0];
  if(k.StartsWith("F")&&int.TryParse(k.Substring(1),out int n)&&n>=1&&n<=24)return 0x6F+n;
  return 0;
 }
}
