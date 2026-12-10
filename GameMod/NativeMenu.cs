using System.IO;
using System;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using HarmonyLib;
using BepInEx.Configuration;
using UnityEngine;
using Il2CppInterop.Runtime.Injection;

internal static class NativeMenu {
 internal static ConfigEntry<string> Language=null!;
 internal static Action<string> Log=_=>{};
 internal static GameObject Root;
 internal static ConfigEntry<string> Host,Port,Slot;
 internal static ConfigEntry<bool> Secure;
 internal static ConfigFile Config;
 public static void Install(Harmony h,ConfigFile config,Action<string> log) {
  Log=log; Config=config;
  Host=config.Bind("Menu","Host","localhost","Last server host"); Port=config.Bind("Menu","Port","38281","Last port"); Slot=config.Bind("Menu","Slot","PotionTest","Last slot"); Secure=config.Bind("Menu","Secure",false,"Use WSS"); Language=config.Bind("Menu","Language","en","en or de");
  ClassInjector.RegisterTypeInIl2Cpp<NativeMenuView>();
  var t=Assembly.Load("CodeBase").GetType("CodeBase.Components.UI.ContinueButtonVisibilityUpdater");
  var m=t?.GetMethod("OnEnable",BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic);
  if(m==null) throw new Exception("Main menu hook not found");
  h.Patch(m,postfix:new HarmonyMethod(typeof(NativeMenu).GetMethod(nameof(Attach))));
  log("NATIVE MENU HOOK OK");
 }
 public static void Attach(object __instance) {
  try {
   var go=__instance.GetType().GetProperty("gameObject")?.GetValue(__instance) as GameObject;
   if(go==null) {Log("NATIVE MENU ROOT MISSING");return;}
   if(Root!=null) UnityEngine.Object.Destroy(Root);
   Root=new GameObject("APFEP Menu Preview");
   Root.transform.SetParent(go.transform,false);
   Root.AddComponent<NativeMenuView>();
   Log("NATIVE MENU ATTACHED "+go.name);
  }catch(Exception e){Log("NATIVE MENU ERROR "+e);}
 }
}
public class NativeMenuView : MonoBehaviour {
 public NativeMenuView(IntPtr ptr):base(ptr){}
 bool portPrompt=false; int portChoice=0;
 bool open=false,hidden=false,secure=false;
 Type mouseType;
 bool inputReady=false, previousDown=false, inputError=false;

