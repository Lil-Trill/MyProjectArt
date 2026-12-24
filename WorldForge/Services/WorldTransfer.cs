using Microsoft.EntityFrameworkCore;
using WorldForge.Models;
namespace WorldForge.Services;
public sealed partial class Library
{
 public async Task<Entry> Duplicate(Entry world)
 {
    if(world.Kind!=Kind.World)throw new ArgumentException("Выберите вселенную.");
    await using var db=Open();await using var transaction=await db.Database.BeginTransactionAsync();
    var records=await db.Entries.AsNoTracking().Where(e=>e.Id==world.Id||e.WorldId==world.Id).ToListAsync();
    var ids=records.ToDictionary(e=>e.Id,e=>Guid.NewGuid());var newId=ids[world.Id];var result=records.Single(e=>e.Id==world.Id);
    var oldPrefix=$"Storage/Worlds/{world.Id}/";var newPrefix=$"Storage/Worlds/{newId}/";
    var source=Resolve(oldPrefix);var target=Resolve(newPrefix);
    try
    {
       if(Directory.Exists(source))foreach(var path in Directory.EnumerateFiles(source,"*",SearchOption.AllDirectories))
       {
          var relative=Path.GetRelativePath(source,path);var segments=relative.Split(Path.DirectorySeparatorChar);
          if(segments.Length>=3&&segments[0]=="Versions"&&Guid.TryParse(segments[1],out var doc)&&ids.TryGetValue(doc,out var cloned))segments[1]=cloned.ToString();
          string dest=Path.Combine(target,Path.Combine(segments));Directory.CreateDirectory(Path.GetDirectoryName(dest)!);
          using var input=File.OpenRead(path);using var output=new FileStream(dest,FileMode.CreateNew);await input.CopyToAsync(output);
       }
       await db.Database.ExecuteSqlRawAsync("PRAGMA defer_foreign_keys=ON");
       foreach(var e in records)
       {
          e.Id=ids[e.Id];if(e.ParentId.HasValue)e.ParentId=ids[e.ParentId.Value];if(e.WorldId.HasValue)e.WorldId=newId;
          e.Banner=e.Banner.Replace(oldPrefix,newPrefix,StringComparison.Ordinal);e.FilePath=e.FilePath.Replace(oldPrefix,newPrefix,StringComparison.Ordinal);e.Cover=e.Cover.Replace(oldPrefix,newPrefix,StringComparison.Ordinal);
          e.Modified=e.Created=DateTime.UtcNow;if(e.Kind==Kind.World)e.Name+=" — копия";db.Entries.Add(e);
       }
       foreach(var link in await db.Links.AsNoTracking().ToListAsync())if(ids.TryGetValue(link.Source,out var a)&&ids.TryGetValue(link.Target,out var b))db.Links.Add(new Link{Source=a,Target=b,Relation=link.Relation,Description=link.Description,Color=link.Color,Direction=link.Direction});
       await db.SaveChangesAsync();await transaction.CommitAsync();return result;
    }catch{if(Directory.Exists(target))Directory.Delete(target,true);throw;}
 }
 public async Task ExportWorld(Entry world,string archive)
 {
    if(world.Kind!=Kind.World)throw new ArgumentException("Выберите вселенную.");
    var temp=Resolve("Backups/export-"+Guid.NewGuid());Directory.CreateDirectory(temp);
    try
    {
       var stage=new Library(temp);await stage.Initialize();
       await using var dest=stage.Open();await using var db=Open();await using var tx=await dest.Database.BeginTransactionAsync();await dest.Database.ExecuteSqlRawAsync("PRAGMA defer_foreign_keys=ON");
       var entries=await db.Entries.AsNoTracking().Where(e=>e.Id==world.Id||e.WorldId==world.Id).ToListAsync();var ids=entries.Select(x=>x.Id).ToHashSet();
       dest.Entries.AddRange(entries);dest.Links.AddRange((await Links()).Where(l=>ids.Contains(l.Source)&&ids.Contains(l.Target)));await dest.SaveChangesAsync();await tx.CommitAsync();
       var folder=Resolve("Storage/Worlds/"+world.Id);if(Directory.Exists(folder))foreach(var source in Directory.EnumerateFiles(folder,"*",SearchOption.AllDirectories)){var target=stage.Resolve(Path.GetRelativePath(Root,source));Directory.CreateDirectory(Path.GetDirectoryName(target)!);File.Copy(source,target);}
       await stage.Backup(archive);
    }finally{Directory.Delete(temp,true);}
 }
}