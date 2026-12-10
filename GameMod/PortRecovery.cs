using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Security.Cryptography;
using System.Text;
using BepInEx;
internal static class PortRecovery {
 internal sealed class Rejected : IOException { internal Rejected(string message):base(message){} }
 internal sealed class Record { public string Endpoint {get;set;} public string Slot {get;set;} public string Raw {get;set;} public string Key {get;set;} }
 static string PathName=>Path.Combine(Paths.BepInExRootPath,"APFEP-port-recovery-v1.json");
 internal static Record Last()=>File.Exists(PathName)?JsonSerializer.Deserialize<Record>(File.ReadAllText(PathName)):null;
 internal static bool Changed(Uri uri)=>Last() is Record r && new Uri(r.Endpoint).Port!=uri.Port;
 internal static string ProfilePath(Uri uri,string slot)=>Path.Combine(Paths.BepInExRootPath,"APFEP-profile-v82c-"+Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(uri.AbsoluteUri+"|"+slot)))+".json");
 internal static string Select(Uri uri,string slot,string seed,int team,int player,int choice,JsonElement packet) {
  var raw=SessionIdentity.Create(uri,seed,team,player); var last=Last();
  if(last==null || !Changed(uri)) return last!=null && last.Endpoint==uri.AbsoluteUri && last.Slot==slot && last.Raw==raw?last.Key:raw;
  if(choice==1) { if(File.Exists(ProfilePath(uri,slot))) throw new Rejected("Existing target profile; refusing to overwrite. Select another room or recover explicitly."); return raw; }
  if(choice!=2 || last.Slot!=slot) throw new Rejected("Port change requires explicit compatible save selection");
  var oldUri=new Uri(last.Endpoint);
  if(SessionIdentity.Create(oldUri,seed,team,player)!=last.Raw) throw new Rejected("Seed/team/slot mismatch");
  using var profile=JsonDocument.Parse(File.ReadAllText(ProfilePath(oldUri,slot))); var p=profile.RootElement;
  if(p.GetProperty("Key").GetString()!=last.Key) throw new Rejected("Old profile mismatch");
  var sd=packet.GetProperty("slot_data");
  if(p.GetProperty("Mode").GetString()!=sd.GetProperty("start_mode").GetString() || p.GetProperty("Lock").GetBoolean()!=(sd.GetProperty("skill_purchase_lock").GetInt32()==1) || p.GetProperty("License").GetBoolean()!=(sd.GetProperty("potion_license").GetInt32()!=0) || p.GetProperty("LicenseStart").GetInt32()!=sd.GetProperty("starting_potion_limit").GetInt32() || p.GetProperty("LicenseSize").GetInt32()!=sd.GetProperty("potion_license_size").GetInt32() || p.GetProperty("LoopCapacity").GetInt32()!=(sd.TryGetProperty("separator_loop_max_capacity",out var lc)?lc.GetInt32():100)) throw new Rejected("Slot settings mismatch");
  var checkedIds=packet.GetProperty("checked_locations").EnumerateArray().Select(x=>x.GetInt64()).ToHashSet();
  var all=packet.GetProperty("missing_locations").EnumerateArray().Select(x=>x.GetInt64()).Concat(checkedIds).ToHashSet();
  if(!all.SetEquals(p.GetProperty("Allowed").EnumerateArray().Select(x=>x.GetInt64()))) throw new Rejected("Location set mismatch");
  var checks=JsonSerializer.Deserialize<long[]>(File.ReadAllText(Path.Combine(Paths.BepInExRootPath,"APFEP-v82-"+last.Key+".json")));
  if(checks==null) throw new Rejected("Old check cache missing");
  var required=checks.Select(x=>x+100000000L).Where(all.Contains).ToHashSet();
  var missing=required.Where(x=>!checkedIds.Contains(x)).ToArray();
  NativeMenu.Log("PORT RECOVERY CHECKS local="+checks.Length+" valid="+required.Count+" server="+checkedIds.Count+" missing="+missing.Length);
  if(missing.Length!=0) throw new Rejected("Old checks not confirmed by server: "+missing.Length);
  var target=ProfilePath(uri,slot);
  if(File.Exists(target)) File.Copy(target,target+".recovery-"+Guid.NewGuid().ToString("N")+".bak");
  File.Copy(ProfilePath(oldUri,slot),target+".tmp",true); File.Move(target+".tmp",target,true);
  return last.Key;
 }
 internal static void Commit(Uri uri,string slot,string raw,string key){var r=new Record{Endpoint=uri.AbsoluteUri,Slot=slot,Raw=raw,Key=key};File.WriteAllText(PathName+".tmp",JsonSerializer.Serialize(r));File.Move(PathName+".tmp",PathName,true);}
 internal static string Resolve(Uri uri,string slot,string raw){var r=Last();return r!=null && r.Endpoint==uri.AbsoluteUri && r.Slot==slot && r.Raw==raw?r.Key:raw;}
}
