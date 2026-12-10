using System;
using System.Linq;
using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;
using Il2CppInterop.Runtime.Injection;
internal static class HotAir {
 internal const long Id=120099999;
 internal static readonly ConcurrentQueue<string> Queue=new();
 internal static void Install(){ClassInjector.RegisterTypeInIl2Cpp<HotAirView>();var go=new GameObject("APFEP Hot Air");UnityEngine.Object.DontDestroyOnLoad(go);go.AddComponent<HotAirView>();}
 internal static void Accept(string key,int previous,long[] ordered,bool enabled,Action<string> log){
  if(!enabled)return;
  int ordinal=ordered.Take(previous).Count(x=>x==Id);
  bool de=NativeMenu.Language.Value=="de";
  for(int i=previous;i<ordered.Length;i++)if(ordered[i]==Id){
   int cycle=ordinal/500, offset=ordinal%500;
   var seed=SHA256.HashData(Encoding.UTF8.GetBytes(key+"|hotair|"+cycle));
   var rng=new System.Random(BitConverter.ToInt32(seed,0));var bag=Enumerable.Range(0,500).ToArray();
   for(int j=499;j>0;j--){int k=rng.Next(j+1);(bag[j],bag[k])=(bag[k],bag[j]);}
   string msg=HotAirText.Get(bag[offset],de);Queue.Enqueue(msg);log("HOT AIR index="+i+" ordinal="+ordinal+" text="+msg);ordinal++;
  }
 }
}
public class HotAirView:MonoBehaviour {
 public HotAirView(IntPtr ptr):base(ptr){}
 public static Func<string> LicenseStatus;
 string current="";float until;
 public void Update(){if(Time.realtimeSinceStartup>=until){current="";if(HotAir.Queue.TryDequeue(out var msg)){current=msg;until=Time.realtimeSinceStartup+(msg.StartsWith("Notizzettel:")||msg.StartsWith("Mysterious Note:")?10f:4f);}}}
 public void OnGUI(){var status=LicenseStatus?.Invoke();if(!string.IsNullOrEmpty(status))GUI.Box(new Rect(12,12,Math.Min(620f,Screen.width-24f),status.Contains("\n")?52:32),status);if(current.Length==0)return;float w=Math.Min(850f,Screen.width-24f);GUI.Box(new Rect((Screen.width-w)/2,Screen.height-100,w,65),(current.StartsWith("Notizzettel:")||current.StartsWith("Mysterious Note:")?current:"Hot Air\n"+current));}
}