 public void Awake(){host=NativeMenu.Host.Value;port=NativeMenu.Port.Value;slot=NativeMenu.Slot.Value;secure=NativeMenu.Secure.Value;}
 public void Update(){
  status=SaveModeTest.Active?T("AP gameplay save","AP-Spielstand aktiv"):MenuConnection.State=="connected"?T("Connected","Verbunden"):MenuConnection.State=="retrying"?T("Reconnecting...","Verbindung wird wiederhergestellt..."):MenuConnection.State=="connecting"?T("Connecting...","Verbindungsaufbau..."):T("Disconnected","Getrennt");
  if(hidden)return;
  try {
   PollKeyboard();
   if(mouseType==null) mouseType=Assembly.Load("Unity.InputSystem").GetType("UnityEngine.InputSystem.Mouse");
   if(mouseType==null)return;
   var mouse=mouseType.GetProperty("current",BindingFlags.Public|BindingFlags.Static)?.GetValue(null);
   if(mouse==null)return;
   var button=mouseType.GetProperty("leftButton")?.GetValue(mouse);
   var position=mouseType.GetProperty("position")?.GetValue(mouse);
   if(button==null || position==null)return;
   bool down=(bool)button.GetType().GetProperty("isPressed").GetValue(button);
   if(!inputReady){inputReady=true;previousDown=down;NativeMenu.Log("NATIVE MENU INPUT READY");return;}
   bool click=down && !previousDown;previousDown=down;
   if(!click)return;
   var read=position.GetType().GetMethod("ReadValue",Type.EmptyTypes);
   if(read==null)return;
   var point=(Vector2)read.Invoke(position,null);
   point.y=Screen.height-point.y;
   point/=MenuScale;
   float w=Math.Min(420f,Screen.width/MenuScale-24f),x=Screen.width/MenuScale-w-12f;
   if(new Rect(x,12,w,open?398:112).Contains(point)) NativeMenu.Log("NATIVE MENU POINTER "+point.x+","+point.y);
   if(portPrompt){if(new Rect(x+12,180,w-24,28).Contains(point))ChoosePort(1);else if(new Rect(x+12,214,w-24,28).Contains(point))ChoosePort(2);else if(new Rect(x+12,248,w-24,28).Contains(point))ChoosePort(0);return;}
   if(new Rect(x+12,40,w/2-18,30).Contains(point)) Vanilla();
   else if(new Rect(x+w/2+6,40,w/2-18,30).Contains(point)) Archipelago();
   else if(new Rect(x+12,76,w-24,28).Contains(point)) SwitchLanguage();
   else if(open && new Rect(x+164,116,w-176,114).Contains(point)) { focus=Math.Min(3,(int)((point.y-116)/30)); ResetKeys(); }
   else if(open && new Rect(x+12,236,w-24,24).Contains(point)) secure=!secure;
   else if(open && new Rect(x+12,266,w-24,28).Contains(point)) Connect();
   else if(open && new Rect(x+12,300,w-24,28).Contains(point)) Offline();
  }catch(Exception e){if(!inputError){inputError=true;NativeMenu.Log("NATIVE MENU INPUT ERROR "+e); }inputReady=false;}
 }
 void Vanilla(){MenuConnection.Stop();if(SaveModeTest.Active){Application.Quit();return;}hidden=true;NativeMenu.Log("NATIVE MENU VANILLA PREVIEW");}
 void Archipelago(){open=!open;focus=-1;NativeMenu.Log("NATIVE MENU AP PREVIEW open="+open);}
 void SwitchLanguage(){NativeMenu.Language.Value=T("de","en");NativeMenu.Log("NATIVE MENU LANGUAGE "+NativeMenu.Language.Value);}
 void ChoosePort(int choice){portPrompt=false;portChoice=choice;if(choice!=0)Connect();}
 void Connect(){offlineError="";focus=-1;if(SaveModeTest.Active)return;if(MenuConnection.State!="idle"){MenuConnection.Stop();return;}
  try {int n;if(!int.TryParse(port,out n)||n<1||n>65535||string.IsNullOrWhiteSpace(slot)||Uri.CheckHostName(host)==UriHostNameType.Unknown)throw new ArgumentException("Invalid host, port or slot");
   var uri=new UriBuilder(secure?"wss":"ws",host,n).Uri;
   if(PortRecovery.Changed(uri)&&portChoice==0){portPrompt=true;return;}
   int choice=portChoice;portChoice=0;
   NativeMenu.Host.Value=host;NativeMenu.Port.Value=port;NativeMenu.Slot.Value=slot;NativeMenu.Secure.Value=secure;NativeMenu.Config.Save();
   status=T("Checking login...","Anmeldung wird geprüft...");MenuConnection.Start(uri,slot,password,choice);NativeMenu.Log("MENU LOGIN START");
  }catch(Exception){status=T("Invalid host, port or slot","Host, Port oder Slot ungültig");}
 }
 void Offline(){offlineError="";focus=-1;try{if(SaveModeTest.Active){
  var activeUri=new UriBuilder(NativeMenu.Secure.Value?"wss":"ws",NativeMenu.Host.Value,int.Parse(NativeMenu.Port.Value)).Uri;
  if(!ApClient.PrepareOffline(BepInEx.Paths.BepInExRootPath,activeUri,NativeMenu.Slot.Value,SaveModeTest.Key))throw new IOException("No matching active offline profile");
  NativeMenu.Log("OFFLINE RESTART REQUESTED active="+SaveModeTest.Key);Application.Quit();return;
 } if(MenuConnection.State!="connected"){int n;if(!int.TryParse(port,out n)||n<1||n>65535)throw new IOException("Invalid port");var uri=new UriBuilder(secure?"wss":"ws",host,n).Uri;if(PortRecovery.Changed(uri))throw new IOException("Connect online to confirm port change first");if(!ApClient.PrepareOffline(BepInEx.Paths.BepInExRootPath,uri,slot))throw new IOException("No matching offline profile");NativeMenu.Host.Value=host;NativeMenu.Port.Value=port;NativeMenu.Slot.Value=slot;NativeMenu.Secure.Value=secure;NativeMenu.Config.Bind("Archipelago","Password","").Value=password;NativeMenu.Config.Save();NativeMenu.Log("OFFLINE RESTART REQUESTED");Application.Quit();return;}NativeMenu.Config.Bind("Archipelago","Password","").Value=password;NativeMenu.Config.Save();SaveModeTest.Prepare(MenuConnection.Identity,MenuConnection.Mode,MenuConnection.Lock);NativeMenu.Log("SAVE TEST RESTART REQUESTED");Application.Quit();}catch(Exception e){offlineError=T("Offline profile unavailable; see log","Offline-Profil nicht verfügbar; siehe Log");NativeMenu.Log("SAVE TEST ERROR "+e.Message);}}

