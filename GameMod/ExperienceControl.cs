using System;
using System.Reflection;
using System.Collections.Generic;
using HarmonyLib;

// Installed only for AP All Skills; never modify native config fields or saved XP.
internal static class ExperienceControl {
 static Action<string> log = _=>{};
 static readonly HashSet<string> reported = new();
 static bool Active => SaveModeTest.Active && SaveModeTest.Mode == "new_game_plus";
 public static void Install(Harmony h, Action<string> writer) {
  log=writer;
  var a=Assembly.Load("CodeBase");
  int ok=0, total=0;
  void Patch(string type, string[] names, string hook) {
   foreach(var name in names) {
    total++;
    try {
     var t=a.GetType("CodeBase."+type,true);
     var m=AccessTools.Method(t,name) ?? throw new MissingMethodException(type,name);
     h.Patch(m,prefix:new HarmonyMethod(typeof(ExperienceControl).GetMethod(hook)));
     ok++; log("XP CONTROL PATCH OK "+type+"::"+name);
    } catch(Exception e) { log("XP CONTROL PATCH ERROR "+type+"::"+name+" "+e.GetBaseException().Message); }
   }
  }
  Patch("Components.Hero.HeroExperienceGranter",new[]{"GrantForFinish","GrantForShelve","GrantForShelveInPlace","GrantForFlip","Bank","PayForFinish","PayForShelve","PayForFlip","Fly"},nameof(Block));
  Patch("Components.Shelves.ShelfExperienceGranter",new[]{"Pay","ClaimSilently"},nameof(Block));
  Patch("Components.Sections.SectionExperienceGranter",new[]{"Pay","ClaimSilently"},nameof(Block));
  Patch("Components.UI.LevelUpWindowOpener",new[]{"Announce"},nameof(Block));
  Patch("Services.GameStateMachineService.LoadLevelState",new[]{"ReleaseWithheldExperience"},nameof(Block));
  log("XP CONTROL PATCH SUMMARY "+ok+"/"+total);
 }
 public static bool Block(MethodBase __originalMethod) {
  if(!Active) return true;
  var name=__originalMethod.DeclaringType.Name+"::"+__originalMethod.Name;
  if(reported.Add(name)) log("XP CONTROL BLOCKED "+name);
  return false;
 }
}
