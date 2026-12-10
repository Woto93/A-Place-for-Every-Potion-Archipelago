using System;
using System.IO;
using System.Threading;
using UnityEngine;
using BepInEx;

// Snapshot logs without touching originals. No Unity calls on the worker thread.
internal static class SessionLogs {
 static Timer timer;
 static int running;
 static string folder, unity, bepin, events;
 static Action<string> log;
 internal static void Start(string eventPath, Action<string> writer) {
  try {
   log=writer; events=eventPath; unity=Application.persistentDataPath;
   bepin=Paths.BepInExRootPath;
   folder=Path.Combine(bepin,"APFEP-session-logs",Path.GetFileNameWithoutExtension(eventPath));
   Directory.CreateDirectory(folder);
   timer=new Timer(new TimerCallback(OnTimer),null,TimeSpan.Zero,TimeSpan.FromSeconds(15));
   AppDomain.CurrentDomain.ProcessExit+=new EventHandler(OnExit);
   log("SESSION LOG ARCHIVE "+folder);
  } catch(Exception e){writer("SESSION LOG ARCHIVE ERROR "+e.Message);}
 }
 static void OnTimer(object state) { Snapshot(); }
 static void OnExit(object sender, EventArgs args) { Snapshot(); }
 static void Copy(string source,string name) {
  if(!File.Exists(source))return;
  string dest=Path.Combine(folder,name), tmp=dest+".tmp";
  using(var input=new FileStream(source,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete))
  using(var output=new FileStream(tmp,FileMode.Create,FileAccess.Write,FileShare.None)) {
   long remaining=input.Length; byte[] buffer=new byte[65536];
   while(remaining>0){int n=input.Read(buffer,0,(int)Math.Min(buffer.Length,remaining));if(n==0)break;output.Write(buffer,0,n);remaining-=n;}
  }
  File.Move(tmp,dest,true);
 }
 static void Snapshot() {
  if(Interlocked.Exchange(ref running,1)!=0)return;
  try {
   foreach(var entry in new[]{(Path.Combine(bepin,"LogOutput.log"),"LogOutput.log"),(Path.Combine(unity,"Player.log"),"Player.log"),(Path.Combine(unity,"Player-prev.log"),"Player-prev.log"),(events,"Events.txt")}) {
    try{Copy(entry.Item1,entry.Item2);}catch(Exception e){log("SESSION LOG COPY ERROR "+entry.Item2+" "+e.Message);}
   }
  } finally {Interlocked.Exchange(ref running,0);}
 }
}
