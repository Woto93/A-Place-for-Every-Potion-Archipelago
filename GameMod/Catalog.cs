using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
using System.Text.Json;
using HarmonyLib;

public static class Catalog {
 public static string Root = "";
 static Action<string> log = _ => {};
 static bool skillsDone, potionsDone, slotsDone;
 static object Get(object obj,string name) => obj?.GetType().GetProperty(name, BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance)?.GetValue(obj);
 static object Call(object obj,string name) => obj.GetType().GetMethod(name,BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance,null,Type.EmptyTypes,null)?.Invoke(obj,null);
 static int Count(object list) {
   foreach(var t in new[]{list.GetType()}.Concat(list.GetType().GetInterfaces())) {
     foreach(var name in new[]{"Count","Length"}) { var p=t.GetProperty(name); if(p!=null) return Convert.ToInt32(p.GetValue(list)); }
   }
   throw new Exception("No count on "+list.GetType().FullName);
 }
 static object At(object list,int i) {
   foreach(var t in new[]{list.GetType()}.Concat(list.GetType().GetInterfaces())) {
     foreach(var p in t.GetProperties()) { var args=p.GetIndexParameters(); if(p.Name=="Item" && args.Length==1) { object index=Convert.ChangeType(i,args[0].ParameterType); return p.GetValue(list,new[]{index})!; } }
   }
   throw new Exception("No indexer on "+list.GetType().FullName);
 }
 static List<Dictionary<string,object>> Rows(object list,string[] fields) {
   int count=Count(list); if(count<1 || count>100000) throw new Exception("Unexpected count "+count);
   var rows=new List<Dictionary<string,object>>();
   for(int i=0;i<count;i++) { var entry=At(list,i); var row=new Dictionary<string,object>();
     foreach(var field in fields) { var v=Get(entry,field); if(v==null) throw new Exception("Missing "+field+" at "+i); row[field]=v is int || v is bool || v is string ? v : v.ToString(); }
     rows.Add(row);
   } return rows;
 }
 static void Save(string name,object data) { var path=Path.Combine(Root,name); File.WriteAllText(path+".tmp",JsonSerializer.Serialize(data,new JsonSerializerOptions{WriteIndented=true})); File.Move(path+".tmp",path,true); log("CATALOG EXPORTED "+name); }
 public static void Install(Harmony h,Action<string> writer) { log=writer;
   Patch(h,"CodeBase.Components.Lab.LabPotionsPopulator","Populate",nameof(Potions),true);
   Patch(h,"CodeBase.Services.DataMediatorService.SkillsDataMediator","OwnedSkills_OnChanged",nameof(Skills),false);
   Patch(h,"CodeBase.Services.DataMediatorService.SkillsDataMediator","get_TotalCount",nameof(Skills),false);
   Patch(h,"CodeBase.Services.DataMediatorService.SkillsDataMediator","get_OwnedCount",nameof(Skills),false);
 }
 static void Patch(Harmony h,string type,string method,string patch,bool prefix) { try { var t=Assembly.Load("CodeBase").GetType(type,true)!; var m=AccessTools.Method(t,method) ?? throw new MissingMethodException(type,method); var hm=new HarmonyMethod(typeof(Catalog).GetMethod(patch)!); if(prefix) h.Patch(m,prefix:hm); else h.Patch(m,postfix:hm); log("CATALOG PATCH OK "+method); } catch(Exception e) { log("CATALOG PATCH ERROR "+method+" "+e); } }
 public static void Skills(object __instance) { if(skillsDone)return; try { var cfg=Get(__instance,"_skillTreeConfig") ?? throw new Exception("No skill config"); var rows=Rows(Get(cfg,"Nodes") ?? throw new Exception("No nodes"),new[]{"Id","Lane","Requires","Cost","OldSaveCost","Switchable","SwitchedWith","BandTerm","EffectTerm","DescriptionTerm"}); Save("APFEP-Skills.json",new {count=rows.Count,entries=rows}); skillsDone=true; } catch(Exception e) { log("CATALOG SKILLS ERROR "+e); } }
 public static void Potions(object __instance) { if(potionsDone && slotsDone)return;
   if(!potionsDone) try { var persistence=Get(__instance,"_potionsPersistence") ?? throw new Exception("No persistence"); var cfg=Get(persistence,"ActiveManifest") ?? throw new Exception("No active manifest config"); var list=Get(cfg,"_entries") ?? throw new Exception("No potion entries array"); log("CATALOG POTIONS TYPE "+list.GetType().FullName); var rows=Rows(list,new[]{"Uid","LabelFamily","LabelSectionIndex","CohortIndex","Kind"}); Save("APFEP-Potions.json",new {count=rows.Count,entries=rows}); potionsDone=true; } catch(Exception e) { log("CATALOG POTIONS ERROR "+e); }
   if(!slotsDone) try { var persistence=Get(__instance,"_potionsPersistence") ?? throw new Exception("No persistence"); var cfg=Get(persistence,"_slotManifest"); if(cfg==null) { var t=Assembly.Load("CodeBase").GetType("CodeBase.Services.PotionsPersistenceService.PotionsPersistence",true)!; var cast=persistence.GetType().GetMethod("TryCast",Type.EmptyTypes); if(cast!=null && cast.IsGenericMethodDefinition) persistence=cast.MakeGenericMethod(t).Invoke(persistence,null) ?? persistence; cfg=Get(persistence,"_slotManifest"); } var rows=Rows(Get(cfg,"_entries") ?? throw new Exception("No slot manifest array"),new[]{"Uid","Family","SectionIndex"}); Save("APFEP-Slots.json",new {count=rows.Count,entries=rows}); slotsDone=true; } catch(Exception e) { log("CATALOG SLOTS ERROR "+e); }
 }
}
