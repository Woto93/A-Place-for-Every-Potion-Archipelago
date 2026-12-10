using System;
using System.IO;
using System.Text;
using System.Runtime.InteropServices;
using BepInEx.Configuration;
internal static class StartupMenu {
 delegate IntPtr Proc(IntPtr h,uint msg,IntPtr w,IntPtr l);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern IntPtr DialogBoxIndirectParamW(IntPtr instance,IntPtr template,IntPtr parent,Proc proc,IntPtr param);
 [DllImport("user32.dll")] static extern bool EndDialog(IntPtr h,IntPtr result);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern bool SetDlgItemTextW(IntPtr h,int id,string text);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern uint GetDlgItemTextW(IntPtr h,int id,StringBuilder text,int max);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern bool SetWindowTextW(IntPtr h,string text);
 static string Read(IntPtr h,int id) { var b=new StringBuilder(1024); GetDlgItemTextW(h,id,b,b.Capacity); return b.ToString(); }
 public static string Choose(ConfigFile config,Action<string> log) {
  var language=config.Bind("Menu","Language","en","en or de");
  var server=config.Bind("Archipelago","Server","ws://localhost:38281","WebSocket URL");
  var slot=config.Bind("Archipelago","Slot","PotionTest","Slot name");
  var password=config.Bind("Archipelago","Password","","Room password (stored locally in plaintext)");
  var enabled=config.Bind("Archipelago","Enabled",false,"Enable experimental connection");
  var grant=config.Bind("Archipelago","ExperimentalSkillGrant",false,"Only for a disposable test save; grants received skills");
  string result="vanilla"; bool de=language.Value=="de";
  string T(string en,string german)=>de?german:en;
  void Labels(IntPtr h) { SetWindowTextW(h,T("A Place for Every Potion - Game mode","A Place for Every Potion - Spielmodus"));
   foreach(var p in new[]{(10,T("Server IP / hostname","Server-IP / Hostname")),(11,"Port"),(12,T("Slot name","Slot-Name")),(13,T("Password (optional)","Passwort (optional)")),(14,T("Secure WebSocket (wss)","Sicherer WebSocket (wss)")),(1,"Vanilla"),(2,T("Archipelago - Connect","Archipelago - Verbinden")),(3,T("Continue offline","Offline weiterspielen")),(4,T("Deutsch","English")),(15,T("Select a mode before loading a save.","Spielmodus vor dem Laden auswaehlen."))}) SetDlgItemTextW(h,p.Item1,p.Item2);
  }
  // Standard Win32 dialog template, supported by Wine; no Unity objects are touched before save selection.
  using var ms=new MemoryStream(); using var b=new BinaryWriter(ms,Encoding.Unicode,true);
  void S(string s){foreach(char c in s)b.Write((ushort)c);b.Write((ushort)0);}
  void W(int n)=>b.Write((ushort)n); void D(uint n)=>b.Write(n);
  D(0x80C800C0);D(0);W(14);W(0);W(0);W(290);W(185);W(0);W(0);S("Archipelago");W(9);S("Segoe UI");
  void Item(int id,int x,int y,int width,int height,int cls,uint style,string label="") {while(ms.Position%4!=0)b.Write((byte)0);D(style|0x50000000);D(0);W(x);W(y);W(width);W(height);W(id);W(0xffff);W(cls);S(label);W(0);}
  Item(15,10,10,270,12,0x82,0);Item(10,10,32,100,12,0x82,0);Item(20,115,30,165,14,0x81,0x00810080);Item(11,10,50,100,12,0x82,0);Item(21,115,48,165,14,0x81,0x00812080);Item(12,10,68,100,12,0x82,0);Item(22,115,66,165,14,0x81,0x00810080);Item(13,10,86,100,12,0x82,0);Item(23,115,84,165,14,0x81,0x008100A0);Item(14,115,102,165,12,0x80,0x00010003);Item(1,10,122,75,20,0x80,0x10000);Item(2,90,122,190,20,0x80,0x10000);Item(3,10,148,175,20,0x80,0x10000);Item(4,190,148,90,20,0x80,0x10000);
  Proc proc=(h,msg,w,l)=>{try {if(msg==0x110){Labels(h); if(Uri.TryCreate(server.Value,UriKind.Absolute,out var u)){SetDlgItemTextW(h,20,u.Host);SetDlgItemTextW(h,21,u.Port.ToString());CheckDlgButton(h,14,u.Scheme=="wss"?1u:0u);}SetDlgItemTextW(h,22,slot.Value);SetDlgItemTextW(h,23,password.Value);return (IntPtr)1;}
   if(msg==0x10){EndDialog(h,(IntPtr)0);return (IntPtr)1;} if(msg!=0x111)return IntPtr.Zero; int id=(int)(w.ToInt64()&65535);if(id==4){de=!de;language.Value=de?"de":"en";config.Save();Labels(h);return (IntPtr)1;}if(id==1){EndDialog(h,(IntPtr)1);return (IntPtr)1;}if(id==2||id==3){var host=Read(h,20).Trim();var name=Read(h,22).Trim();if(!int.TryParse(Read(h,21),out int port)||port<1||port>65535||host.Length==0||name.Length==0){SetDlgItemTextW(h,15,T("Invalid host, port or slot.","Host, Port oder Slot ungueltig."));return (IntPtr)1;}var uri=new UriBuilder(IsDlgButtonChecked(h,14)==1?"wss":"ws",host,port).Uri;if(uri.UserInfo.Length!=0||uri.AbsolutePath!="/")throw new FormatException();server.Value=uri.AbsoluteUri;slot.Value=name;password.Value=Read(h,23);result=id==2?"online":"offline";EndDialog(h,(IntPtr)1);return (IntPtr)1;}}catch(Exception e){log("MENU ERROR "+e.GetType().Name);SetDlgItemTextW(h,15,T("Invalid connection details.","Ungueltige Verbindungsdaten."));}return IntPtr.Zero;};
  var bytes=ms.ToArray();var ptr=Marshal.AllocHGlobal(bytes.Length);try{Marshal.Copy(bytes,0,ptr,bytes.Length);var rc=DialogBoxIndirectParamW(IntPtr.Zero,ptr,IntPtr.Zero,proc,IntPtr.Zero);if(rc.ToInt64()==-1)log("MENU FAILED; vanilla selected");}finally{Marshal.FreeHGlobal(ptr);GC.KeepAlive(proc);}enabled.Value=result!="vanilla";grant.Value=enabled.Value;config.Save();log("MENU MODE "+result);return result;
 }
 [DllImport("user32.dll")] static extern bool CheckDlgButton(IntPtr h,int id,uint check);
 [DllImport("user32.dll")] static extern uint IsDlgButtonChecked(IntPtr h,int id);
}