 string offlineError="";
 string host="localhost",port="38281",slot="",password="",status="";
 string T(string en,string de)=>NativeMenu.Language.Value=="de"?de:en;
 int focus=-1;
 readonly bool[] keys=new bool[256];
 bool keyboardError=false, renderError=false;
 [DllImport("user32.dll")] static extern short GetAsyncKeyState(int key);
 [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
 [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr window,out uint process);
 [DllImport("kernel32.dll")] static extern uint GetCurrentProcessId();
 [DllImport("user32.dll")] static extern IntPtr GetKeyboardLayout(uint thread);
 [DllImport("user32.dll")] static extern uint MapVirtualKeyExW(uint code,uint map,IntPtr layout);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int ToUnicodeEx(uint key,uint scan,byte[] state,StringBuilder buffer,int count,uint flags,IntPtr layout);
 string Value(int i)=>i==0?host:i==1?port:i==2?slot:password;
 void SetValue(int i,string value){if(i==0)host=value;else if(i==1)port=value;else if(i==2)slot=value;else password=value;}
 void ResetKeys(){for(int i=8;i<256;i++)keys[i]=(GetAsyncKeyState(i)&0x8000)!=0;}
 void PollKeyboard(){
  if(portPrompt || !open || focus<0 || keyboardError)return;
  try{
   uint pid;uint thread=GetWindowThreadProcessId(GetForegroundWindow(),out pid);
   if(pid!=GetCurrentProcessId()){ResetKeys();return;}
   var state=new byte[256];for(int i=8;i<256;i++)if((GetAsyncKeyState(i)&0x8000)!=0)state[i]=128;
   var layout=GetKeyboardLayout(thread);
   for(int i=8;i<256;i++){
    bool down=state[i]!=0,pressed=down&&!keys[i];keys[i]=down;if(!pressed)continue;
    if(i==9){focus=(focus+(state[16]!=0?3:1))%4;continue;}
    if(i==13 || i==27){focus=-1;return;}
    string value=Value(focus);
    if(i==8){if(value.Length>0)SetValue(focus,value.Substring(0,value.Length-1));continue;}
    if(i==46 || (i==65 && state[17]!=0 && state[18]==0)){SetValue(focus,"");continue;}
    if(i<32 || (state[17]!=0 && state[18]==0))continue;
    var buffer=new StringBuilder(16);int n=ToUnicodeEx((uint)i,MapVirtualKeyExW((uint)i,0,layout),state,buffer,16,4,layout);
    if(n<=0)continue;
    int limit=focus==0?255:focus==1?5:focus==2?128:256;
    foreach(char c in buffer.ToString()){if(value.Length>=limit)break;if(!char.IsControl(c)&&(focus!=1||(c>='0'&&c<='9')))value+=c;}
    SetValue(focus,value);
   }
  }catch(Exception e){keyboardError=true;NativeMenu.Log("NATIVE MENU KEYBOARD ERROR "+e.GetType().Name);}
 }
 void DrawField(Rect rect,int i){
  string value=Value(i);if(i==3)value=new string('*',value.Length);
  if(value.Length>26)value=value.Substring(value.Length-26);
  GUI.Box(rect,(focus==i?"> ":" ")+value+(focus==i?"|":""));
 }
 float MenuScale => Math.Max(0.65f,Math.Min(2.5f,Screen.height/1080f));
 public void OnGUI(){
  if(hidden || renderError)return;
  var oldMatrix=GUI.matrix; var oldColor=GUI.color;
  try {
  GUI.matrix=Matrix4x4.Scale(new Vector3(MenuScale,MenuScale,1f));
  float w=Math.Min(420f,Screen.width/MenuScale-24f), x=Screen.width/MenuScale-w-12f;
  if(portPrompt){GUI.Box(new Rect(x,12,w,300),T("Port changed","Portwechsel erkannt"));GUI.Label(new Rect(x+12,50,w-24,28),T("Old port: ","Alter Port: ")+new Uri(PortRecovery.Last().Endpoint).Port+" / "+T("New: ","Neu: ")+port);GUI.Label(new Rect(x+12,110,w-24,28),T("Start a new save?","Neuen Spielstand beginnen?"));if(GUI.Button(new Rect(x+12,180,w-24,28),T("Yes - new save","Ja - neuer Spielstand"))&&!inputReady)ChoosePort(1);if(GUI.Button(new Rect(x+12,214,w-24,28),T("No - resume last AP save","Nein - letzten AP-Spielstand laden"))&&!inputReady)ChoosePort(2);if(GUI.Button(new Rect(x+12,248,w-24,28),T("Cancel","Abbrechen"))&&!inputReady)ChoosePort(0);return;}
  GUI.Box(new Rect(x,12,w,open?398:112),SaveModeTest.Active?T("AP save - isolated","AP-Spielstand - getrennt"):"Archipelago");
  if(GUI.Button(new Rect(x+12,40,w/2-18,30),"Vanilla")){if(!inputReady)Vanilla();}
  if(GUI.Button(new Rect(x+w/2+6,40,w/2-18,30),"Archipelago")){if(!inputReady)Archipelago();}
  if(GUI.Button(new Rect(x+12,76,w-24,28),T("Deutsch","English"))){if(!inputReady)SwitchLanguage();}
  if(!open)return;
  GUI.Label(new Rect(x+12,116,150,24),T("Server / hostname","Server / Hostname"));DrawField(new Rect(x+164,116,w-176,24),0);
  GUI.Label(new Rect(x+12,146,150,24),"Port");DrawField(new Rect(x+164,146,w-176,24),1);
  GUI.Label(new Rect(x+12,176,150,24),T("Slot name","Slot-Name"));DrawField(new Rect(x+164,176,w-176,24),2);
  GUI.Label(new Rect(x+12,206,150,24),T("Password (optional)","Passwort (optional)"));DrawField(new Rect(x+164,206,w-176,24),3);
  if(GUI.Button(new Rect(x+12,236,w-24,24),(secure?"[x] ":"[ ] ")+"WSS")){if(!inputReady)secure=!secure;}
  if(GUI.Button(new Rect(x+12,266,w-24,28),(MenuConnection.State=="idle"?T("Connect","Verbinden"):T("Disconnect","Trennen")))){if(!inputReady)Connect();}
  if(GUI.Button(new Rect(x+12,300,w-24,28),(MenuConnection.State=="connected"?T("Start AP save (restart required)","AP-Spielstand starten (Neustart)"):T("Resume offline (restart)","Offline fortsetzen (Neustart)")))){if(!inputReady)Offline();}
  GUI.color=MenuConnection.State=="connected"?new Color(0.65f,1f,0.65f):new Color(1f,0.85f,0.55f);
  GUI.Label(new Rect(x+12,332,w-24,24),status);
  GUI.color=oldColor;
  GUI.Label(new Rect(x+12,356,w-24,36),offlineError.Length>0?offlineError:MenuConnection.Error??"");
   }catch(Exception e){renderError=true;NativeMenu.Log("NATIVE MENU RENDER ERROR "+e);}
   finally {GUI.matrix=oldMatrix;GUI.color=oldColor;}
 }
}
