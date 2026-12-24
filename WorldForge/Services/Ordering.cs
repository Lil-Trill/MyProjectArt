using Microsoft.EntityFrameworkCore;
using WorldForge.Models;
namespace WorldForge.Services;
public sealed partial class Library
{
 public async Task PlaceBefore(Entry source,Entry target)
 {
    if(source.ParentId!=target.ParentId||source.Id==target.Id)throw new InvalidOperationException("Для изменения порядка выберите соседние записи.");
    await using var db=Open();await using var tx=await db.Database.BeginTransactionAsync();
    var siblings=(await db.Entries.Where(x=>x.ParentId==source.ParentId).ToListAsync()).OrderBy(x=>x.Position).ThenBy(x=>x.Name).ToList();
    var entry=siblings.Single(x=>x.Id==source.Id);siblings.Remove(entry);siblings.Insert(siblings.FindIndex(x=>x.Id==target.Id),entry);
    for(int i=0;i<siblings.Count;i++)siblings[i].Position=i+1;
    await db.SaveChangesAsync();await tx.CommitAsync();
 }
 public async Task Purge(Entry root)
 {
    await using var db=Open();await using var tx=await db.Database.BeginTransactionAsync();var records=await db.Entries.ToListAsync();
    if(!records.Single(e=>e.Id==root.Id).Deleted)throw new InvalidOperationException("Запись должна находиться в корзине.");
    var groups=records.ToLookup(x=>x.ParentId);var ids=new HashSet<Guid>();var pending=new Stack<Guid>();pending.Push(root.Id);
    while(pending.TryPop(out var id)&&ids.Add(id))foreach(var child in groups[id])pending.Push(child.Id);
    var removed=records.Where(x=>ids.Contains(x.Id)).ToList();var kept=records.Where(x=>!ids.Contains(x.Id)).SelectMany(e=>new[]{e.Cover,e.FilePath,e.Banner}).ToHashSet();
    db.Links.RemoveRange((await db.Links.ToListAsync()).Where(l=>ids.Contains(l.Source)||ids.Contains(l.Target)));await db.SaveChangesAsync();
    await db.Database.ExecuteSqlRawAsync("PRAGMA defer_foreign_keys=ON");
    db.Entries.RemoveRange(removed);await db.SaveChangesAsync();await tx.CommitAsync();
    foreach(var item in removed.Where(x=>x.Kind==Kind.Document))
    {
       if(!kept.Contains(item.FilePath))File.Delete(Resolve(item.FilePath));
       var versions=Resolve($"Storage/Worlds/{item.WorldId}/Versions/{item.Id}");if(Directory.Exists(versions))Directory.Delete(versions,true);
    }
 }
}