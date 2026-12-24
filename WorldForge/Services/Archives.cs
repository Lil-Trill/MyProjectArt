using Microsoft.Data.Sqlite;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
namespace WorldForge.Services;
public sealed partial class Library
{
 public Task Backup(string archive)=>Task.Run(()=>WriteArchive(archive));
 private void WriteArchive(string archive)
 {
    string temp=Path.Combine(Root,"Backups",Guid.NewGuid().ToString("N"));
    var pending=archive+"."+Guid.NewGuid()+".tmp";
    Directory.CreateDirectory(temp);
    try
    {
       var snapshot=Path.Combine(temp,"worldforge.db");
       using(var source=new SqliteConnection(new SqliteConnectionStringBuilder{DataSource=Database,Mode=SqliteOpenMode.ReadOnly,Pooling=false}.ToString()))
       using(var target=new SqliteConnection(new SqliteConnectionStringBuilder{DataSource=snapshot,Pooling=false}.ToString()))
       {source.Open();target.Open();source.BackupDatabase(target);}
       var hashes=new Dictionary<string,string>();
       using(var zip=ZipFile.Open(pending,ZipArchiveMode.Create))
       {
          void Add(string path,string name){using var input=File.Open(path,FileMode.Open,FileAccess.Read,FileShare.Read);hashes[name]=Convert.ToHexString(SHA256.HashData(input));input.Position=0;using var output=zip.CreateEntry(name,CompressionLevel.Fastest).Open();input.CopyTo(output);}
          Add(snapshot,"Database/worldforge.db");
          foreach(var folder in new[]{"Storage","Settings"})foreach(var path in Directory.EnumerateFiles(Resolve(folder),"*",SearchOption.AllDirectories))if(!Path.GetFileName(path).Equals("library.path",StringComparison.OrdinalIgnoreCase))Add(path,Path.GetRelativePath(Root,path).Replace('\\','/'));
          using var manifest=zip.CreateEntry("manifest.json").Open();JsonSerializer.Serialize(manifest,hashes);
       }
       File.Move(pending,archive,true);
    }finally{Directory.Delete(temp,true);File.Delete(pending);}
 }
 public async Task Restore(string archive)
 {
    var staging=Resolve("Backups/restore-"+Guid.NewGuid());Directory.CreateDirectory(staging);
    bool keepRecovery=false;
    try{
       await Task.Run(()=>Unpack(archive,staging));
       var staged=new Library(staging);await staged.Initialize();
       foreach(var e in await staged.All())foreach(var path in new[]{e.Cover,e.FilePath,e.Banner}.Where(p=>p.Length>0))
          if(!path.Replace('\\','/').StartsWith("Storage/Worlds/",StringComparison.Ordinal)||!File.Exists(staged.Resolve(path)))throw new InvalidDataException("В архиве отсутствует материал.");
       await Backup(Resolve("Backups/Перед восстановлением-"+Guid.NewGuid()+".zip"));
       var replaced=new List<string>();
       try{foreach(var name in new[]{"Storage","Settings","Database","Thumbnails"})
       {var dest=Resolve(name);Directory.Move(dest,Path.Combine(staging,name+".old"));replaced.Add(name);Directory.Move(Path.Combine(staging,name),dest);}}
       catch{keepRecovery=true;foreach(var name in replaced.AsEnumerable().Reverse()){var dest=Resolve(name);if(Directory.Exists(dest))Directory.Move(dest,Path.Combine(staging,name+".failed"));Directory.Move(Path.Combine(staging,name+".old"),dest);}keepRecovery=false;throw;}
    }finally{if(!keepRecovery)Directory.Delete(staging,true);}
 }
 private static void Unpack(string archive,string staging)
 {
    using var zip=ZipFile.OpenRead(archive);
    var manifest=zip.GetEntry("manifest.json")??throw new InvalidDataException("Нет описи архива.");
    using var stream=manifest.Open();var hashes=JsonSerializer.Deserialize<Dictionary<string,string>>(stream)??throw new InvalidDataException();
    var seen=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    foreach(var item in zip.Entries.Where(x=>x!=manifest))
    {
       string key=item.FullName;
       if(key.Equals("Settings/library.path",StringComparison.OrdinalIgnoreCase)||!seen.Add(key)||!hashes.TryGetValue(key,out var expected)||!(key=="Database/worldforge.db"||key.StartsWith("Storage/Worlds/",StringComparison.Ordinal)||key.StartsWith("Settings/",StringComparison.Ordinal))||key.Split('/').Any(s=>s.Length==0||s is "." or ".."||s.IndexOfAny(Path.GetInvalidFileNameChars())>=0||s.EndsWith('.')||s.EndsWith(' ')))throw new InvalidDataException("Недопустимый путь в архиве.");
       var target=Path.GetFullPath(Path.Combine(staging,key));
       if(!target.StartsWith(staging+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))throw new InvalidDataException();
       Directory.CreateDirectory(Path.GetDirectoryName(target)!);using(var output=new FileStream(target,FileMode.CreateNew)){using var input=item.Open();input.CopyTo(output);}
       using var check=File.OpenRead(target);if(Convert.ToHexString(SHA256.HashData(check))!=expected)throw new InvalidDataException("Нарушена целостность: "+key);
    }
    if(!seen.Contains("Database/worldforge.db")||seen.Count!=hashes.Count)throw new InvalidDataException("Неполный архив.");
    using var db=new SqliteConnection(new SqliteConnectionStringBuilder{DataSource=Path.Combine(staging,"Database/worldforge.db"),Mode=SqliteOpenMode.ReadOnly,Pooling=false}.ToString());db.Open();
    using var cmd=db.CreateCommand();cmd.CommandText="PRAGMA integrity_check";if((string?)cmd.ExecuteScalar()!="ok")throw new InvalidDataException("Повреждена база данных.");
 }
}