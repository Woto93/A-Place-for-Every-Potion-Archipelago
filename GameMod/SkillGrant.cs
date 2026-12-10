using System;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
using HarmonyLib;
public static class SkillGrant {
 static Func<long[]> items=()=>Array.Empty<long>();
 static Action<string> log=_=>{};
 static object mediator;
 static DateTime next;
 static int handExtra, vatExtra, handTarget=7, vatTarget=28, generation=1;
 static bool dirty=true;
 static int apronExtra, loopExtra, apronTarget, loopTarget;
 static int separatorGeneration=1;
 static int confirmedLoopCapacity;
 static volatile int configuredLoopCapacity=100;
 static int appliedLoopCapacity=100;
 public static void ConfigureLoopCapacity(int capacity) {
  if(capacity<100 || capacity>500) throw new ArgumentOutOfRangeException(nameof(capacity),capacity,"APFEP R4: expected separator capacity 100..500");
  configuredLoopCapacity=capacity;
  log("APFEP R4 LOOP CAPACITY ACCEPTED "+capacity);
 }
 static int ExtendedLoopTarget(int extra) => extra<=0?0:48+((appliedLoopCapacity-48)*Math.Min(extra,6)+5)/6;

 static volatile bool loopUnlocked;
 // AP entitlement is independent of native owned skills and capacity.
 static bool loopUnlockReported;
 public static void UnlockRequirement(ref int __result) {
  if(!SaveModeTest.Active) return;
  __result=loopUnlocked ? 0 : int.MaxValue;
 }
 static void RefreshUnlock(long[] received) {
  if(loopUnlocked) return;
  if((SaveModeTest.Mode=="new_game_plus" || SaveModeTest.Mode=="new_game_plus_fresh") || Array.IndexOf(received,120000206L)>=0 || Array.IndexOf(received,120000024L)>=0 || Array.IndexOf(received,120000205L)>=0 || Array.IndexOf(received,120000022L)>=0) {
   loopUnlocked=true;
   loopUnlockReported=false;
   log("SEPARATOR REQUIREMENT 0 (AP entitlement or all-skills mode)");
  }
 }
 public static void InstallUnlock(Harmony h,Func<long[]> source,Action<string> writer) {
  items=source; log=writer;
  RefreshUnlock(items());
  log("SEPARATOR GATE mode="+SaveModeTest.Mode+" unlocked="+loopUnlocked);
  var a=Assembly.Load("CodeBase");
  Patch(h,a,"CodeBase.Services.ConfigsService.EssenceSeparatorConfig","get_UnlockPotions",nameof(UnlockRequirement));
  Patch(h,a,"CodeBase.Services.DataMediatorService.EssenceSeparatorDataMediator","get_UnlockPotions",nameof(UnlockRequirement));
  PatchGate(h,a,"CodeBase.Services.DataMediatorService.EssenceSeparatorDataMediator");
  PatchGate(h,a,"CodeBase.Components.EssenceSeparator.EssenceSeparatorFacade");
 }
 static void PatchGate(Harmony h,Assembly a,string type){
  try {var m=AccessTools.Method(a.GetType(type,true),"get_IsUnlocked")??throw new MissingMethodException(type,"get_IsUnlocked");
   h.Patch(m,prefix:new HarmonyMethod(typeof(SkillGrant).GetMethod(nameof(SeparatorGatePrefix))){priority=Priority.First},postfix:new HarmonyMethod(typeof(SkillGrant).GetMethod(nameof(SeparatorUnlocked))){priority=Priority.Last});log("SEPARATOR STRICT PATCH OK "+type);
  }catch(Exception e){log("SEPARATOR STRICT PATCH ERROR "+type+" "+e);}
 }
 public static bool SeparatorGatePrefix(ref bool __result){if(!SaveModeTest.Active)return true;__result=loopUnlocked;return false;}
 public static void CaptureSkills(object __result) { if(__result!=null) Capture(__result); }
 public static void SeparatorUnlocked(ref bool __result) { if(!SaveModeTest.Active) return; if(!loopUnlockReported) { loopUnlockReported=true; log("SEPARATOR DIRECT GATE native="+__result+" AP="+loopUnlocked); } __result=loopUnlocked; }
 static readonly Dictionary<IntPtr,int> loopApplied=new();
 // Rank-specific configuration calls establish the original maximum once per entitlement change.
 public static void ApronRank(int __0, ref int __result) {
  if(apronExtra<=0 || __0!=4) return;
  if(apronTarget==0) { apronTarget=__result+apronExtra; log($"APRON TARGET {__result} -> {apronTarget}"); }
  __result=Math.Max(__result,apronTarget);
 }
 public static void LoopRank(int __0, ref int __result) {
  if(__0!=6 || loopExtra<=0) return;
  if(loopTarget==0) { loopTarget=ExtendedLoopTarget(loopExtra); log($"LOOP TARGET {__result} -> {loopTarget}"); }
  if(confirmedLoopCapacity>0) __result=Math.Max(__result,confirmedLoopCapacity);
 }
 public static void ApronCapacity(ref int __result) { if(apronTarget>0 && __result>0 && __result<apronTarget) __result=apronTarget; }
 
