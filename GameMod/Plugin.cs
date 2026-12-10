using System;
using System.IO;
using System.Reflection;
using BepInEx;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;

[BepInPlugin("apfep.archipelago.diagnostics", "APFEP Archipelago", "1.0.0")]
public sealed class Plugin : BasePlugin
{
    static ApClient client;
    static string output = "";
    static bool verbose;
    static readonly object Gate = new();
    public override void Load()
    {
        output = Path.Combine(Paths.BepInExRootPath, "APFEP-Events-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff")+".txt");
        verbose=Config.Bind("Development","VerboseDiagnostics",false).Value;
        Write("SESSION START 1.0.0 RC1");
        SessionLogs.Start(output, Write);
        var harmony = new Harmony("apfep.archipelago.menu.calibration");
        SaveModeTest.Install(harmony, Write);
        MenuProbe.Install(harmony, Write);
        try { NativeMenu.Install(harmony, Config, Write); } catch(Exception e) { Write("NATIVE MENU INSTALL ERROR " + e); }
        if(verbose) SaveProbe.Install(harmony, Write);
        if(verbose) SafeReferenceProbe.Install(harmony, Write);
        if(SaveModeTest.Active) {
            NativeStartProbe.Install(harmony,Write);
            if(verbose) PotionLockProbe.Install(harmony,Write);
            if(SaveModeTest.Mode=="new_game_plus") ExperienceControl.Install(harmony,Write);
            {
                Config.Bind("Archipelago","Enabled",false).Value=true;
                Config.Bind("Archipelago","ExperimentalSkillGrant",false).Value=true;
                Config.Bind("Archipelago","ServerBackup",true).Value=false;
                Config.Bind("Archipelago","Server","ws://localhost:38281").Value=new UriBuilder(NativeMenu.Secure.Value?"wss":"ws",NativeMenu.Host.Value,int.Parse(NativeMenu.Port.Value)).Uri.AbsoluteUri;
                Config.Bind("Archipelago","Slot","PotionTest").Value=NativeMenu.Slot.Value;
                Config.Bind("Archipelago","Password","");
                client=new ApClient(Config,Paths.BepInExRootPath,Write); client.Expect(SaveModeTest.Key); client.LoadOffline();
                ProgressiveQoL.Bind(client.ColorItems, SaveModeTest.Mode=="new_game_plus" ? new Func<long[]>(client.AllSkills) : new Func<long[]>(client.SkillItems));
                ColorUnlock.Install(harmony,client,Write); BeakerUnlock.Install(harmony,client,Write);
                SkillPointProbe.Install(harmony,Write,()=>SaveModeTest.Lock || SaveModeTest.Mode=="new_game_plus",client.ObserveSkillPoints);
                SkillGrant.Install(harmony,SaveModeTest.Mode=="new_game_plus" ? new Func<long[]>(client.AllSkills) : new Func<long[]>(client.SkillItems),Write);
                if(Config.Bind("Development","QoLNativeProbe",false).Value) { try { QoLNativeProbe.Dump(Write); } catch(Exception e) { Write("QOL API ERROR "+e); } }
                var a=Assembly.Load("CodeBase");
                harmony.Patch(AccessTools.Method(a.GetType("CodeBase.Components.Lab.LabShelvedPotionCounter"),"Slot_CorrectFillChanged"),postfix:new HarmonyMethod(typeof(Plugin).GetMethod(nameof(Slot))));
                harmony.Patch(AccessTools.Method(a.GetType("CodeBase.Services.DataMediatorService.SkillsDataMediator"),"OwnedSkills_OnChanged"),postfix:new HarmonyMethod(typeof(Plugin).GetMethod(nameof(Skill))));
                try {
                    var pop=a.GetType("CodeBase.Components.Lab.LabPotionsPopulator",true);
                    harmony.Patch(AccessTools.Method(pop,"Populate"),prefix:new HarmonyMethod(typeof(Plugin).GetMethod(nameof(MixBegin))));
                    harmony.Patch(AccessTools.Method(pop,"Report",new[]{typeof(int),typeof(int),typeof(int),typeof(int)}),postfix:new HarmonyMethod(typeof(Plugin).GetMethod(nameof(MixReady))));
                    harmony.Patch(AccessTools.Method(a.GetType("CodeBase.Components.Potions.PotionFinishReporter",true),"Repainter_IsFinishedChanged"),postfix:new HarmonyMethod(typeof(Plugin).GetMethod(nameof(Potion))));
                    Write("MIXING CHECK PATCH OK");
                } catch(Exception e) { Write("MIXING CHECK PATCH ERROR "+e); }
                try { HotAirView.LicenseStatus=client.LicenseStatus; HotAir.Install(); } catch(Exception e) { Write("HOT AIR UI ERROR "+e.Message); }
                try { Traps.Install(harmony,Write,Config.Bind("Development","TrapTestMenu",false).Value); } catch(Exception e) { Write("TRAP INSTALL ERROR "+e); }
                try { QoLControls.Install(Config, Write, harmony); } catch(Exception e) { Write("QOL CONTROLS INSTALL ERROR "+e); }
                if(Config.Bind("Development","LicenseTransferProbe",false).Value) LicenseTransferProbe.Install(harmony,client,Write);
                client.Start(); Write("GAMEPLAY TEST ACTIVE "+SaveModeTest.Mode);
            }
        }
    }

    static void Write(string text) { if(!verbose && (text.StartsWith("SLOT ") && !text.StartsWith("SLOT ERROR") || text.StartsWith("BUNDLE AUDIT ") || text.StartsWith("ESSENCE CATALOG uid="))) return; try { lock(Gate) File.AppendAllText(output, DateTime.UtcNow.ToString("O") + " " + text + Environment.NewLine); } catch { } }
    static object Read(object o, string name) => o?.GetType().GetProperty(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)?.GetValue(o);
    public static void Slot(object __instance, object __0, bool __1) { try { Write($"SLOT uid={Read(__0,"Uid")} index={Read(__0,"Index")} correct={__1} potion={Read(Read(__0,"Potion"),"Uid")}"); CompletionChecks.Changed(__0,__1); if (SaveModeTest.Active && __1 && long.TryParse(Read(Read(__0,"Potion"),"Uid")?.ToString(), out long id) && id > 0) { if(mixReady)client?.ObserveMixed(id); client?.Observe(id); } } catch(Exception e) { Write("SLOT ERROR " + e.Message); } }
    static bool mixReady;
    static readonly System.Collections.Generic.HashSet<long> unfinished = new();
    public static void MixBegin(){CompletionChecks.Begin();mixReady=false;unfinished.Clear();}
    public static void MixReady(object __instance){CompletionChecks.Initialize(__instance,client,Write); try {
        var method=AccessTools.Method(__instance.GetType(),"TryGetPotion");
        for(int f=1;f<=13;f++)for(int s=1;s<=4;s++)for(int i=1;i<=80;i++){
            int id=f*1000000+s*100000+i;var args=new object[]{id,null};
            if((bool)method.Invoke(__instance,args) && Read(Read(args[1],"IsFinished"),"Value") is bool done && !done)unfinished.Add(id);
        }
        mixReady=true;Write("MIXING CHECK READY unfinished="+unfinished.Count);
    }catch(Exception e){Write("MIXING CHECK BASELINE ERROR "+e);}}
    public static void Potion(object __instance, bool __0) { try {
        if(!mixReady || !long.TryParse(Read(Read(__instance,"_facade"),"Uid")?.ToString(),out long id))return;
        if(!__0){unfinished.Add(id);return;}
        ColorUnlock.Changed(Read(__instance,"_facade"));
        if(unfinished.Remove(id)){Write("POTION MIXED uid="+id);client?.ObserveMixed(id);}
    } catch(Exception e) { Write("POTION ERROR " + e.Message); } }
    public static void Complete(object __instance) { try { var f=Read(__instance,"_facade"); Write($"COMPLETE type={__instance.GetType().Name} uid={Read(f,"Uid")} family={Read(f,"Family")} section={Read(f,"SectionIndex")}"); } catch(Exception e) { Write("COMPLETE ERROR " + e.Message); } }
    public static void Skill(object __0) { try { SkillGrant.MarkDirty(); Write("SKILL changed=" + __0); } catch(Exception e) { Write("SKILL ERROR " + e.Message); } }
}
