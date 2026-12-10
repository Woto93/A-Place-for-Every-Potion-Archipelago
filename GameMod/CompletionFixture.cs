using System;
using System.IO;
using System.Text.Json;
using BepInEx;
using HarmonyLib;
internal static class CompletionFixture {
 static object pop; static ApClient client; static Action<string> log; static bool pending; static int index; internal static bool Preparing {get;private set;}
 static string Marker(string key)=>Path.Combine(Paths.BepInExRootPath,"APFEP-completion-fixture-"+key+".txt");
 internal static void Store(string key,JsonElement sd){if(sd.TryGetProperty("completion_fixture",out var v)&&v.GetInt32()==1){if(!File.Exists(Marker(key)))File.WriteAllText(Marker(key),"pending");}}
 static object Read(object o,string n)=>o?.GetType().GetProperty(n)?.GetValue(o);
 static object NativeList(object list,Type target){
  if(target.IsInstanceOfType(list))return list;
  // IL2CPP interface wrappers are not necessarily CLR interfaces of the list wrapper.
  var cast=typeof(Il2CppInterop.Runtime.InteropTypes.Il2CppObjectBase).GetMethod("TryCast",Type.EmptyTypes);
  if(cast==null||!cast.IsGenericMethodDefinition)throw new Exception("Native TryCast unavailable");
  var result=cast.MakeGenericMethod(target).Invoke(list,null);
  if(result==null||!target.IsInstanceOfType(result))throw new Exception("Native list interface cast failed: "+target);
  return result;
 }
 static object Get(string method,int uid){var args=new object[]{uid,null};if(!(bool)AccessTools.Method(pop.GetType(),method).Invoke(pop,args)||args[1]==null)throw new Exception("Missing "+uid);return args[1];}
 internal static void Bind(object p,ApClient c,Action<string> writer){pending=false;pop=p;client=c;log=writer;index=0;
  if(!SaveModeTest.Active||SaveModeTest.Mode!="new_game_plus"||NativeMenu.Slot.Value!="PotionTest"||NativeMenu.Port.Value!="38291"||(NativeMenu.Host.Value!="127.0.0.1"&&NativeMenu.Host.Value!="localhost"))return;
  var marker=Marker(SaveModeTest.Key);pending=false;if(pending)log("COMPLETION FIXTURE pending");}
 internal static void Tick(){if(!pending||client.SaveKey()!=SaveModeTest.Key)return;try{
  if(index==0){for(int s=1;s<=4;s++)for(int n=1;n<=80;n++){int uid=1000000+s*100000+n;if(!ColorUnlock.CompletionAllowed(uid))return;var slot=Get("TryGetSlot",10100000+s*10000+n);if(Read(slot,"IsOccupied") is bool occupied&&occupied)throw new Exception("Fixture requires empty slots");}File.WriteAllText(Marker(SaveModeTest.Key),"started");}
  Preparing=true;
  for(int batch=0;batch<16&&index<320;batch++,index++){
   int s=index/80+1,n=index%80+1,uid=1000000+s*100000+n;var potion=Get("TryGetPotion",uid);var slot=Get("TryGetSlot",10100000+s*10000+n);
   var contents=Read(potion,"Contents");var family=Read(potion,"Family");int cap=(int)Read(contents,"Capacity");if(cap<1||cap>100)throw new Exception("Unexpected capacity "+cap);
   var list=Activator.CreateInstance(Read(contents,"_units").GetType());var add=AccessTools.Method(list.GetType(),"Add");for(int i=0;i<cap;i++)add.Invoke(list,new[]{family});
   var setter=AccessTools.Method(potion.GetType(),"SetLiquidContents");
   var native=NativeList(list,setter.GetParameters()[0].ParameterType);
   setter.Invoke(potion,new[]{native});
   if(!(Read(contents,"Count") is int count&&count==cap)||!(Read(contents,"IsUniform") is bool uniform&&uniform)||!Equals(Read(contents,"TopFamily"),family))throw new Exception("Liquid verification failed "+uid);
   if(index==0)log("COMPLETION FIXTURE native list accepted uid="+uid+" units="+count);
   if(!(Read(Read(potion,"IsFinished"),"Value") is bool finished&&finished))throw new Exception("Potion not finished "+uid);
   ColorUnlock.Changed(potion);
   if(index<319){AccessTools.Method(slot.GetType(),"PlacePotion").Invoke(slot,new object[]{potion,true});if(!(Read(slot,"IsCorrectlyFilled") is bool correct&&correct))throw new Exception("Slot not correct "+uid);}
  }
  if(index==320){int total=0;for(int s=1;s<=4;s++){int section=0;for(int n=1;n<=80;n++){var slot=Get("TryGetSlot",10100000+s*10000+n);if(Read(slot,"IsCorrectlyFilled") is bool correct&&correct)section++;}log("COMPLETION FIXTURE AUDIT section="+s+" filled="+section);if(section!=(s==4?79:80))throw new Exception("Unexpected section occupancy "+s+": "+section);total+=section;}if(total!=319)throw new Exception("Unexpected shelf occupancy "+total);Preparing=false;CompletionChecks.Initialize(pop,client,log);File.WriteAllText(Marker(SaveModeTest.Key),"done");pending=false;log("COMPLETION FIXTURE READY 319/320 final uid=1400080");}
 }catch(Exception e){pending=false;log("COMPLETION FIXTURE ERROR index="+index+" "+e);}finally{Preparing=false;}}
}
