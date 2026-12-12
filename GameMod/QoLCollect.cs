using System;
using System.Reflection;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

internal static class QoLCollect {
 static object lab, picker;
 static MethodInfo held, apron, collect, grab, target, slotOf;
 static Action<string> log=_=>{};
 static float until;
 static bool busy;
 internal static object Read(object o,string name)=>o?.GetType().GetProperty(name,BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic)?.GetValue(o);
 internal static bool Flag(object o,string name,bool expected)=>Read(o,name) is bool b&&b==expected;
 internal static object Picker=>picker;
 // Read the live player inventory, not the populator's restoration list.
 internal static object LiveInventory(string name){
  var service=Read(picker,"_runtimeDataService");
  if(service==null)throw new InvalidOperationException("player runtime service missing");
  var type=Assembly.Load("CodeBase").GetType("CodeBase.Services.RuntimeDataService.PlayerRuntimeData",true);
  foreach(var m in service.GetType().GetMethods())if(m.Name=="Get"&&m.IsGenericMethodDefinition&&m.GetGenericArguments().Length==1&&m.GetParameters().Length==0){
   var data=m.MakeGenericMethod(type).Invoke(service,null);
   return Read(data,name)??throw new InvalidOperationException("live inventory missing: "+name);
  }
  throw new InvalidOperationException("player runtime Get<T> missing");
 }
 // Keep successful native carry events as candidates, never as proof of ownership.
 static readonly List<object> observed=new();
 static bool IsHand(object bottle){
  if(!(bottle is Component c)||c==null||!c.gameObject.activeInHierarchy)return false;
  var state=Read(Read(bottle,"CarryState"),"Value");
  return state!=null && (string.Equals(state.ToString(),"Hand",StringComparison.OrdinalIgnoreCase)||string.Equals(state.ToString(),"InHand",StringComparison.OrdinalIgnoreCase)||string.Equals(state.ToString(),"Held",StringComparison.OrdinalIgnoreCase));
 }
 internal static List<object> HandSnapshot(){
  var inventory=LiveInventory("HeldPotions");
  var result=Snapshot(inventory);
  log("QOL HAND LIVE type="+inventory.GetType().FullName+" count="+result.Count);
  var seen=new HashSet<int>();foreach(var b in result)if(Read(b,"Uid") is int id)seen.Add(id);
  foreach(var b in observed){
   if(!(b is Component c)||c==null)continue;
   var state=Read(Read(b,"CarryState"),"Value");
   log("QOL HAND CANDIDATE uid="+Read(b,"Uid")+" carry="+state);
   if(IsHand(b)&&Read(b,"Uid") is int id&&seen.Add(id))result.Add(b);
  }
  return result;
 }
 public static void CarryChanged(object __instance,object __0,bool __result){
  if(!__result||!(Read(__0,"Uid") is int id))return;
  observed.RemoveAll(b=>Read(b,"Uid") is int old&&old==id);observed.Add(__0);
  log("QOL CARRY EVENT uid="+id+" state="+Read(Read(__0,"CarryState"),"Value"));
 }
 public static void CarryShelved(object __0,bool __result){if(__result)CarryReleased(__0);}
 internal static bool InventoryContains(string name,int uid){foreach(var b in Snapshot(LiveInventory(name)))if(Read(b,"Uid") is int id&&id==uid)return true;return false;}
 public static void CarryReleased(object __0){if(Read(__0,"Uid") is int id)observed.RemoveAll(b=>Read(b,"Uid") is int old&&old==id);}
 internal static object Hero=>Read(picker,"_facade");
 static MethodInfo Require(Type t,string name,int n){var m=AccessTools.Method(t,name);if(m==null||m.GetParameters().Length!=n)throw new InvalidOperationException(t.Name+"."+name);return m;}
 internal static List<object> Snapshot(object list){
  if(list==null)throw new InvalidOperationException("native list null");
  var t=list.GetType();var count=t.GetProperty("Count");var item=t.GetProperty("Item");
  if(count!=null&&item!=null){var result=new List<object>();for(int i=0;i<(int)count.GetValue(list);i++)result.Add(item.GetValue(list,new object[]{i}));if(result.Count>0||!t.Name.StartsWith("ReactiveList"))return result;}
  if(t.Name.StartsWith("ReactiveList")){
   foreach(var prop in t.GetProperties(BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic)){
    if(prop.GetIndexParameters().Length!=0||!prop.PropertyType.Name.StartsWith("List`"))continue;
    try{var innerList=prop.GetValue(list);if(innerList!=null){var items=Snapshot(innerList);log("QOL REACTIVE BACKING "+prop.Name+" count="+items.Count);if(items.Count>0)return items;}}catch(Exception e){log("QOL REACTIVE BACKING ERROR "+e.GetBaseException().Message);}
   }
  }
  var get=AccessTools.Method(t,"GetEnumerator",Type.EmptyTypes);
  if(get!=null){var en=get.Invoke(list,null);if(en!=null){var move=AccessTools.Method(en.GetType(),"MoveNext",Type.EmptyTypes);var current=en.GetType().GetProperty("Current");if(move!=null&&current!=null){var result=new List<object>();while(move.Invoke(en,null) is bool more&&more){if(result.Count>=4160)throw new InvalidOperationException("inventory enumeration overflow");result.Add(current.GetValue(en));}return result;}}}
  var inner=Read(list,"Value")??Read(list,"Items");if(inner!=null&&inner.GetType()!=t)return Snapshot(inner);
  if(count!=null&&item!=null)return new List<object>();
  throw new InvalidOperationException("list access unavailable: "+t.FullName+" members="+string.Join(",",Array.ConvertAll(t.GetProperties(),x=>x.Name)));

 }
 internal static void Install(Harmony h,Action<string> writer){
  log=writer;var a=Assembly.Load("CodeBase");
  var l=a.GetType("CodeBase.Components.Lab.LabPotionsPopulator",true);
  var p=a.GetType("CodeBase.Components.Hero.HeroPotionPicker",true);
  var s=a.GetType("CodeBase.Components.Hero.HeroAimSensor",true);
  held=Require(l,"HeldPotions",0);apron=Require(l,"ApronPotions",0);collect=Require(l,"CollectFinishedLoose",3);slotOf=Require(l,"TryGetSlotOf",2);
  grab=Require(p,"Grab",2);target=Require(s,"TryResolveGrabTarget",3);
  void Patch(MethodInfo m,string hook,bool prefix=false){var hm=new HarmonyMethod(typeof(QoLCollect).GetMethod(hook));if(prefix)h.Patch(m,prefix:hm);else h.Patch(m,postfix:hm);}
  Patch(Require(l,"Report",4),nameof(CaptureLab));Patch(Require(p,"Update",0),nameof(CapturePicker));
  foreach(var name in new[]{"Grab","GrabIntoApron","StowInApron","TryReturnToHand"}){
   try{var method=AccessTools.Method(p,name);if(method!=null&&method.ReturnType==typeof(bool)&&method.GetParameters().Length>0)Patch(method,nameof(CarryChanged));}catch(Exception e){log("QOL CARRY HOOK ERROR "+name+" "+e.GetBaseException().Message);}
  }
  var shelve=Require(p,"ShelveInto",4);
  if(shelve.ReturnType!=typeof(bool))throw new InvalidOperationException("ShelveInto return type");
  Patch(shelve,nameof(CarryShelved));
  Patch(Require(p,"ReleaseFromCarry",2),nameof(CarryReleased));
  Patch(Require(l,"OnDestroy",0),nameof(Clear),true);Patch(Require(p,"OnDisable",0),nameof(ClearPicker),true);
 }
 public static void CaptureLab(object __instance){lab=__instance;log("QOL COLLECT LAB CAPTURED");}
 public static void CapturePicker(object __instance){picker=__instance;}
 public static void Clear(){lab=null;until=0;observed.Clear();}
 public static void ClearPicker(){picker=null;observed.Clear();}
 internal static float Remaining=>Math.Max(0,until-Time.realtimeSinceStartup);
 internal static object FinishedColor(object bottle){
  if(!(bottle is Component c)||c==null||!c.gameObject.activeInHierarchy)return null;
  if(!Flag(Read(bottle,"IsFinished"),"Value",true)||!(Read(bottle,"Uid") is int uid)||!ColorUnlock.CompletionAllowed(uid))return null;
  var contents=Read(bottle,"Contents");if(!(Read(contents,"Count") is int n)||n!=4||!Flag(contents,"IsUniform",true))return null;
  return Read(contents,"TopFamily");
 }
 static object LooseColor(object bottle){
  var color=FinishedColor(bottle);if(color==null||!Flag(bottle,"IsLooseAtRest",true))return null;
  foreach(var name in new[]{"IsHanging","IsSocketed","IsDraining","IsPouringOut","IsReceiving","IsViewModel","IsAwayOnErrand","IsFixture"})if(!Flag(bottle,name,false))return null;
  var c=(Component)bottle;bool visible=false;foreach(var r in c.gameObject.GetComponentsInChildren<Renderer>(true))if(r!=null&&r.enabled&&r.gameObject.activeInHierarchy){visible=true;break;}if(!visible)return null;
  var args=new object[]{bottle,null};if(!(slotOf.Invoke(lab,args) is bool inSlot)||inSlot||args[1]!=null)return null;
  return color;
 }
 static int Skip(string reason){log("QOL COLLECT SKIP "+reason);return 0;}
 internal static int Activate(){
  if(busy||ProgressiveQoL.CollectLevel==0||Remaining>0||Traps.CollectBlocked)return Skip("busy/level/cooldown/trap");
  if(lab==null||picker==null)return Skip("lab="+(lab!=null)+" picker="+(picker!=null));
  int moved=0;busy=true;
  try{
   if(!Flag(lab,"IsPopulated",true)||!Flag(picker,"HasHandRoom",true))return Skip("populated="+Read(lab,"IsPopulated")+" handRoom="+Read(picker,"HasHandRoom"));
   var hand=LiveInventory("HeldPotions");var belt=LiveInventory("ApronPotions");
   var handSnapshot=new List<object>();try{handSnapshot=HandSnapshot();}catch(Exception e){log("QOL HAND ERROR "+e.GetBaseException().Message);}log("QOL COLLECT HAND count="+handSnapshot.Count);
   var list=Activator.CreateInstance(collect.GetParameters()[2].ParameterType);
   collect.Invoke(lab,new[]{hand,belt,list});
   var snapshot=Snapshot(list);var candidates=new List<(object bottle,object color,int uid)>();var seen=new HashSet<int>();
   object selected=null;string source="automatic";object aimed=null;
   var aim=Read(picker,"_sensor");if(aim!=null){try{var args=new object[]{null,null,0f};if(target.Invoke(aim,args) is bool hit&&hit&&args[1]==null){selected=LooseColor(args[0]);if(selected!=null){aimed=args[0];source="aim";snapshot.Insert(0,aimed);}}}catch(Exception e){log("QOL COLLECT AIM ERROR "+e.GetBaseException().Message);}}
   if(selected==null){foreach(var b in handSnapshot){selected=FinishedColor(b);if(selected!=null){source="hand";break;}}}
   var counts=new Dictionary<object,int>();foreach(var b in snapshot){var color=LooseColor(b);if(color==null||!(Read(b,"Uid") is int uid)||!seen.Add(uid))continue;candidates.Add((b,color,uid));counts[color]=counts.TryGetValue(color,out int n)?n+1:1;}
   if(selected==null){int best=0;foreach(var kv in counts){if(kv.Value>best||(kv.Value==best&&string.CompareOrdinal(kv.Key.ToString(),selected?.ToString())<0)){selected=kv.Key;best=kv.Value;}}}
   log("QOL COLLECT SELECT source="+source+" color="+selected+" native="+snapshot.Count+" eligible="+candidates.Count);
   if(selected==null)return Skip("no eligible color");
   var ordered=new List<(object bottle,object color,int uid)>();
   foreach(var entry in candidates)if(Equals(selected,entry.color))ordered.Add(entry);
   foreach(var entry in candidates)if(!Equals(selected,entry.color))ordered.Add(entry);
   foreach(var entry in ordered){
    if(Traps.CollectBlocked||!Flag(picker,"HasHandRoom",true))break;
    if(!Equals(entry.color,LooseColor(entry.bottle)))continue;
    bool ok=grab.Invoke(picker,new object[]{entry.bottle,null}) is bool success&&success;
    log("QOL COLLECT GRAB uid="+entry.uid+" ok="+ok);if(ok)moved++;
   }
  }catch(Exception e){log("QOL COLLECT ERROR "+e.GetBaseException().Message);}
  finally{if(moved>0)until=Time.realtimeSinceStartup+ProgressiveQoL.CollectCooldown;busy=false;}
  return moved;
 }
}
