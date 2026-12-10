using System;
using System.IO;
using System.Linq;
using System.IO.Compression;
using BepInEx;
internal static class LocalBackup {
 internal static void Create(string source,string key,Action<string> log){
  var root=Path.Combine(Paths.BepInExRootPath,"APFEP-local-saves",key);
  Directory.CreateDirectory(root);
  var dest=Path.Combine(root,DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff")+".zip");
  var tmp=dest+".tmp";
  try {
   using(var zip=ZipFile.Open(tmp,ZipArchiveMode.Create)){
    if(Directory.Exists(source)) foreach(var f in Directory.GetFiles(source,"*",SearchOption.AllDirectories)) zip.CreateEntryFromFile(f,"native/"+Path.GetRelativePath(source,f).Replace('\\','/'));
    foreach(var f in Directory.GetFiles(Paths.BepInExRootPath,"APFEP-*.json")) if(Path.GetFileName(f).Contains(key,StringComparison.OrdinalIgnoreCase) || (Path.GetFileName(f).StartsWith("APFEP-profile-") && File.ReadAllText(f).Contains(key,StringComparison.OrdinalIgnoreCase))) zip.CreateEntryFromFile(f,"state/"+Path.GetFileName(f));
   }
   File.Move(tmp,dest);log("LOCAL BACKUP CREATED "+dest);
  }catch{if(File.Exists(tmp))File.Delete(tmp);throw;}
 }
}
