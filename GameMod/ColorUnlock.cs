using System;
using System.IO;
using System.Reflection;
using System.Collections.Generic;
using System.Text.Json;
using HarmonyLib;
using BepInEx;
using UnityEngine;
internal static class ColorUnlock {
 static readonly string[] Families={"Vitality","Arcana","Vigor","Might","Swiftness","Remedy","Sorcery","Charms","Wards","Fortune","Veils","Venoms","Curses"};
 const long All=(1L<<52)-1;
 static long Expand(int m){long r=0;for(int i=0;i<13;i++)if((m&(1<<i))!=0)r|=15L<<(i*4);return r;}
 static string PathFor(string key)=>Path.Combine(Paths.BepInExRootPath,"APFEP-colors-"+key+".txt");
 internal static void StoreStart(string key,JsonElement sd){
  int m=8191; if(sd.TryGetProperty("color_start_mask",out var v))m=v.GetInt32();
  if(m<1||m>8191)throw new IOException("Invalid color mask");
  long sections=Expand(m); if(sd.TryGetProperty("section_start_mask",out var sv))sections=sv.GetInt64();
  if(sections<1||sections>All)throw new IOException("Invalid section mask");
  int size=0,start=0; if(sd.TryGetProperty("pack_size",out var ps))size=ps.GetInt32();if(sd.TryGetProperty("pack_start",out var pi))start=pi.GetInt32();
  if(size!=0 && (Array.IndexOf(new[]{1,5,10,20,40},size)<0 || start<0 || start>=4160 || start%320!=0))throw new IOException("Invalid pack configuration");
  var packPath=PathFor(key)+".pack";string config=size+":"+start;if(File.Exists(packPath)&&File.ReadAllText(packPath)!=config)throw new IOException("Pack configuration changed");File.WriteAllText(packPath+".tmp",config);File.Move(packPath+".tmp",packPath,true);
  if(sd.TryGetProperty("bundle_map",out var bm)){
   int cm=sd.GetProperty("combined_color_mask").GetInt32(), bs=sd.GetProperty("bundle_start").GetInt32();
   var ids=new List<int>();foreach(var e in bm.EnumerateArray())ids.Add(e.GetInt32());
   if(ids.Count!=4160||cm<1||cm>8191||bs<1||bs>4160||ids.Exists(x=>x<0||x>=4160))throw new IOException("Invalid combined configuration");
   string cp=PathFor(key)+".combined", cfg=cm+":"+bs+":"+string.Join(",",ids);if(File.Exists(cp)&&File.ReadAllText(cp)!=cfg)throw new IOException("Combined configuration changed");File.WriteAllText(cp+".tmp",cfg);File.Move(cp+".tmp",cp,true);
  }
  var filterPath=PathFor(key)+".filter";bool enabled=!sd.TryGetProperty("hide_unshelvable_potions",out var fp)||fp.GetInt32()!=0;File.WriteAllText(filterPath+".tmp",enabled?"1":"0");File.Move(filterPath+".tmp",filterPath,true);
  bool hide=sd.TryGetProperty("hide_finished_potions",out var hf)&&hf.GetInt32()!=0&&sd.TryGetProperty("victory_condition",out var vc)&&vc.GetString()=="mixed_potion_count"&&sd.TryGetProperty("potion_shelving_checks",out var sc)&&sc.GetInt32()==0;
  File.WriteAllText(PathFor(key)+".finished",hide?"1":"0");
  var path=PathFor(key); if(File.Exists(path)&&ReadMask(path)!=sections)throw new IOException("Unlock mask changed for existing seed");
  File.WriteAllText(path+".tmp","sections:"+sections);File.Move(path+".tmp",path,true);
 }
 static bool filterEnabled, finishedEnabled, finishedVisible;
 static readonly HashSet<int> finishedHidden=new(), finishedPending=new();
 static readonly Dictionary<int,List<Renderer>> finishedRenderers=new();
 static void FinishedVisual(int id,GameObject go,bool hide){
  if(hide){
   if(finishedRenderers.ContainsKey(id))return;
   var changed=new List<Renderer>();
   foreach(var renderer in go.GetComponentsInChildren<Renderer>(true)){if(renderer!=null&&renderer.enabled){renderer.enabled=false;changed.Add(renderer);}}
   finishedRenderers[id]=changed;
  }else if(finishedRenderers.TryGetValue(id,out var changed)){foreach(var renderer in changed)if(renderer!=null)renderer.enabled=true;finishedRenderers.Remove(id);}
 }
 static int finishedScanCursor; static int[] finishedScanIds=Array.Empty<int>();
 internal static bool FinishedToggleAvailable=>false;
 internal static bool FinishedVisible=>finishedVisible;
 internal static void ToggleFinished(){if(!FinishedToggleAvailable)return;finishedVisible=!finishedVisible;Apply(Mask());}
 static bool FinishedHide(int id){
  if(!finishedEnabled||finishedVisible)return false;
  try{var p=facades[id];var f=p.GetType().GetProperty("IsFinished")?.GetValue(p);
   return f?.GetType().GetProperty("Value")?.GetValue(f) is bool done&&done&&(finishedHidden.Contains(id)||(bool)loose.GetValue(p))&&!(bool)socketed.GetValue(p)&&!(bool)hanging.GetValue(p)&&!(bool)pouring.GetValue(p)&&!(bool)receiving.GetValue(p)&&!(bool)draining.GetValue(p)&&!(bool)viewModel.GetValue(p)&&!(bool)away.GetValue(p);
  }catch(Exception){return false;}
 }
 static readonly Dictionary<int,Component> facades=new();
 static readonly HashSet<int> dirty=new(), filterHidden=new();
 static int usableColors;
 static PropertyInfo contents, loose, hanging, socketed, pouring, receiving, draining, count;
 static MethodInfo contains;
 static object[] familyValues;
 static int[] bundleMap; static int startColors,startBundles,activeColors; static long[] lastItems;
 static int CombinedColors(){int m=startColors;foreach(long id in client.ColorItems())if(id>=120001001&&id<=120001013)m|=1<<(int)(id-120001001);return m;}
 static HashSet<int> BundleOwned(){var got=new HashSet<int>();foreach(long id in client.ColorItems())if(id>=120040000&&id<120044160)got.Add((int)(id-120040000));var r=new HashSet<int>();for(int i=0;i<4160;i++)if(bundleMap[i]<startBundles||got.Contains(bundleMap[i]))r.Add(i);return r;}
 static int ColorMask(long mask){if(bundleMap!=null){int combinedMask=0;for(int i=0;i<13;i++)if((activeColors&(1<<i))!=0&&(mask&(15L<<(i*4)))!=0)combinedMask|=1<<i;return combinedMask;}int r=0;for(int i=0;i<13;i++)if(packSize==0?(mask&(15L<<(i*4)))!=0:false)r|=1<<i;if(packSize!=0)foreach(int i in owned)r|=1<<(i/320);return r;}
 static void InitFilter(Assembly a,Harmony h){
  var t=a.GetType("CodeBase.Components.Potions.PotionFacade",true);
  contents=t.GetProperty("Contents");loose=t.GetProperty("IsLooseAtRest");hanging=t.GetProperty("IsHanging");socketed=t.GetProperty("IsSocketed");pouring=t.GetProperty("IsPouringOut");receiving=t.GetProperty("IsReceiving");draining=t.GetProperty("IsDraining");
  resting=t.GetProperty("IsResting");viewModel=t.GetProperty("IsViewModel");away=t.GetProperty("IsAwayOnErrand");carryState=t.GetProperty("CarryState");
  count=contents.PropertyType.GetProperty("Count");contains=AccessTools.Method(contents.PropertyType,"Contains");familyValues=new object[13];for(int i=0;i<13;i++)familyValues[i]=Enum.Parse(contains.GetParameters()[0].ParameterType,Families[i]);
  var settler=a.GetType("CodeBase.Components.Potions.PotionSettler",true);
  h.Patch(AccessTools.Method(settler,"ComeToRest"),postfix:new HarmonyMethod(typeof(ColorUnlock).GetMethod(nameof(Settled))));
  var persistence=a.GetType("CodeBase.Services.PotionsPersistenceService.PotionsPersistence",true);
  foreach(string name in new[]{"RecordDropped","RecordPlaced"})h.Patch(AccessTools.Method(persistence,name),postfix:new HarmonyMethod(typeof(ColorUnlock).GetMethod(nameof(Changed))));
  log("ESSENCE FILTER INSTALLED");
 }
 public static void Settled(object __instance){if(!ready||(!filterEnabled&&!finishedEnabled&&!client.LicenseEnabled))return;try{Changed(__instance.GetType().GetProperty("_facade").GetValue(__instance));}catch(Exception e){log("ESSENCE FILTER EVENT ERROR "+e.GetBaseException().Message);}}
 public static void Changed(object __0){if(!ready||(!filterEnabled&&!finishedEnabled&&!client.LicenseEnabled)||__0==null)return;try{int id=Uid(__0);if(facades.ContainsKey(id)){dirty.Add(id);if(finishedEnabled)finishedPending.Add(id); }}catch(Exception e){log("ESSENCE FILTER EVENT ERROR "+e.GetBaseException().Message);}}
 static bool Filter(int id){if(!filterEnabled||usableColors==8191)return false;try{var p=facades[id];if((!filterHidden.Contains(id)&&!(bool)loose.GetValue(p))||(bool)hanging.GetValue(p)||(bool)socketed.GetValue(p)||(bool)pouring.GetValue(p)||(bool)receiving.GetValue(p)||(bool)draining.GetValue(p))return false;var liquid=contents.GetValue(p);if((int)count.GetValue(liquid)==0)return false;for(int i=0;i<13;i++)if((usableColors&(1<<i))!=0&&(bool)contains.Invoke(liquid,new[]{familyValues[i]}))return false;return true;}catch(Exception e){if(filterErrors++<3)log("ESSENCE FILTER READ ERROR "+e.GetBaseException().Message);return false;}}
 static int filterErrors;
 static bool licenseBlocked;
 static float pendingNotice;
 static PropertyInfo resting, viewModel, away, carryState;
 static readonly HashSet<int> licenseDiagnosed=new();
 static readonly HashSet<int> licenseHidden=new(), licensePending=new();
 static bool LicenseHide(int id,GameObject go){
  if(!licenseBlocked){licensePending.Remove(id);return false;}
  var p=facades[id];
  var finished=p.GetType().GetProperty("IsFinished")?.GetValue(p);
  if(!(finished?.GetType().GetProperty("Value")?.GetValue(finished) is bool done))throw new IOException("Cannot read potion finish state");
  if(done){licensePending.Remove(id);return false;}
  if(hiddenBottles.Contains(id)||!go.activeSelf){licensePending.Remove(id);return true;}
  bool isLoose=(bool)loose.GetValue(p), isSocketed=(bool)socketed.GetValue(p), isHanging=(bool)hanging.GetValue(p);
  bool isPouring=(bool)pouring.GetValue(p), isReceiving=(bool)receiving.GetValue(p), isDraining=(bool)draining.GetValue(p);
  bool isResting=(bool)resting.GetValue(p), isViewModel=(bool)viewModel.GetValue(p), isAway=(bool)away.GetValue(p);
  // Socketed bottles may be stationary in a shelf; do not require loose-at-rest for them.
  bool safe=(isLoose||isSocketed||isResting)&&!isHanging&&!isPouring&&!isReceiving&&!isDraining&&!isViewModel&&!isAway;
  if(licenseDiagnosed.Add(id)){
   var state=carryState.GetValue(p);var value=state?.GetType().GetProperty("Value")?.GetValue(state);
   log("LICENSE STATE uid="+id+" loose="+isLoose+" socketed="+isSocketed+" resting="+isResting+" hanging="+isHanging+" pouring="+isPouring+" receiving="+isReceiving+" draining="+isDraining+" viewModel="+isViewModel+" away="+isAway+" carry="+value+" safe="+safe);
  }
  if(!safe){licensePending.Add(id);return false;}
  licensePending.Remove(id);return true;
 }
 static void RefreshLicense(){
  bool blocked=client.LicenseBlocked();
  if(blocked!=licenseBlocked){licenseBlocked=blocked;licenseDiagnosed.Clear();Apply(Mask());log("LICENSE VISIBILITY blocked="+blocked+" hidden="+licenseHidden.Count+" pending="+licensePending.Count);}
  if(licensePending.Count!=0){foreach(int id in new List<int>(licensePending))Bottle(id,bottles[id],applied);
   if(licensePending.Count!=0 && Time.realtimeSinceStartup>=pendingNotice){pendingNotice=Time.realtimeSinceStartup+5f;log("LICENSE PENDING unsafe to hide uid="+string.Join(",",licensePending));}
  }
 }
 static void Bottle(int id,GameObject go,long mask){if(go==null)return;bool allowed=Allowed(id,false,mask);bool filtered=allowed&&Filter(id);if(filtered)filterHidden.Add(id);else filterHidden.Remove(id);if(!allowed)licensePending.Remove(id);bool licensed=allowed&&LicenseHide(id,go);if(licensed)licenseHidden.Add(id);else licenseHidden.Remove(id);bool finished=allowed&&FinishedHide(id);if(finished)finishedHidden.Add(id);else finishedHidden.Remove(id);FinishedVisual(id,go,finished);bool on=allowed&&!filtered&&!licensed; if(allowed&&licensePending.Contains(id)&&go.activeSelf)on=true;if(!on&&go.activeSelf){go.SetActive(false);hiddenBottles.Add(id);}else if(on&&hiddenBottles.Remove(id))go.SetActive(true);}
 static readonly HashSet<int> hiddenBottles=new(), hiddenSlots=new();
 static long ReadMask(string path){string v=File.ReadAllText(path);return v.StartsWith("sections:")?long.Parse(v.Substring(9)):Expand(int.Parse(v));}
 static int packSize,packStart; static HashSet<int> owned=new();
 static int Index(int uid,bool slot){int f=slot?(uid-10000000)/100000:uid/1000000;int s=slot?((uid-10000000)/10000)%10:(uid/100000)%10;int n=slot?uid%10000:uid%100000;return f>=1&&f<=13&&s>=1&&s<=4&&n>=1&&n<=80?((f-1)*4+s-1)*80+n-1:-1;}
 static HashSet<int> PackOwned(){var r=new HashSet<int>();for(int i=packStart;i<packStart+packSize;i++)r.Add(i);int tier=Array.IndexOf(new[]{1,5,10,20,40},packSize);foreach(long id in client.ColorItems()){long offset=id-120010000-tier*5000;if(offset>=0&&offset<4160&&offset%packSize==0)for(int j=0;j<packSize;j++)r.Add((int)offset+j);}return r;}
 internal static bool CompletionAllowed(int uid){return initial==All&&packSize==0&&bundleMap==null || ready&&Allowed(uid,false,applied);}
 static bool Allowed(int uid,bool slot,long mask){int index=Index(uid,slot);if(bundleMap!=null){if(index<0)return true;return (activeColors&(1<<(index/320)))!=0&&(mask&(1L<<(index/80)))!=0&&(slot||owned.Contains(index));}return packSize!=0?(index<0||owned.Contains(index)):(Bit(uid,slot)&mask)!=0;}
 static long initial=All, applied=-1; static ApClient client; static Action<string> log; static bool ready; static float next;
 static readonly Dictionary<int,GameObject> bottles=new(); static readonly Dictionary<int,GameObject> slots=new();
 static long Bit(int uid,bool slot){int f=slot?(uid-10000000)/100000:uid/1000000;int s=slot?((uid-10000000)/10000)%10:(uid/100000)%10;return f>=1&&f<=13&&s>=1&&s<=4?1L<<((f-1)*4+s-1):0;}
 static long Mask(){long m=initial;foreach(long id in client.ColorItems()){if(bundleMap==null&&id>=120001001&&id<=120001013)m|=15L<<((int)(id-120001001)*4);else if(id>=120001101&&id<=120001152)m|=1L<<(int)(id-120001101);}return m;}
 public static void Install(Harmony h,ApClient c,Action<string> writer){client=c;log=writer;try{
  var path=PathFor(SaveModeTest.Key);if(File.Exists(path))initial=ReadMask(path);if(initial<1||initial>All)throw new IOException("Invalid mask");var pp=path+".pack";if(File.Exists(pp)){var parts=File.ReadAllText(pp).Split(':');packSize=int.Parse(parts[0]);packStart=int.Parse(parts[1]);}filterEnabled=!File.Exists(path+".filter")||File.ReadAllText(path+".filter")=="1";var cp=path+".combined";if(File.Exists(cp)){var parts=File.ReadAllText(cp).Split(':');startColors=int.Parse(parts[0]);startBundles=int.Parse(parts[1]);bundleMap=Array.ConvertAll(parts[2].Split(','),int.Parse);if(bundleMap.Length!=4160)throw new IOException("Invalid bundle map");}finishedEnabled=File.Exists(path+".finished")&&File.ReadAllText(path+".finished")=="1";if(initial==All&&packSize==0&&bundleMap==null&&!client.LicenseEnabled&&!finishedEnabled)return;
  var a=Assembly.Load("CodeBase");var pop=a.GetType("CodeBase.Components.Lab.LabPotionsPopulator",true);var slot=a.GetType("CodeBase.Components.Slots.SlotFacade",true);
  if(filterEnabled||finishedEnabled||client.LicenseEnabled)try{InitFilter(a,h);}catch(Exception e){filterEnabled=false;finishedEnabled=false;log("ESSENCE FILTER INSTALL ERROR "+e);if(client.LicenseEnabled)throw;}
  h.Patch(AccessTools.Method(pop,"Populate"),prefix:new HarmonyMethod(typeof(ColorUnlock).GetMethod(nameof(Begin))));
  h.Patch(AccessTools.Method(pop,"Report",new[]{typeof(int),typeof(int),typeof(int),typeof(int)}),postfix:new HarmonyMethod(typeof(ColorUnlock).GetMethod(nameof(Report))));
  h.Patch(AccessTools.Method(slot,"CanAccept"),prefix:new HarmonyMethod(typeof(ColorUnlock).GetMethod(nameof(Accept))));
  h.Patch(AccessTools.Method(a.GetType("CodeBase.Components.Hero.HeroAimSensor",true),"Update"),postfix:new HarmonyMethod(typeof(ColorUnlock).GetMethod(nameof(Tick))));
  log("COLOR LOCK INSTALLED mask="+initial);
 }catch(Exception e){log("COLOR LOCK INSTALL ERROR "+e);}}
 public static void Begin(){ready=false;applied=-1;bottles.Clear();slots.Clear();hiddenBottles.Clear();hiddenSlots.Clear();facades.Clear();dirty.Clear();filterHidden.Clear();finishedHidden.Clear();finishedRenderers.Clear();finishedPending.Clear();finishedScanCursor=0;finishedScanIds=Array.Empty<int>();finishedVisible=false;filterErrors=0;licenseHidden.Clear();licensePending.Clear();licenseDiagnosed.Clear();licenseBlocked=false;}
 static int Uid(object o)=>(int)o.GetType().GetProperty("Uid").GetValue(o);
 public static bool Accept(object __instance,ref bool __result){if(!ready)return true;long bit=Bit(Uid(__instance),true);if(bit!=0&&!Allowed(Uid(__instance),true,applied)){__result=false;return false;}return true;}
 static void Collect(object pop,string method,int uid,Dictionary<int,GameObject> target){var args=new object[]{uid,null};if((bool)AccessTools.Method(pop.GetType(),method).Invoke(pop,args)&&args[1] is Component c&&c!=null){target[uid]=c.gameObject;if(target==bottles)facades[uid]=c;}}
 public static void Report(object __instance){try{
  for(int f=1;f<=13;f++)for(int s=1;s<=4;s++)for(int i=1;i<=80;i++){int uid=f*1000000+s*100000+i;Collect(__instance,"TryGetPotion",uid,bottles);Collect(__instance,"TryGetSlot",10000000+f*100000+s*10000+i,slots);}
  log("COLOR LOCK INDEX bottles="+bottles.Count+" slots="+slots.Count);if(bottles.Count!=4160||slots.Count!=4160){log("COLOR LOCK ABORT incomplete index");return;}var pointers=new HashSet<IntPtr>();int duplicates=0;foreach(var b in bottles.Values)if(!pointers.Add(b.Pointer))duplicates++;log("POTION INDEX AUDIT unique="+pointers.Count+" duplicate objects="+duplicates);if(duplicates!=0)return;ready=true;licenseBlocked=client.LicenseBlocked();if(bundleMap!=null){activeColors=CombinedColors();owned=BundleOwned();lastItems=client.ColorItems();}if(packSize!=0)owned=PackOwned();Apply(Mask());log("LICENSE INITIAL blocked="+licenseBlocked+" hidden="+licenseHidden.Count+" pending="+licensePending.Count);
 }catch(Exception e){ready=false;log("COLOR LOCK INDEX ERROR "+e);}}
 static void Toggle(Dictionary<int,GameObject> objects,HashSet<int> hidden,long mask,bool slot){foreach(var p in objects){if(p.Value==null)continue;bool on=Allowed(p.Key,slot,mask);if(!on&&p.Value.activeSelf){p.Value.SetActive(false);hidden.Add(p.Key);}else if(on&&hidden.Remove(p.Key))p.Value.SetActive(true);}}
 static void Audit(long mask){
  if(bundleMap==null)return;
  try{
   int color=0,section=0,bundle=0,eligible=0,filtered=0,visible=0,mismatch=0,duplicates=0,missing=0;
   var pointers=new HashSet<IntPtr>();var ids=new HashSet<int>();
   var received=new HashSet<int>();foreach(long id in client.ColorItems())if(id>=120040000&&id<120044160)received.Add((int)(id-120040000));
   var stats=new Dictionary<int,int[]>();
   foreach(var p in bottles){int i=Index(p.Key,false);if(i<0||p.Value==null){missing++;continue;}
    if(!pointers.Add(p.Value.Pointer)||!ids.Add(Uid(facades[p.Key])))duplicates++;
    bool c=(activeColors&(1<<(i/320)))!=0, t=(mask&(1L<<(i/80)))!=0, b=owned.Contains(i), f=filterHidden.Contains(p.Key);
    bool expected=c&&t&&b&&!f&&!licenseHidden.Contains(p.Key);bool actual=p.Value.activeSelf;
    if(!c)color++;if(!t)section++;if(!b)bundle++;if(c&&t&&b)eligible++;if(f)filtered++;if(actual)visible++;
    if(expected!=actual)mismatch++;
    int bid=bundleMap[i];if(bid<startBundles||received.Contains(bid)){if(!stats.TryGetValue(bid,out var a)){a=new int[6];stats.Add(bid,a);}a[0]++;if(!c)a[1]++;if(!t)a[2]++;if(f)a[3]++;if(actual)a[4]++;if(expected!=actual)a[5]++;}
   }
   int slotMismatch=0;foreach(var p in slots)if(p.Value==null||p.Value.activeSelf!=Allowed(p.Key,true,mask))slotMismatch++;
   log("VISIBILITY AUDIT eligible="+eligible+" visible="+visible+" colorBlocked="+color+" sectionBlocked="+section+" bundleBlocked="+bundle+" licenseHidden="+licenseHidden.Count+" licensePending="+licensePending.Count+" filtered="+filtered+" mismatch="+mismatch+" duplicates="+duplicates+" missing="+missing+" slotMismatch="+slotMismatch);
   foreach(var p in stats){var a=p.Value;log("BUNDLE AUDIT id="+(p.Key+1)+" total="+a[0]+" colorBlocked="+a[1]+" sectionBlocked="+a[2]+" filtered="+a[3]+" visible="+a[4]+" mismatch="+a[5]);}
  }catch(Exception e){log("VISIBILITY AUDIT ERROR "+e.GetBaseException().Message);}
 }
 static void RefreshFinished(){
  if(!finishedEnabled||finishedVisible)return;
  if(finishedScanIds.Length!=bottles.Count){finishedScanIds=new int[bottles.Count];bottles.Keys.CopyTo(finishedScanIds,0);finishedScanCursor=0;}
  // Revisit a bounded batch, including bottles whose settle event arrived too early.
  for(int n=0;n<Math.Min(256,finishedScanIds.Length);n++){
   int id=finishedScanIds[finishedScanCursor++];if(finishedScanCursor>=finishedScanIds.Length)finishedScanCursor=0;
   if(!finishedHidden.Contains(id)&&FinishedHide(id))Bottle(id,bottles[id],applied);
  }
  foreach(int id in new List<int>(finishedPending)){
   var p=facades[id];var f=p.GetType().GetProperty("IsFinished")?.GetValue(p);
   if(!(f?.GetType().GetProperty("Value")?.GetValue(f) is bool done)||!done){finishedPending.Remove(id);continue;}
   if(FinishedHide(id)){Bottle(id,bottles[id],applied);finishedPending.Remove(id);}
   else if((bool)socketed.GetValue(p))finishedPending.Remove(id);
  }
 }
 static void Apply(long mask){usableColors=ColorMask(mask);foreach(var p in bottles)Bottle(p.Key,p.Value,mask);dirty.Clear();log("ESSENCE FILTER SUMMARY enabled="+filterEnabled+" colors="+usableColors+" hidden="+filterHidden.Count+" errors="+filterErrors);Toggle(slots,hiddenSlots,mask,true);applied=mask;CompletionChecks.Recheck();Audit(mask);log("COLOR LOCK APPLIED mask="+mask+" pack owned="+owned.Count+" hidden bottles="+hiddenBottles.Count+" hidden slots="+hiddenSlots.Count);}
 public static void Tick(){if(!ready)return;try{RefreshLicense();if(Time.realtimeSinceStartup<next)return;next=Time.realtimeSinceStartup+0.5f;long m=Mask();if(bundleMap!=null){var items=client.ColorItems();if(!ReferenceEquals(items,lastItems)){lastItems=items;int colors=CombinedColors();var fresh=BundleOwned();if(colors!=activeColors||m!=applied||!owned.SetEquals(fresh)){activeColors=colors;owned=fresh;Apply(m);}}}else if(packSize!=0){var fresh=PackOwned();if(!owned.SetEquals(fresh)){owned=fresh;Apply(m);}}else if(m!=applied)Apply(m);CompletionChecks.Recheck();RefreshFinished();if(dirty.Count!=0){var pending=new List<int>(dirty);dirty.Clear();foreach(int id in pending)Bottle(id,bottles[id],applied);log("ESSENCE FILTER UPDATE hidden="+filterHidden.Count+" errors="+filterErrors);}}catch(Exception e){ready=false;log("COLOR LOCK UPDATE ERROR "+e);}}
}
