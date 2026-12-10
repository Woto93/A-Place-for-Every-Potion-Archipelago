using System;
using System.IO;
using System.Reflection;
using System.Collections.Generic;
using System.Text.Json;
using HarmonyLib;
using BepInEx;
using UnityEngine;
internal static class BeakerUnlock {
 static string PathFor(string key)=>Path.Combine(Paths.BepInExRootPath,"APFEP-beakers-"+key+".txt");
 static int[] map; static ApClient client; static Action<string> log; static bool ready; static float next;
 static long[] last; static readonly HashSet<int> owned=new();
 static readonly Dictionary<int,GameObject> objects=new();
 static readonly HashSet<int> hidden=new();
 static bool IsBeaker(int uid)=>uid>=14000001&&uid<=14000544;
 static int Uid(object o)=>(int)o.GetType().GetProperty("Uid").GetValue(o);
 internal static void StoreStart(string key,JsonElement sd){
  if(!sd.TryGetProperty("beaker_map",out var v))return;
  var ids=new List<int>();foreach(var e in v.EnumerateArray())ids.Add(e.GetInt32());
  if(ids.Count!=544||ids.Exists(x=>x< -1||x>=544))throw new IOException("Invalid beaker map");
  string path=PathFor(key),cfg=string.Join(",",ids);if(File.Exists(path)&&File.ReadAllText(path)!=cfg)throw new IOException("Beaker configuration changed");
  File.WriteAllText(path+".tmp",cfg);File.Move(path+".tmp",path,true);
 }
 public static void Install(Harmony h,ApClient c,Action<string> writer){client=c;log=writer;try{
  string path=PathFor(SaveModeTest.Key);if(!File.Exists(path))return;
  map=Array.ConvertAll(File.ReadAllText(path).Split(','),int.Parse);if(map.Length!=544||Array.Exists(map,x=>x< -1||x>=544))throw new IOException("Invalid beaker map");
  if(!Array.Exists(map,x=>x>=0)){log("BEAKER LOCK VANILLA");return;}
  var a=Assembly.Load("CodeBase");var pop=a.GetType("CodeBase.Components.Lab.LabPotionsPopulator",true);var slot=a.GetType("CodeBase.Components.Slots.SlotFacade",true);
  h.Patch(AccessTools.Method(pop,"Populate"),prefix:new HarmonyMethod(typeof(BeakerUnlock).GetMethod(nameof(Begin))));
  h.Patch(AccessTools.Method(pop,"Report",new[]{typeof(int),typeof(int),typeof(int),typeof(int)}),postfix:new HarmonyMethod(typeof(BeakerUnlock).GetMethod(nameof(Report))));
  h.Patch(AccessTools.Method(slot,"CanAccept"),prefix:new HarmonyMethod(typeof(BeakerUnlock).GetMethod(nameof(Accept))));
  h.Patch(AccessTools.Method(slot,"PublishStow"),postfix:new HarmonyMethod(typeof(BeakerUnlock).GetMethod(nameof(Stow))));
  h.Patch(AccessTools.Method(slot,"PlacePotion"),postfix:new HarmonyMethod(typeof(BeakerUnlock).GetMethod(nameof(Stow))));
  h.Patch(AccessTools.Method(a.GetType("CodeBase.Components.Hero.HeroAimSensor",true),"Update"),postfix:new HarmonyMethod(typeof(BeakerUnlock).GetMethod(nameof(Tick))));
  log("BEAKER LOCK INSTALLED");
 }catch(Exception e){log("BEAKER LOCK INSTALL ERROR "+e);}}
 public static void Begin(){ready=false;objects.Clear();hidden.Clear();owned.Clear();last=null;}
 static bool Allowed(int uid)=>IsBeaker(uid)&&(map[uid-14000001]<0||owned.Contains(map[uid-14000001]));
 static void Collect(object pop,MethodInfo method,int uid,Dictionary<int,GameObject> target){var args=new object[]{uid,null};if((bool)method.Invoke(pop,args)&&args[1] is Component c&&c!=null)target[uid]=c.gameObject;}
 public static void Report(object __instance){try{
  var method=AccessTools.Method(__instance.GetType(),"TryGetPotion");for(int i=14000001;i<=14000544;i++)Collect(__instance,method,i,objects);
  if(objects.Count!=544){log("BEAKER INDEX ERROR count="+objects.Count);return;}
  var pointers=new HashSet<IntPtr>();foreach(var go in objects.Values)if(!pointers.Add(go.Pointer)){log("BEAKER INDEX ERROR duplicate object");return;}
  ready=true;Refresh(true);
 }catch(Exception e){ready=false;log("BEAKER INDEX ERROR "+e);}}
 public static bool Accept(object __0,ref bool __result){if(!ready||__0==null)return true;int uid=Uid(__0);if(IsBeaker(uid)&&!Allowed(uid)){__result=false;return false;}return true;}
 public static void Stow(object __instance){if(!ready)return;try{
  if(!(bool)__instance.GetType().GetProperty("IsStowed").GetValue(__instance))return;
  var p=__instance.GetType().GetProperty("Potion").GetValue(__instance);if(p==null)return;int uid=Uid(p);if(IsBeaker(uid)&&Allowed(uid)){client.Observe(uid);log("BEAKER STOW uid="+uid);}
 }catch(Exception e){log("BEAKER STOW ERROR "+e.GetBaseException().Message);}}
 static void Refresh(bool force=false){last=client.ColorItems();bool changed=false;foreach(long id in last)if(id>=120050000&&id<120050544)changed|=owned.Add((int)(id-120050000));if(!force&&!changed)return;int visible=0,expected=0,mismatch=0;foreach(var p in objects){bool on=Allowed(p.Key);if(on)expected++;if(!on&&p.Value.activeSelf){p.Value.SetActive(false);hidden.Add(p.Key);}else if(on&&hidden.Remove(p.Key))p.Value.SetActive(true);if(p.Value.activeSelf)visible++;if(p.Value.activeSelf!=on)mismatch++;}log("BEAKER AUDIT total="+objects.Count+" owned="+expected+" visible="+visible+" mismatch="+mismatch+" bundles="+owned.Count);}
 public static void Tick(){if(!ready||Time.realtimeSinceStartup<next)return;next=Time.realtimeSinceStartup+0.5f;try{if(!ReferenceEquals(last,client.ColorItems()))Refresh();}catch(Exception e){log("BEAKER UPDATE ERROR "+e);ready=false;}}
}
