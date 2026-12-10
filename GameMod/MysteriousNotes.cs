using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Collections.Concurrent;
using System.Text.Json;
using System.Text.Json.Serialization;

internal sealed class MysteriousNotes {
    internal const long Id=120099997;
    internal static readonly ConcurrentQueue<string> Queue=new();
    public sealed class Hint {
        [JsonPropertyName("location_id")] public long LocationId {get;set;}
        [JsonPropertyName("location")] public string Location {get;set;}="";
        [JsonPropertyName("world")] public int World {get;set;}
        [JsonPropertyName("item")] public string Item {get;set;}="";
        [JsonPropertyName("recipient")] public int Recipient {get;set;}
    }
    public sealed class Ledger {
        public int Received {get;set;}
        public int Cursor {get;set;}
        public List<Hint> Revealed {get;set;}=new();
    }
    readonly string path;
    readonly Hint[] deck;
    readonly int player;
    readonly Dictionary<int,string> names;
    readonly Action<string> log;
    Ledger state;
    internal MysteriousNotes(string root,string key,JsonElement sd,JsonElement packet,int player,Action<string> log) {
        this.player=player;this.log=log;
        path=Path.Combine(root,"APFEP-notes-v1-"+key+".json");
        deck=sd.TryGetProperty("apfep_note_schema",out var schema) && schema.GetInt32()==1 && sd.TryGetProperty("apfep_note_deck",out var data)
            ? JsonSerializer.Deserialize<Hint[]>(data.GetRawText())??Array.Empty<Hint>() : Array.Empty<Hint>();
        names=new();
        if(packet.TryGetProperty("players",out var players))foreach(var p in players.EnumerateArray())
            if(p.GetProperty("team").GetInt32()==packet.GetProperty("team").GetInt32()) names[p.GetProperty("slot").GetInt32()]=p.GetProperty("alias").GetString();
        state=File.Exists(path)?JsonSerializer.Deserialize<Ledger>(File.ReadAllText(path))??throw new IOException("Invalid note ledger"):new Ledger();
        if(state.Cursor<0 || state.Cursor>deck.Length || state.Received<0 || state.Revealed==null)throw new IOException("Invalid note ledger counters");
    }
    string Name(int slot)=>names.TryGetValue(slot,out var n)?n:"Slot "+slot;
    string Format(Hint h,bool de)=>de ? $"{h.Item} für {Name(h.Recipient)}\n{h.Location} – Welt: {Name(h.World)}" : $"{h.Item} for {Name(h.Recipient)}\n{h.Location} – World: {Name(h.World)}";
    internal void Accept(long[] ordered,HashSet<long> checkedLocal) {
        int count=ordered.Count(x=>x==Id);
        if(count<=state.Received)return;
        var next=new Ledger{Received=state.Received,Cursor=state.Cursor,Revealed=new List<Hint>(state.Revealed)};
        var messages=new List<string>();
        bool de=NativeMenu.Language.Value=="de";
        var seen=next.Revealed.Select(h=>(h.World,h.LocationId)).ToHashSet();
        while(next.Received<count){
            next.Received++;
            Hint found=null;
            while(next.Cursor<deck.Length){
                var h=deck[next.Cursor++];
                if(h.World==player && checkedLocal.Contains(h.LocationId))continue;
                if(!seen.Add((h.World,h.LocationId)))continue;
                found=h;break;
            }
            if(found!=null){next.Revealed.Add(found);messages.Add(Format(found,de));}
            else messages.Add(de?"Keine weiteren vorbereiteten Hinweise verfügbar.":"No more prepared hints available.");
        }
        File.WriteAllText(path+".tmp",JsonSerializer.Serialize(next));File.Move(path+".tmp",path,true);
        state=next;
        foreach(var msg in messages){Queue.Enqueue(msg);log("MYSTERIOUS NOTE "+msg.Replace('\n',' '));}
    }
}