 // Observe native allocation without forcing a second resize or modifying static fields.
 public static void ResizeTrace(int __0) { Report("RESIZE REQUEST",__0.ToString()); }
 public static void AllocateTrace(int __0) { Report("ALLOCATE REQUEST",__0.ToString()); }
 static void InspectLoop(object c,string stage) {
  try {
   var t=c.GetType(); var fields=new List<string>();
   foreach(var name in new[]{"_cells","_travel","_enteredAt","_shownFamilies","_comingInAt","_goingOutAt","_shownFrom","_shownTo","_shownLag","_waiting","_clampAt","_clamps"}) {
    var v=t.GetProperty(name)?.GetValue(c); var n=v?.GetType().GetProperty("Length")??v?.GetType().GetProperty("Count");
    fields.Add(name+"="+(v==null?"null":n?.GetValue(v)?.ToString()??"unknown"));
   }
   foreach(var name in new[]{"Capacity","UnitCount","UnitsInPipe","FreeRoom"}) fields.Add(name+"="+t.GetProperty(name)?.GetValue(c));
   Report("LOOP "+stage,string.Join(" ",fields));
  } catch(Exception e) { Report("LOOP INSPECT ERROR",e.ToString()); }
 }
 public static void LoopRestored(object __instance) { InspectLoop(__instance,"RESTORE"); }
 public static void LoopAllocated(object __instance) { InspectLoop(__instance,"ALLOCATED"); }
 public static void LoopResized(object __instance) { InspectLoop(__instance,"RESIZED"); }
 public static void LoopAwake(object __instance) { loopApplied.Remove(((Il2CppInterop.Runtime.InteropTypes.Il2CppObjectBase)__instance).Pointer); }
 public static void LoopApply(object __instance) {
  Tick();
  if(loopTarget<=0 || !loopUnlocked) return;
  var key=((Il2CppInterop.Runtime.InteropTypes.Il2CppObjectBase)__instance).Pointer;
  if(loopApplied.TryGetValue(key,out var done) && done==separatorGeneration) return;
  try {
   var c=__instance.GetType().GetProperty("_circulator")?.GetValue(__instance);
   if(c==null) return;
   InspectLoop(c,"READY target="+loopTarget);
   var t=c.GetType();
   int capacity=(int)t.GetProperty("Capacity")!.GetValue(c)!;
   int count=(int)t.GetProperty("UnitCount")!.GetValue(c)!;
   // Copy all units, including queued units, before touching native storage.
   object saved=null; MethodInfo set=null; PropertyInfo item=null; object[] expected=null;
   if(capacity<48) return;
   if(capacity==loopTarget) { confirmedLoopCapacity=capacity; loopApplied[key]=separatorGeneration; return; }
   if(count>0) {
    if(count>loopTarget) { log("LOOP RESTORE SKIPPED: contents exceed target"); return; }
    var copy=t.GetMethod("CopyUnits")!; set=t.GetMethod("SetUnits")!;
    var listType=copy.GetParameters()[0].ParameterType;
    saved=Activator.CreateInstance(listType)!;
    copy.Invoke(c,new[]{saved});
    var cp=listType.GetProperty("Count")!; item=listType.GetProperty("Item")!;
    if((int)cp.GetValue(saved)!=count) { log("LOOP RESTORE SKIPPED: snapshot count mismatch"); return; }
    expected=Enumerable.Range(0,count).Select(i=>item.GetValue(saved,new object[]{i})!).ToArray();
    if(!set.GetParameters()[0].ParameterType.IsInstanceOfType(saved)) {
     // IL2CPP interface wrappers may require an explicit native cast.
     var cast=saved.GetType().GetMethods().FirstOrDefault(m=>m.Name=="Cast" && m.IsGenericMethodDefinition && m.GetParameters().Length==0);
     if(cast==null) { log("LOOP RESTORE SKIPPED: list interface unavailable"); return; }
     saved=cast.MakeGenericMethod(set.GetParameters()[0].ParameterType).Invoke(saved,null)!;
    }
    log("LOOP SNAPSHOT VERIFIED units="+count);
   }
   if(capacity==loopTarget) { confirmedLoopCapacity=capacity; loopApplied[key]=separatorGeneration; return; }
   if(capacity>loopTarget) { loopApplied[key]=separatorGeneration; log("LOOP ABOVE TARGET: no destructive shrink"); return; }
   loopApplied[key]=separatorGeneration;
   log($"LOOP ALLOCATION {capacity} -> {loopTarget}; saved={count}");
   t.GetMethod("Allocate",BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic,null,new[]{typeof(int)},null)!.Invoke(c,new object[]{loopTarget});
   if(saved!=null) {
    set!.Invoke(c,new[]{saved});
    var copy=t.GetMethod("CopyUnits")!; var lt=copy.GetParameters()[0].ParameterType;
    var check=Activator.CreateInstance(lt)!; copy.Invoke(c,new[]{check});
    int actual=(int)lt.GetProperty("Count")!.GetValue(check)!;
    bool same=actual==count && Enumerable.Range(0,count).Select(i=>item!.GetValue(check,new object[]{i})).SequenceEqual(expected!);
    log($"LOOP RESTORE VERIFY expected={count} actual={actual} identical={same}");
    if(!same) { log("LOOP RESTORE FAILED; stop test without saving"); return; }
   }
   InspectLoop(c,"AFTER EXPANSION");
   var names=new[]{"_cells","_travel","_enteredAt","_shownFamilies","_comingInAt","_goingOutAt","_shownFrom","_shownTo","_shownLag"};
   bool valid=names.All(n=>{var v=t.GetProperty(n)?.GetValue(c); return v!=null && Convert.ToInt32(v.GetType().GetProperty("Length")!.GetValue(v))==loopTarget;});
   valid=valid && (int)t.GetProperty("Capacity")!.GetValue(c)! ==loopTarget && (int)t.GetProperty("UnitCount")!.GetValue(c)! ==count && (int)t.GetProperty("FreeRoom")!.GetValue(c)! ==loopTarget-count;
   if(valid) { confirmedLoopCapacity=loopTarget; log("LOOP EXPANSION VERIFIED "+loopTarget); }
   else log("LOOP EXPANSION NOT VERIFIED; stop test and discard test save");
  } catch(Exception e) { Report("LOOP OBSERVE ERROR",e.ToString()); }
 }

