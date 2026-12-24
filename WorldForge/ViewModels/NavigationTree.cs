using WorldForge.Models;
using WorldForge.Services;
namespace WorldForge.ViewModels;
public sealed record CategoryBranch(Entry Record,List<CategoryBranch> Children);
public sealed partial class Workspace
{
 public List<CategoryBranch> Tree
 {
    get {
       if(Current==null)return [];
       var world=Current.WorldId??Current.Id;
       var groups=all.Where(e=>e.Kind==Kind.Category&&e.WorldId==world&&Library.Visible(e,index)).ToLookup(x=>x.ParentId);
       List<CategoryBranch> Branches(Guid id)=>groups[id].OrderBy(x=>x.Position).ThenBy(x=>x.Name).Select(e=>new CategoryBranch(e,Branches(e.Id))).ToList();
       return Branches(world);
    }
 }
 public async Task Move(Entry source,Entry target,bool reorder)
 {
    if(source.Id==target.Id||source.Kind==Kind.World)return;
    var updated=source.Copy();if(reorder){await library.PlaceBefore(source,target);}else{updated.ParentId=target.Id;await library.Save(updated);}
    Status="Расположение сохранено";await Load();
 }
 public async Task DropCover(Entry e,string file)
 {
    if(!Library.IsImage(file))throw new InvalidOperationException("Для обложки выберите изображение.");
    var image=await library.Import(e,file);var update=e.Copy();update.Cover=image.FilePath;await library.Save(update);await Load();
 }
}