using System;
using System.IO;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Security.Cryptography;
internal static class MenuConnection {
 static CancellationTokenSource stop;
 static volatile string state="idle";
 internal static string State=>state;
 internal static volatile string Error="";
 internal static volatile string Identity=""; internal static string Mode=""; internal static bool Lock;
 internal static void Stop(){Identity="";stop?.Cancel();}
 internal static void Start(Uri uri,string slot,string password,int choice=0){
  Stop(); var owner=new CancellationTokenSource(); stop=owner; Error=""; state="connecting";
  var worker=new Worker(uri,slot,password,owner,choice);
  _=Task.Run(new Func<Task>(worker.Run));
 }
 sealed class Worker {
  readonly int choice; readonly Uri uri; readonly string slot,password; readonly CancellationTokenSource owner;
  internal Worker(Uri u,string s,string p,CancellationTokenSource o,int c){choice=c;uri=u;slot=s;password=p;owner=o;}
  internal Task Run(){return MenuConnection.Run(uri,slot,password,owner,choice);}
 }
 static async Task Run(Uri uri,string slot,string password,CancellationTokenSource owner,int choice){string identity=""; try {while(!owner.IsCancellationRequested){
   try {using var ws=new ClientWebSocket(); ws.Options.DangerousDeflateOptions=new WebSocketDeflateOptions { ClientContextTakeover=false, ServerContextTakeover=false }; ws.Options.KeepAliveInterval=TimeSpan.FromSeconds(20);
    using var timeout=CancellationTokenSource.CreateLinkedTokenSource(owner.Token); timeout.CancelAfter(TimeSpan.FromSeconds(15));
    await ws.ConnectAsync(uri,timeout.Token); string seed=""; bool connected=false;
    while(!owner.IsCancellationRequested){
     var token=connected?owner.Token:timeout.Token;
     using var stream=new MemoryStream(); var buf=new byte[8192]; WebSocketReceiveResult r;
     do {r=await ws.ReceiveAsync(new ArraySegment<byte>(buf),token); if(r.MessageType!=WebSocketMessageType.Text)throw new IOException("Server closed or invalid packet"); stream.Write(buf,0,r.Count); if(stream.Length>16777216)throw new IOException("Packet too large");}while(!r.EndOfMessage);
     using var doc=JsonDocument.Parse(stream.ToArray());
     foreach(var p in doc.RootElement.EnumerateArray()){
      string cmd=p.GetProperty("cmd").GetString();
      if(cmd=="RoomInfo"&&!connected){seed=p.GetProperty("seed_name").GetString(); var bytes=JsonSerializer.SerializeToUtf8Bytes(new[]{new {cmd="Connect",game="A Place for Every Potion",name=slot,password,uuid="APFEP-"+slot,version=new {major=0,minor=6,build=7,@class="Version"},items_handling=0,tags=new[]{"Tracker"},slot_data=true}}); await ws.SendAsync(new ArraySegment<byte>(bytes),WebSocketMessageType.Text,true,token);}
      else if(cmd=="ConnectionRefused")throw new IOException("Connection refused: "+p.GetProperty("errors"));
      else if(cmd=="Connected"){
       var sd=p.GetProperty("slot_data"); int protocol=sd.GetProperty("apfep_protocol").GetInt32(); if(protocol!=30 && protocol!=31)throw new IOException("Wrong APWorld protocol: "+protocol+" (expected 30 or 31)"); int l=sd.GetProperty("skill_purchase_lock").GetInt32(); string mode=sd.GetProperty("start_mode").GetString();
       if((l!=0&&l!=1)||string.IsNullOrEmpty(seed)||(mode!="new_game"&&mode!="new_game_plus"&&mode!="new_game_plus_fresh")||(mode=="new_game_plus"&&l!=0))throw new IOException("Invalid slot data");
       string raw=SessionIdentity.Create(uri,seed,p.GetProperty("team").GetInt32(),p.GetProperty("slot").GetInt32());
       string key=PortRecovery.Select(uri,slot,seed,p.GetProperty("team").GetInt32(),p.GetProperty("slot").GetInt32(),choice,p);
       if(identity!=""&&identity!=key)throw new IOException("Different seed or slot; disconnect and select again");
       if(owner.IsCancellationRequested)return; PortRecovery.Commit(uri,slot,raw,key); ColorUnlock.StoreStart(key,sd); BeakerUnlock.StoreStart(key,sd); identity=key; connected=true; if(!owner.IsCancellationRequested){Mode=mode;Lock=l==1;Identity=key;state="connected";NativeMenu.Log("MENU SESSION CONNECTED key="+key+" mode="+mode+" skill_lock="+l);}
      }
     }
    }
   }catch(PortRecovery.Rejected e){if(!owner.IsCancellationRequested){Identity="";Error=e.Message;NativeMenu.Log("PORT RECOVERY REJECTED "+e.Message);}break;}catch(Exception e){if(owner.IsCancellationRequested)break; Identity="";state="retrying"; NativeMenu.Log("MENU SESSION RETRY "+e.Message); await Task.Delay(5000,owner.Token);}
  }}catch(OperationCanceledException){}finally{if(ReferenceEquals(stop,owner))state="idle";NativeMenu.Log("MENU SESSION ENDED");}
 }
}
