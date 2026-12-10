using System;
using System.Reflection;
using System.Linq;
internal static class QoLNativeProbe {
 internal static void Dump(Action<string> log) {
  var a=Assembly.Load("CodeBase");
  foreach(var t in a.GetTypes().Where(t=>t.FullName!=null && (t.Name.Contains("Shelv") || t.Name.Contains("PotionPicker") || t.Name.Contains("Apron") || t.Name.Contains("PotionFacade") || t.Name.Contains("Hand")))) {
   const BindingFlags flags=BindingFlags.Instance|BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.DeclaredOnly;
   log("QOL API TYPE "+t.FullName);
   foreach(var m in t.GetMethods(flags)) log("QOL API METHOD "+t.FullName+" :: "+m);
   foreach(var p in t.GetProperties(flags)) log("QOL API PROPERTY "+t.FullName+" :: "+p);
   foreach(var f in t.GetFields(flags)) log("QOL API FIELD "+t.FullName+" :: "+f);
  }
 }
}
