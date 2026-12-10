using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Text.Json;

// Called only by the AP network loop after authoritative item replay.
internal sealed class NoteClient {
 internal const long Id=120099997;
 public sealed class Entry {
  public long location_id {get;set;} public int world {get;set;} public int recipient {get;set;}
  public string location {get;set;} public string item {get;set;}
 }
 public sealed class Ledger { public int Spent {get;set;} public int Cursor {get;set;} public List<Entry> Revealed {get;set;}=new(); }
 readonly Dictionary<long,DateTime> attempted=new();
 readonly HashSet<(int,long)> known=new();
 readonly string path; readonly Entry[] deck; readonly int player; readonly Action<string> log;
 Ledger ledger;
 internal NoteClient(string path,JsonElement sd,int player,Action<string> log){
  this.path=path;this.player=player;this.log=log;
  deck=sd.TryGetProperty("apfep_note_schema",out var schema)&&schema.GetInt32()==1&&sd.TryGetProperty("apfep_note_deck",out var d)?JsonSerializer.Deserialize<Entry[]>(d.GetRawText())??Array.Empty<Entry>():Array.Empty<Entry>();
  ledger=File.Exists(path)?JsonSerializer.Deserialize<Ledger>(File.ReadAllText(path))??throw new IOException("Invalid note ledger"):new Ledger();
  if(ledger.Spent<0||ledger.Cursor<0||ledger.Cursor>deck.Length||ledger.Revealed==null)throw new IOException("Invalid note ledger counters");
 }
 internal void ObserveHints(JsonElement hints){
  if(hints.ValueKind!=JsonValueKind.Array)return;
  foreach(var h in hints.EnumerateArray()){
   if(h.ValueKind!=JsonValueKind.Object || !h.TryGetProperty("finding_player",out var w) || !h.TryGetProperty("location",out var l))continue;
   if(w.TryGetInt32(out int world) && l.TryGetInt64(out long location) && known.Add((world,location)))
    if(ledger.Revealed.Any(e=>e.world==world && e.location_id==location))log("NOTE SERVER CONFIRMED world="+world+" location="+location);
  }
 }
 internal long[] PendingLocal(HashSet<long> checkedLocal){
  return ledger.Revealed.Where(e=>e.world==player && !checkedLocal.Contains(e.location_id) && !known.Contains((e.world,e.location_id)) && (!attempted.TryGetValue(e.location_id,out var last) || DateTime.UtcNow-last>=TimeSpan.FromSeconds(60))).Select(e=>e.location_id).Distinct().Take(16).ToArray();
 }
 internal void MarkAttempted(long[] ids){foreach(long id in ids)attempted[id]=DateTime.UtcNow;}
 internal void Accept(long[] items,HashSet<long> checkedLocal){
  int count=items.Count(x=>x==Id);
  if(count<ledger.Spent)throw new IOException("Note ledger ahead of item replay");
  if(count==ledger.Spent)return;
  var next=new Ledger{Spent=ledger.Spent,Cursor=ledger.Cursor,Revealed=new List<Entry>(ledger.Revealed)};
  var messages=new List<string>();bool de=NativeMenu.Language.Value=="de";
  while(next.Spent<count){
   Entry entry=null;
   while(next.Cursor<deck.Length){var e=deck[next.Cursor++];if(e.world==player&&checkedLocal.Contains(e.location_id))continue;if(known.Contains((e.world,e.location_id)))continue;if(next.Revealed.Any(r=>r.world==e.world&&r.location_id==e.location_id))continue;entry=e;break;}
   next.Spent++;
   if(entry==null){if(messages.Count==0 || !messages.Last().Contains(de?"Keine weiteren vorbereiteten Hinweise":"No more prepared hints"))messages.Add(de?"Notizzettel: Keine weiteren vorbereiteten Hinweise.":"Mysterious Note: No more prepared hints.");continue;}
   next.Revealed.Add(entry);
   messages.Add(de?$"Notizzettel: {entry.item} für Spieler {entry.recipient} – {entry.location} (Welt {entry.world})":$"Mysterious Note: {entry.item} for player {entry.recipient} – {entry.location} (world {entry.world})");
  }
  File.WriteAllText(path+".tmp",JsonSerializer.Serialize(next));File.Move(path+".tmp",path,true);ledger=next;
  foreach(var msg in messages){HotAir.Queue.Enqueue(msg);log("NOTE REVEALED "+msg);}
 }
}