 static long[] lastItems=Array.Empty<long>();
 static readonly Dictionary<IntPtr,int> applied=new();
 static readonly Dictionary<string,string> capacityLogs=new();
 static void Report(string key,string value) { if(!capacityLogs.TryGetValue(key,out var old)||old!=value){capacityLogs[key]=value;log("EXTENDED "+key+" "+value);} }
 public static void HandCapacity(ref int __result) { if(handExtra>0 && __result>=7 && __result<handTarget) __result=handTarget; }
 public static void VatCapacity(ref int __result) { if(vatExtra>0 && __result>=28 && __result<vatTarget) __result=vatTarget; }
 public static void MarkDirty() { dirty=true; }
 public static void VatAwake(object __instance) { applied.Remove(((Il2CppInterop.Runtime.InteropTypes.Il2CppObjectBase)__instance).Pointer); }
 public static void VatApply(object __instance) {
  if(vatExtra<=0) return;
  var key=((Il2CppInterop.Runtime.InteropTypes.Il2CppObjectBase)__instance).Pointer;
  if(applied.TryGetValue(key,out var done) && done==generation) return;
  applied[key]=generation;
  try {
   var facade=__instance.GetType().GetProperty("_facade")?.GetValue(__instance);
   var contents=facade?.GetType().GetProperty("Contents")?.GetValue(facade);
   if(contents==null) { applied.Remove(key); return; }
   var t=contents.GetType(); int current=(int)t.GetProperty("Capacity")!.GetValue(contents)!;
   if(current>=28 && current<vatTarget) t.GetMethod("SetCapacity",new[]{typeof(int)})!.Invoke(contents,new object[]{vatTarget});
   if(current<28) { applied.Remove(key); return; }
   Report("VAT CONTENTS",current+" -> "+t.GetProperty("Capacity")!.GetValue(contents));
  } catch(Exception e) { Report("VAT APPLY ERROR",e.ToString()); }
 }
 static void Patch(Harmony h,Assembly a,string type,string method,string postfix) {
  try { var m=AccessTools.Method(a.GetType(type,true)!,method) ?? throw new MissingMethodException(type,method); h.Patch(m,postfix:new HarmonyMethod(typeof(SkillGrant).GetMethod(postfix))); log("EXTENDED PATCH OK "+type+"::"+method); }
  catch(Exception e){log("EXTENDED PATCH ERROR "+type+"::"+method+" "+e);}
 }

