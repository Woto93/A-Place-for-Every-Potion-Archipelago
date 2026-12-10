using System;
using System.Linq;
// Entitlements from verified item history; native adapters are experimental.
public static class ProgressiveQoL {
 public const long ShelveUpgrade=120000208, CollectUpgrade=120000209, SprintUpgrade=120000213;
 static Func<long[]> source=()=>Array.Empty<long>();
 static Func<long[]> vanilla=()=>Array.Empty<long>();
 public static void Bind(Func<long[]> items, Func<long[]> nativeSkills){source=items;vanilla=nativeSkills;}
 public static int ShelveLevel { get {var a=source();return (a.Contains(120000034L)||vanilla().Contains(120000034L))?1+Math.Min(5,a.Count(x=>x==ShelveUpgrade)):0;} }
 public static int CollectLevel => Math.Min(3,source().Count(x=>x==CollectUpgrade));
 public static int SprintLevel { get {var a=source();return (a.Contains(120000001L)||vanilla().Contains(120000001L))?Math.Min(5,a.Count(x=>x==SprintUpgrade)):0;} }
 public static int ShelveCooldown => new[]{0,0,60,45,30,15,5}[ShelveLevel];
 public static int CollectCooldown => new[]{0,30,15,5}[CollectLevel];
 public static float SprintMultiplier => 1f+SprintLevel*0.1f;
}
