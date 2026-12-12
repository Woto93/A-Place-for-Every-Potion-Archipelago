using System;
using System.Reflection;
using System.Collections.Generic;
using UnityEngine;
using HarmonyLib;

// Native batch adapter. No direct writes to inventory, slots or AP checks.
internal static class QoLShelve {
 static object pop;
 static float until;
 static Action<string> log = _=>{};
 static MethodInfo held, homes, shelve;
 static PropertyInfo count, item;
 static bool busy, desynced;
 static MethodInfo slotOf;
 static readonly Dictionary<int,(object bottle,float started)> pending=new();
 internal static bool Blocked=>desynced||pending.Count>0;
 internal static void Install(Harmony h, Action<string> writer) {
  log=writer;
  var a=Assembly.Load("CodeBase");
  var p=a.GetType("CodeBase.Components.Lab.LabPotionsPopulator",true);
  var f=a.GetType("CodeBase.Components.Hero.HeroPotionPicker",true);
  slotOf=AccessTools.Method(p,"TryGetSlotOf");
  if(slotOf==null||slotOf.GetParameters().Length!=2)throw new InvalidOperationException("QoL slot lookup unavailable");
  held=AccessTools.Method(p,"HeldPotions"); homes=AccessTools.Method(p,"CollectFreeHomes"); shelve=AccessTools.Method(f,"ShelveInto");
  if(held==null||homes==null||shelve==null||homes.GetParameters().Length!=2||shelve.GetParameters().Length!=4)throw new InvalidOperationException("QoL native signatures unavailable");
  var release=AccessTools.Method(f,"ReleaseFromCarry",new[]{shelve.GetParameters()[0].ParameterType,typeof(bool)});
  if(release!=null)h.Patch(release,prefix:new HarmonyMethod(typeof(QoLShelve).GetMethod(nameof(TraceRelease))));
  else log("QOL SHELVE RELEASE TRACE unavailable");
  log("QOL SHELVE SIGNATURE "+string.Join(",",Array.ConvertAll(shelve.GetParameters(),pinfo=>pinfo.Name)));
  var list=homes.GetParameters()[1].ParameterType;
  count=list.GetProperty("Count"); item=list.GetProperty("Item");
  if(count==null||item==null)throw new InvalidOperationException("QoL native list access unavailable");
  h.Patch(AccessTools.Method(p,"Report",new[]{typeof(int),typeof(int),typeof(int),typeof(int)}),postfix:new HarmonyMethod(typeof(QoLShelve).GetMethod(nameof(CaptureLab))));
  h.Patch(AccessTools.Method(p,"OnDestroy"),prefix:new HarmonyMethod(typeof(QoLShelve).GetMethod(nameof(ClearLab))));
 }
 public static void TraceRelease(object __0,bool __1){try{if(busy||pending.Count>0)log("QOL SHELVE NATIVE RELEASE uid="+Read(__0,"Uid")+" fromApron="+__1);}catch(Exception e){log("QOL SHELVE RELEASE TRACE ERROR "+e.GetBaseException().Message);}}
 public static void CaptureLab(object __instance){pop=__instance;log("QOL SHELVE LAB CAPTURED");}
 public static void ClearLab(){pop=null;until=0;desynced=false;pending.Clear();}
 static object Read(object o,string name)=>o?.GetType().GetProperty(name)?.GetValue(o);
 internal static float Remaining=>Math.Max(0,until-Time.realtimeSinceStartup);
 internal static void Audit(){
  if(pending.Count==0||Time.timeScale<=0)return;
  foreach(var uid in new List<int>(pending.Keys)){
   var entry=pending[uid];
   try{
    float age=Time.time-entry.started;
    if(age<0.5f)continue;
    var carry=QoLCollect.Read(QoLCollect.Read(entry.bottle,"CarryState"),"Value")?.ToString();
    if(carry=="FlyingToSlot"&&age<15f)continue;
    bool hand=QoLCollect.InventoryContains("HeldPotions",uid), apron=QoLCollect.InventoryContains("ApronPotions",uid);
    if((hand||apron||carry=="FlyingToSlot")&&age<15f)continue;
    log("QOL SHELVE AUDIT uid="+uid+" hand="+hand+" apron="+apron+" carry="+carry+" age="+age);
    pending.Remove(uid);
    if(hand||apron||carry=="FlyingToSlot"){desynced=true;log("QOL SHELVE INVENTORY DESYNC uid="+uid+" after transport");}
   }catch(Exception e){pending.Remove(uid);desynced=true;log("QOL SHELVE AUDIT ERROR "+e.GetBaseException().Message);}
  }
 }
 internal static int Activate(){
  if(desynced){log("QOL SHELVE BLOCKED until lab reload");return 0;}
  if(pending.Count>0){log("QOL SHELVE SKIP pending transport");return 0;}
  if(busy||ProgressiveQoL.ShelveLevel<2||Remaining>0||Traps.ShelveBlocked){log("QOL SHELVE SKIP busy/level/cooldown/trap");return 0;}
  object hero=null, picker=null;
  if(pop==null){log("QOL SHELVE SKIP lab missing");return 0;}
  int moved=0;busy=true;
  try{
   picker=QoLCollect.Picker;hero=QoLCollect.Hero;if(hero==null||picker==null){log("QOL SHELVE SKIP hero missing");return 0;}
   if(!(Read(pop,"IsPopulated") is bool ready&&ready)||!(Read(hero,"IsSetup") is bool setup&&setup)){log("QOL SHELVE SKIP populated="+Read(pop,"IsPopulated")+" setup="+Read(hero,"IsSetup"));return 0;}
   var snapshot=QoLCollect.HandSnapshot();
   snapshot.AddRange(QoLCollect.Snapshot(QoLCollect.LiveInventory("ApronPotions")));
   var seen=new HashSet<int>();
   log("QOL SHELVE CANDIDATES count="+snapshot.Count);
   foreach(var bottle in snapshot){
    if(Traps.ShelveBlocked)break;
    if(QoLCollect.FinishedColor(bottle)==null){log("QOL SHELVE SKIP bottle not eligible uid="+Read(bottle,"Uid"));continue;}
    if(!(Read(bottle,"Uid") is int uid)||!ColorUnlock.CompletionAllowed(uid)||!seen.Add(uid))continue;
    bool inHand=QoLCollect.InventoryContains("HeldPotions",uid), inApron=QoLCollect.InventoryContains("ApronPotions",uid);
    log("QOL SHELVE BEFORE uid="+uid+" hand="+inHand+" apron="+inApron+" carry="+QoLCollect.Read(QoLCollect.Read(bottle,"CarryState"),"Value"));
    var carry=QoLCollect.Read(QoLCollect.Read(bottle,"CarryState"),"Value")?.ToString();
    // R4: prefer exclusive inventory membership over the shared InHand state.
    if(inHand==inApron){log("QOL SHELVE SKIP ambiguous source uid="+uid);continue;}
    if(carry=="FlyingToSlot"||carry=="Settling"){log("QOL SHELVE SKIP transport uid="+uid);continue;}
    bool fromApron=inApron;
    log("QOL SHELVE SOURCE uid="+uid+" fromApron="+fromApron);
    var lookup=new object[]{bottle,null};
    if(!(slotOf.Invoke(pop,lookup) is bool alreadyShelved)||alreadyShelved||lookup[1]!=null){log("QOL SHELVE SKIP existing or unknown slot uid="+uid);continue;}
    var slots=Activator.CreateInstance(homes.GetParameters()[1].ParameterType);
    homes.Invoke(pop,new[]{bottle,slots});
    log("QOL SHELVE HOMES uid="+uid+" count="+count.GetValue(slots));
    for(int i=0;i<(int)count.GetValue(slots);i++){
     var slot=item.GetValue(slots,new object[]{i});
     if(!(slot is Component c)||c==null||!c.gameObject.activeInHierarchy||QoLCollect.Flag(slot,"IsOccupied",true))continue;
     
     // CollectFreeHomes supplies native matching free slots; ShelveInto performs native validation.
     bool ok=shelve.Invoke(picker,new object[]{bottle,slot,fromApron,false}) is bool success&&success;log("QOL SHELVE MOVE uid="+uid+" ok="+ok);if(ok){moved++;pending[uid]=(bottle,Time.time);log("QOL SHELVE PENDING uid="+uid);break;}
    }
   }
  }catch(Exception e){if(moved>0)desynced=true;log("QOL SHELVE ERROR "+e.GetBaseException().Message);}
  finally{if(moved>0)until=Time.realtimeSinceStartup+ProgressiveQoL.ShelveCooldown;busy=false;}
  return moved;
 }
}
