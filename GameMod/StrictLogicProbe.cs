using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
using System.Text.Json;
using HarmonyLib;

// Diagnostic only: no item grants, save edits or check submissions.
internal static class StrictLogicProbe {
 static string root; static Action<string> log; static bool xpDone, xpBusy, skillsDone; static int attempts; static DateTime next;
 static readonly Dictionary<int,object> rows=new();
 static object Read(object o,string n){if(o==null)return null;var t=o.GetType();var flags=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;return t.GetProperty(n,flags)?.GetValue(o)??t.GetField(n,flags)?.GetValue(o);}
 static object Fields(object o,string[] names){var d=new Dictionary<string,object>();foreach(var n in names){try{d[n]=Snapshot(Read(o,n));}catch(Exception e){d[n]="ERROR: "+e.GetBaseException().Message;}}return d;}
 static object Snapshot(object o,int depth=0) {
  if(o==null)return null; var t=o.GetType();
  if(t.IsPrimitive || o is string || o is decimal)return o;
  if(t.IsEnum)return o.ToString();
  if(depth>=3)return o.ToString();
  var count=t.GetProperty("Length")??t.GetProperty("Count"); var item=t.GetProperty("Item",new[]{typeof(int)});
  if(count!=null && item!=null){int n=Convert.ToInt32(count.GetValue(o)); if(n>=0 && n<=512){var a=new List<object>();for(int i=0;i<n;i++)a.Add(Snapshot(item.GetValue(o,new object[]{i}),depth+1));return a;}}
  var d=new Dictionary<string,object>();
  foreach(var p in t.GetProperties(BindingFlags.Instance|BindingFlags.Public|BindingFlags.DeclaredOnly)) {
   if(p.GetIndexParameters().Length!=0 || p.Name=="Pointer" || p.Name=="ObjectClass")continue;
   try {d[p.Name]=Snapshot(p.GetValue(o),depth+1);}catch(Exception e){d[p.Name]="ERROR: "+e.GetBaseException().Message;}
  } return d;
 }
 static void Save(string name,object value){Directory.CreateDirectory(root);var p=Path.Combine(root,name);File.WriteAllText(p+".tmp",JsonSerializer.Serialize(value,new JsonSerializerOptions{WriteIndented=true}));File.Move(p+".tmp",p,true);log("STRICT PROBE EXPORTED "+name);}
 public static void Install(Harmony h,string path,Action<string> writer){root=path;log=writer;var a=Assembly.Load("CodeBase");
  void Hook(string type,string method,string hook,bool prefix=false){try{var m=AccessTools.Method(a.GetType(type,true),method)??throw new MissingMethodException(method);var hm=new HarmonyMethod(typeof(StrictLogicProbe).GetMethod(hook));if(prefix)h.Patch(m,prefix:hm);else h.Patch(m,postfix:hm);log("STRICT PROBE PATCH OK "+method);}catch(Exception e){log("STRICT PROBE PATCH ERROR "+e.Message);}}
  Hook("CodeBase.Components.Lab.LabPotionsPopulator","Populate",nameof(Begin),true);
  Hook("CodeBase.Components.Lab.LabPotionsPopulator","TrySpawn",nameof(Spawn),true);
  Hook("CodeBase.Components.Lab.LabPotionsPopulator","Report",nameof(Report));
  Hook("CodeBase.Components.Lab.LabPotionsPopulator","Report",nameof(Recipes));
  Hook("CodeBase.Services.ConfigsService.ExperienceConfig","GetSkillPointsEarned",nameof(Xp));
 }
 public static void Begin(){rows.Clear();}
 public static void Spawn(object __0){try{int id=Convert.ToInt32(Read(__0,"Uid"));if(!rows.ContainsKey(id))rows[id]=Snapshot(__0);}catch(Exception e){log("STRICT PROBE ENTRY ERROR "+e.GetBaseException().Message);}}
 public static void Report(){try{Save("Manifest.json",new {count=rows.Count,entries=rows});}catch(Exception e){log("STRICT PROBE EXPORT ERROR "+e.Message);}}
 public static void Sample(object mediator){if(root==null||DateTime.UtcNow<next)return;next=DateTime.UtcNow.AddSeconds(5);try{Xp(Read(mediator,"_experienceConfig"));}catch(Exception e){log("STRICT PROBE SAMPLE XP ERROR "+e.GetBaseException().Message);}
  if(skillsDone)return;try{var cfg=Read(mediator,"_skillTreeConfig");if(cfg==null)return;var nodes=Read(cfg,"Nodes");if(nodes==null)return;var t=nodes.GetType();var count=t.GetProperty("Count")??t.GetProperty("Length");var item=t.GetProperty("Item",new[]{typeof(int)});if(count==null||item==null)throw new Exception("Skill node collection unavailable");int n=Convert.ToInt32(count.GetValue(nodes));if(n<1||n>512)throw new Exception("Unexpected skill count");var list=new List<object>();for(int i=0;i<n;i++)list.Add(Fields(item.GetValue(nodes,new object[]{i}),new[]{"Id","Lane","Requires","Cost","OldSaveCost","Switchable","SwitchedWith","BandTerm","EffectTerm","DescriptionTerm"}));Save("Skills.json",new {count=n,entries=list});skillsDone=true;}catch(Exception e){log("STRICT PROBE SKILLS ERROR "+e.GetBaseException().Message);}}
 public static void Recipes(object __instance){try{var method=AccessTools.Method(__instance.GetType(),"TryGetSlot");var slots=new Dictionary<int,object>();for(int f=1;f<=13;f++)for(int s=1;s<=4;s++)for(int n=1;n<=80;n++){int id=10000000+f*100000+s*10000+n;var args=new object[]{id,null};if((bool)method.Invoke(__instance,args)&&args[1]!=null)slots[id]=Fields(args[1],new[]{"Uid","Family","SectionIndex","Index","EndState","Units","Capacity","IsCorrectlyFilled","_facade","_config"});}Save("Recipes.json",new {verifiedRecipes=false,note="Slot observations only; target requirements require verification",count=slots.Count,entries=slots});}catch(Exception e){log("STRICT PROBE RECIPES ERROR "+e.GetBaseException().Message);}
  try{var a=Assembly.Load("CodeBase");var types=a.GetTypes().Where(t=>new[]{"SlotFacade","SlotManifestEntry","PotionFacade","PotionManifestEntry","PotionConfigResolver","ExperienceConfig","SkillTreeConfig","EssenceSeparatorConfig","VatConfig","PotionsConfig","LiquidContents"}.Contains(t.Name));var schema=types.Select(t=>new {type=t.FullName,properties=t.GetProperties(BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance|BindingFlags.DeclaredOnly).Select(p=>p.Name+": "+p.PropertyType.FullName).ToArray(),methods=t.GetMethods(BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance|BindingFlags.Static|BindingFlags.DeclaredOnly).Where(m=>!m.IsSpecialName).Select(m=>m.ToString()).ToArray()}).ToArray();Save("Mechanics.json",new {note="API signatures, not verified gameplay rules",types=schema});}catch(Exception e){log("STRICT PROBE MECHANICS ERROR "+e.GetBaseException().Message);}}
 static object XpConfig(object o){var d=new Dictionary<string,object>();foreach(var n in new[]{"FinishReward","ShelveReward","FlipReward","FlipOnNeckReward","SectionReward","ShelfTierReward","StartingExperience","MaxLevelExperience","_levelCosts","_firstPointCost","_tailCost"}){try{d[n]=Snapshot(Read(o,n));}catch(Exception e){d[n]="ERROR: "+e.GetBaseException().Message;}}return d;}
 public static void Xp(object __instance){if(root==null||xpDone||xpBusy||__instance==null||attempts>=5)return; attempts++;xpBusy=true;try{
  var m=__instance.GetType().GetMethod("GetSkillPointsEarned",new[]{typeof(int)});int max=Convert.ToInt32(Read(__instance,"MaxSkillPoints"));if(max<1||max>256)throw new Exception("Unexpected max skill points");
  int Earn(int x)=>Convert.ToInt32(m.Invoke(__instance,new object[]{x}));
  int hi=Convert.ToInt32(Read(__instance,"MaxLevelExperience"));if(hi<0||Earn(hi)<max)throw new Exception("Invalid XP upper bound");
  var thresholds=new List<int>();for(int p=1;p<=max;p++){int lo=0,r=hi;while(lo<r){int mid=lo+(r-lo)/2;if(Earn(mid)>=p)r=mid;else lo=mid+1;}thresholds.Add(lo);}
  Save("Experience.json",new {max,thresholds,config=XpConfig(__instance)});xpDone=true;
 }catch(Exception e){log("STRICT PROBE XP ERROR "+e.GetBaseException().Message);}finally{xpBusy=false;}}
}
