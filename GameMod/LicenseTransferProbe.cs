using System;
using System.Reflection;
using HarmonyLib;

// Observation only: never cancel a native transfer whose debit order is unknown.
internal static class LicenseTransferProbe {
    static ApClient client;
    static Action<string> log;
    static object Read(object o,string name) => o?.GetType().GetProperty(name,BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic)?.GetValue(o);
    static string Describe(object o) {
        if(o==null)return "null";
        return o.GetType().Name+" uid="+Read(o,"Uid")+" count="+Read(Read(o,"Contents"),"Count")+" incoming="+Read(o,"IncomingPours")+" receiving="+Read(o,"IsReceiving")+" finished="+Read(Read(o,"IsFinished"),"Value");
    }
    public static void Install(Harmony h,ApClient c,Action<string> logger) {
        client=c;log=logger;
        var t=Assembly.Load("CodeBase").GetType("CodeBase.Components.Potions.PotionFacade",true);
        foreach(string name in new[]{"PourOutInto","ReceivePour","BeginDrawFrom","OnReceiveFinished","FinishTransfersInstantly","CutPour"}) {
            try {
                var m=AccessTools.Method(t,name);
                if(m==null)throw new MissingMethodException(t.FullName,name);
                h.Patch(m,prefix:new HarmonyMethod(typeof(LicenseTransferProbe).GetMethod(nameof(Before))),postfix:new HarmonyMethod(typeof(LicenseTransferProbe).GetMethod(nameof(After))));
                log("LICENSE PROBE INSTALLED "+name);
            }catch(Exception e){log("LICENSE PROBE INSTALL ERROR "+name+" "+e.Message);}
        }
    }
    public static void Before(object __instance,MethodBase __originalMethod,object[] __args,out bool __state) {
        __state=false;
        try {
            if(!client.LicenseEnabled || client.LicenseRemaining()>2)return;
            __state=true;
            string args="";foreach(var a in __args)args+=" ["+(a==null?"null":a.GetType().IsPrimitive||a.GetType().IsEnum?a.ToString():Describe(a))+"]";
            log("LICENSE TRANSFER BEFORE "+__originalMethod.Name+" "+Describe(__instance)+args+" "+client.LicenseStatus());
        }catch(Exception e){log("LICENSE PROBE ERROR "+e.Message);}
    }
    public static void After(object __instance,MethodBase __originalMethod,bool __state) {
        if(!__state)return;
        try{log("LICENSE TRANSFER AFTER "+__originalMethod.Name+" "+Describe(__instance)+" "+client.LicenseStatus());}catch(Exception e){log("LICENSE PROBE ERROR "+e.Message);}
    }
}
