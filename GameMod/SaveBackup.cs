using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using System.Text.Json;
using System.Collections.Generic;
internal static class SaveBackup {
 static readonly object gate=new(); static string directory;
 public static void Bind(string path) { lock(gate) directory=path; }
 public static (string hash,string payload)? Snapshot() {
  string dir; lock(gate) dir=directory;
  if(dir==null || !Directory.Exists(dir)) return null;
  var files=Directory.GetFiles(dir,"*",SearchOption.AllDirectories).Where(p=> { var n=Path.GetFileName(p); return n=="PlayerProgress" || n=="GlobalProgress" || (n.StartsWith("PotionsPersistentData_") && int.TryParse(n.Substring("PotionsPersistentData_".Length),out _)); }).OrderBy(p=>p,StringComparer.Ordinal).ToArray();
  if(!files.Any(p=>Path.GetFileName(p)=="PlayerProgress")) return null;
  var data=new SortedDictionary<string,string>(StringComparer.Ordinal); long total=0;
  foreach(var p in files) { var b=File.ReadAllBytes(p); total+=b.Length; if(total>32*1024*1024) throw new IOException("Save exceeds test size limit"); data.Add(Path.GetRelativePath(dir,p).Replace('\\','/'),Convert.ToBase64String(b)); }
  var raw=JsonSerializer.SerializeToUtf8Bytes(data); var hash=Convert.ToHexString(SHA256.HashData(raw));
  using var ms=new MemoryStream(); using(var gz=new GZipStream(ms,CompressionLevel.Optimal,true)) gz.Write(raw,0,raw.Length);
  var payload=Convert.ToBase64String(ms.ToArray()); if(payload.Length>512*1024) throw new IOException("Compressed save exceeds 512 KiB test limit"); return (hash,payload);
 }
}