 static readonly Dictionary<long,string[]> chains=new(){
  {120000200, new[]{"ExtraHand1","ExtraHand2","ExtraHand3","ExtraHand4"}},
  {120000201, new[]{"GreaterVat1","GreaterVat2","GreaterVat3","GreaterVat4"}},
  {120000202, new[]{"KinshipSight1","KinshipSight2","KinshipSight3","KinshipSight4"}},
  {120000203, new[]{"Apron1","Apron2","Apron3","Apron4"}},
  {120000204, new[]{"BigJump1","BigJump2"}},
  {120000205, new[]{"SeparatorHolder4","SeparatorHolder5","SeparatorHolder6","SeparatorHolder7"}},
  {120000206, new[]{"SeparatorLoop1","SeparatorLoop2","SeparatorLoop3","SeparatorLoop4","SeparatorLoop5","SeparatorLoop6"}},
  {120000207, new[]{"SeparatorVatLink","SeparatorVatLink2"}},
  {120000000, new[]{"StepBack"}},
  {120000001, new[]{"Sprint"}},
  {120000002, new[]{"ExtraHand1"}},
  {120000003, new[]{"ExtraHand2"}},
  {120000004, new[]{"ExtraHand3"}},
  {120000005, new[]{"ExtraHand4"}},
  {120000006, new[]{"BigJump1"}},
  {120000007, new[]{"BigJump2"}},
  {120000008, new[]{"GreaterVat1"}},
  {120000009, new[]{"GreaterVat2"}},
  {120000010, new[]{"GreaterVat3"}},
  {120000011, new[]{"GreaterVat4"}},
  {120000012, new[]{"KinshipSight1"}},
  {120000013, new[]{"KinshipSight2"}},
  {120000014, new[]{"KinshipSight3"}},
  {120000015, new[]{"KinshipSight4"}},
  {120000016, new[]{"CohortSight"}},
  {120000017, new[]{"Apron1"}},
  {120000018, new[]{"Apron2"}},
  {120000019, new[]{"Apron3"}},
  {120000020, new[]{"Apron4"}},
  {120000021, new[]{"ShelfPour"}},
  {120000022, new[]{"SeparatorHolder4"}},
  {120000023, new[]{"SeparatorHolder5"}},
  {120000024, new[]{"SeparatorLoop1"}},
  {120000025, new[]{"SeparatorLoop2"}},
  {120000026, new[]{"SeparatorLoop3"}},
  {120000027, new[]{"SeparatorHolder6"}},
  {120000028, new[]{"SeparatorLoop4"}},
  {120000029, new[]{"SeparatorHolder7"}},
  {120000030, new[]{"SeparatorLoop5"}},
  {120000031, new[]{"SeparatorLoop6"}},
  {120000032, new[]{"SeparatorVatLink"}},
  {120000033, new[]{"SeparatorVatLink2"}},
  {120000034, new[]{"AutoShelve"}},
 };
 public static void Install(Harmony h,Func<long[]> source,Action<string> writer) {
  InstallUnlock(h,source,writer);
  try {
   var a=Assembly.Load("CodeBase");
   var t=a.GetType("CodeBase.Services.DataMediatorService.SkillsDataMediator",true)!;
   h.Patch(AccessTools.Method(t,"get_OwnedCount"),postfix:new HarmonyMethod(typeof(SkillGrant).GetMethod(nameof(Capture))));
   Patch(h,a,"CodeBase.Services.DataMediatorService.DataMediator","get_Skills",nameof(CaptureSkills));
   var hero=a.GetType("CodeBase.Components.Hero.HeroAimSensor",true)!;
   h.Patch(AccessTools.Method(hero,"Update"),postfix:new HarmonyMethod(typeof(SkillGrant).GetMethod(nameof(Tick))));
   log("SKILL GRANT PATCH OK");
   Patch(h,a,"CodeBase.Services.ConfigsService.HeroConfig","GetApronCapacity",nameof(ApronRank));
   Patch(h,a,"CodeBase.Components.Apron.ApronPotionsArranger","get_Capacity",nameof(ApronCapacity));
   Patch(h,a,"CodeBase.Components.Apron.ApronFacade","get_Capacity",nameof(ApronCapacity));
   Patch(h,a,"CodeBase.Services.ConfigsService.EssenceSeparatorConfig","GetCapacity",nameof(LoopRank));
   var circ=a.GetType("CodeBase.Components.EssenceSeparator.EssenceLoopCirculator",true)!;
   foreach(var pair in new[]{("Resize",nameof(ResizeTrace)),("Allocate",nameof(AllocateTrace))}) {
    try { h.Patch(AccessTools.Method(circ,pair.Item1),prefix:new HarmonyMethod(typeof(SkillGrant).GetMethod(pair.Item2))); log("TRACE PATCH OK "+pair.Item1); }
    catch(Exception e) { log("TRACE PATCH ERROR "+e); }
   }
   Patch(h,a,"CodeBase.Components.EssenceSeparator.EssenceLoopCirculator","Restore",nameof(LoopRestored));
   Patch(h,a,"CodeBase.Components.EssenceSeparator.EssenceLoopCirculator","Allocate",nameof(LoopAllocated));
   Patch(h,a,"CodeBase.Components.EssenceSeparator.EssenceLoopCirculator","Resize",nameof(LoopResized));
   Patch(h,a,"CodeBase.Components.EssenceSeparator.EssenceLoopCapacityApplier","Awake",nameof(LoopAwake));
   Patch(h,a,"CodeBase.Components.EssenceSeparator.EssenceLoopCapacityApplier","Update",nameof(LoopApply));

   Patch(h,a,"CodeBase.Services.ConfigsService.HeroConfig","get_HandCapacity",nameof(HandCapacity));
   Patch(h,a,"CodeBase.Components.Hand.HandPotionsArranger","get_BottleCount",nameof(HandCapacity));
   Patch(h,a,"CodeBase.Components.Hand.HandFacade","get_BottleCount",nameof(HandCapacity));
   Patch(h,a,"CodeBase.Services.ConfigsService.VatConfig","GetCapacity",nameof(VatCapacity));
   Patch(h,a,"CodeBase.Services.DataMediatorService.VatsDataMediator","get_Capacity",nameof(VatCapacity));
   Patch(h,a,"CodeBase.Components.Vats.VatConfigResolver","get_Capacity",nameof(VatCapacity));
   Patch(h,a,"CodeBase.Components.Vats.VatFacade","get_Capacity",nameof(VatCapacity));
   Patch(h,a,"CodeBase.Components.Vats.VatFillLevelDriver","get_Capacity",nameof(VatCapacity));
   Patch(h,a,"CodeBase.Components.Vats.VatCapacityApplier","Awake",nameof(VatAwake));
   Patch(h,a,"CodeBase.Components.Vats.VatCapacityApplier","Update",nameof(VatApply));

  } catch(Exception e) { log("SKILL GRANT PATCH ERROR "+e); }
 }
 public static void Capture(object __instance) { if(mediator==null || ((Il2CppInterop.Runtime.InteropTypes.Il2CppObjectBase)mediator).Pointer!=((Il2CppInterop.Runtime.InteropTypes.Il2CppObjectBase)__instance).Pointer) { mediator=__instance; dirty=true; applied.Clear(); generation++; } }
 static readonly long[] allNativeSkills=Enumerable.Range(0,35).Select(i=>120000000L+i).ToArray();
 public static long[] AllNativeSkills()=>allNativeSkills;
 static IntPtr auditedMediator;
 static string last="";
 public static void Tick() {
  if(DateTime.UtcNow<next) return;
  next=DateTime.UtcNow.AddMilliseconds(250);
  var received=items(); RefreshUnlock(received);
  if(mediator==null) return;
  SkillPointProbe.Sample(mediator);
  try {
   var ptr=((Il2CppInterop.Runtime.InteropTypes.Il2CppObjectBase)mediator).Pointer;
   if(ptr!=auditedMediator) {
    var t=mediator.GetType();
    log("START MODE AUDIT mode="+SaveModeTest.Mode+" owned="+t.GetProperty("OwnedCount")?.GetValue(mediator)+" total="+t.GetProperty("TotalCount")?.GetValue(mediator)+" entitlementCount="+received.Length);
    auditedMediator=ptr;
   }
  } catch(Exception e) { log("START MODE AUDIT ERROR "+e.GetBaseException().Message); }

  if(received.Length==0) return;
  if(!dirty && appliedLoopCapacity==configuredLoopCapacity && (ReferenceEquals(received,lastItems) || received.SequenceEqual(lastItems))) return;
  dirty=false; lastItems=received;
  try {
   var t=mediator.GetType(); var owned=t.GetProperty("Owned")!.GetValue(mediator)!;
   var isOwned=t.GetMethod("IsOwned")!; var et=isOwned.GetParameters()[0].ParameterType;
   var add=owned.GetType().GetMethods().Single(m=>m.Name=="Add" && m.GetParameters().Length==1 && m.GetParameters()[0].ParameterType==et);
   var counts=new Dictionary<long,int>();
   var order=new List<long>();
   foreach(long id in received) {
    if(!counts.ContainsKey(id)) { counts[id]=0; order.Add(id); }
    counts[id]++;
   }
   var desiredList=new List<string>();
   var seen=new HashSet<string>();
   foreach(long id in order) {
    if(!chains.ContainsKey(id)) continue;
    int remaining=counts[id];
    foreach(string name in chains[id]) {
     if(remaining--<=0) break;
     if(seen.Add(name)) desiredList.Add(name);
    }
   }
   string[] desired=desiredList.ToArray();
   var verified=new List<string>();
   foreach(var name in desired) {
    var skill=Enum.Parse(et,name);
    if(!(bool)isOwned.Invoke(mediator,new[]{skill})!) { add.Invoke(owned,new[]{skill}); log("SKILL GRANT ATTEMPT "+name); }
    if((bool)isOwned.Invoke(mediator,new[]{skill})!) verified.Add(name);
   }
   if(chains[120000200].All(verified.Contains)) handExtra=Math.Max(handExtra,Math.Clamp(received.Count(x=>x==120000200)-4,0,8));
   if(chains[120000201].All(verified.Contains)) vatExtra=Math.Max(vatExtra,Math.Clamp(received.Count(x=>x==120000201)-4,0,8));
   int ae=chains[120000203].All(verified.Contains)?Math.Clamp(received.Count(x=>x==120000203)-4,0,8):0;
   int le=chains[120000206].All(verified.Contains)?Math.Clamp(received.Count(x=>x==120000206)-6,0,6):0;
   if(ae!=apronExtra) { apronExtra=ae; apronTarget=0; }
   if(le!=loopExtra || appliedLoopCapacity!=configuredLoopCapacity) { appliedLoopCapacity=configuredLoopCapacity; loopExtra=le; loopTarget=ExtendedLoopTarget(le); confirmedLoopCapacity=0; separatorGeneration++; log("LOOP ENTITLEMENT TARGET "+loopTarget); }
   Report("MAX TEST",$"apronBonus={apronExtra} loopBonus={loopExtra} holder=vanilla; loop experimental snapshot restore");
   int newHand=7+handExtra, newVat=28+4*vatExtra;
   if(newHand!=handTarget || newVat!=vatTarget) { handTarget=newHand; vatTarget=newVat; generation++; log($"CAPACITY TARGETS hand={handTarget} vat={vatTarget}"); }
   dirty=false;
   Report("ENTITLEMENTS",$"ExtraHand={Math.Min(12,received.Count(x=>x==120000200))} GreaterVat={Math.Min(12,received.Count(x=>x==120000201))} activeBonus={handExtra}/{vatExtra}");
   var status="SKILL VERIFIED "+verified.Count+"/"+desired.Length+" "+string.Join(",",verified);
   if(status!=last) { log(status); last=status; }
  } catch(Exception e) { var status="SKILL GRANT ERROR "+e; if(status!=last){log(status);last=status;} }
 }
}
