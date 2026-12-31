using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using System.Windows;
using WorldForge.Models;
using WorldForge.Services;
using WorldForge.Views;

namespace WorldForge.ViewModels;
public sealed partial class Workspace : ObservableObject
{
 private readonly Library library;
 private readonly ILogger<Workspace> log;
 private List<Entry> all=[];
 private Dictionary<Guid,Entry> index=[];
 private List<Link> links=[];
 private readonly Stack<(string,Guid?)> back=new(),forward=new();
 private string page="Главная",query="",status="Локальная библиотека";
 private Guid? current;
 private Entry? selected;
 private readonly SemaphoreSlim operationGate=new(1,1);
 public Entry? Current=>current.HasValue?index.GetValueOrDefault(current.Value):null;
 public Entry? Selected {get=>selected;set{SetProperty(ref selected,value);OnPropertyChanged(nameof(Inspector));OnPropertyChanged(nameof(HasInspector));}}
 public Entry? Inspector=>Selected??Current;
 public string ActivePage=>page;
 public string Title=>Query.Length>0?"Результаты поиска":Current?.Name??(page=="Главная"?"Мои вселенные":page);
 public string Crumb=>Current==null?"Библиотека  /  "+page:"Библиотека  /  "+string.Join("  /  ",Ancestors(Current).Reverse().Select(e=>e.Name));
 public string Lead=>Current?.Summary??(page=="Главная"?"Миры вашей библиотеки":"");
 public string Status{get=>status;private set=>SetProperty(ref status,value);}
 public string Query{get=>query;set{if(SetProperty(ref query,value))Refresh();}}
 public IReadOnlyList<Entry> Items{get;private set;}=[];
 public IReadOnlyList<Entry> Categories{get;private set;}=[];
 public Entry? Featured=>all.Where(e=>e.Kind==Kind.World&&!e.Deleted).MaxBy(e=>e.Modified);
 public bool ShowFeatured=>Current==null&&Query.Length==0&&page=="Главная"&&Featured!=null;
 public bool HasInspector=>Inspector!=null;
 public bool HasDetail=>Current!=null;
 public string Detail=>Current==null?"":string.Join(Environment.NewLine,new[]{Current.Label,Current.Type is "Произведение" or "Сюжетная арка" or "Глава" ? WorkStatistics.Calculate(Current.Id,all,links).ToString() : "",Current.Summary,Current.Tags,Current.Stage+" · "+Current.Canon}.Where(s=>s.Length>0));
 public string FullText=>Current==null?"":string.Join(Environment.NewLine+Environment.NewLine,new[]{Current.Body,Current.Fields,string.Join(Environment.NewLine,AttributeValue.Read(Current).Select(f=>f.Name+" · "+f.Value)),Current.Notes,ParticipantAges(Current)}.Where(s=>s.Length>0));
 public string Count=>"Записей: "+Items.Count;
 public AsyncRelayCommand<string> Action{get;}
 public string[] Pages=>["Главная","Мои вселенные","Избранное","Недавние","Документы","Галерея","Граф связей","Хронология","Сюжет","Корзина","Настройки"];
 public Workspace(Library library,ILogger<Workspace> log){this.library=library;this.log=log;Action=new AsyncRelayCommand<string>(s=>Run(()=>Act(s??"")));}
 public async Task Run(Func<Task> work)
 {
    await operationGate.WaitAsync();
    try{await work();}catch(Exception ex){log.LogError(ex,"Ошибка операции");Status=ex.GetBaseException().Message;MessageBox.Show(Status,"WorldForge",MessageBoxButton.OK,MessageBoxImage.Warning);}finally{operationGate.Release();}
 }
 public async Task Load()
 {
    all=await Task.Run(library.All);links=await Task.Run(library.Links);index=all.ToDictionary(x=>x.Id);
    foreach(var image in all.Where(e=>Library.IsImage(e.Original))){try{var path=library.Resolve(image.FilePath);image.PosterHeight=await Task.Run(()=>{using var f=File.OpenRead(path);var frame=System.Windows.Media.Imaging.BitmapFrame.Create(f,System.Windows.Media.Imaging.BitmapCreateOptions.DelayCreation,System.Windows.Media.Imaging.BitmapCacheOption.None);return Math.Clamp(210.0*frame.PixelHeight/frame.PixelWidth,80,330);});}catch(Exception){image.PosterHeight=119;}}
    var active=all.Where(e=>Library.Visible(e,index)).ToLookup(e=>e.WorldId);
    foreach(var world in all.Where(w=>w.Kind==Kind.World)){var children=active[world.Id];world.Metrics=$"Персонажи {children.Count(c=>c.Type=="Персонаж")}   ·   Документы {children.Count(c=>c.Kind==Kind.Document)}   ·   Арки {children.Count(c=>c.Type=="Сюжетная арка")}";}
    foreach(var item in all.Where(x=>x.Kind==Kind.Event||x.Kind==Kind.Scene||x.Kind==Kind.Document))item.Metrics=item.Kind switch{Kind.Event=>$"{item.StartYear} — {item.EndYear} {index.GetValueOrDefault(item.WorldId??Guid.Empty)?.Calendar}",Kind.Document=>$"{item.Size:N0} байт",_=>item.Stage};
    if(Selected!=null)Selected=index.GetValueOrDefault(Selected.Id);Refresh();
 }
 private IEnumerable<Entry> Ancestors(Entry e){var seen=new HashSet<Guid>();while(seen.Add(e.Id)){yield return e;if(!e.ParentId.HasValue||!index.TryGetValue(e.ParentId.Value,out var next))break;e=next;}}
 private string ParticipantAges(Entry e)
 {
    if(e.Kind!=Kind.Event||!e.StartYear.HasValue)return "";
    return string.Join(Environment.NewLine,links.Where(l=>l.Source==e.Id||l.Target==e.Id).Select(l=>index.GetValueOrDefault(l.Source==e.Id?l.Target:l.Source)).Where(c=>c?.BirthYear!=null).Select(c=>c!.Name+" · возраст в начале события: "+((decimal)e.StartYear.Value-c.BirthYear!.Value)));
 }
 private void Refresh()
 {
    var active=all.Where(e=>Library.Visible(e,index));
    var search=Query.Trim();
    IEnumerable<Entry> result=search.Length>0?active.Where(e=>e.Name.Contains(search,StringComparison.CurrentCultureIgnoreCase)||e.Summary.Contains(search,StringComparison.CurrentCultureIgnoreCase)||e.Tags.Contains(search,StringComparison.CurrentCultureIgnoreCase)||e.Fields.Contains(search,StringComparison.CurrentCultureIgnoreCase)||e.Attributes.Contains(search,StringComparison.CurrentCultureIgnoreCase)||e.Body.Contains(search,StringComparison.CurrentCultureIgnoreCase)||e.Notes.Contains(search,StringComparison.CurrentCultureIgnoreCase)||e.Type.Contains(search,StringComparison.CurrentCultureIgnoreCase)):current.HasValue?active.Where(e=>e.ParentId==current || links.Any(l=>l.Target==e.Id && l.Source==current && l.Relation=="В категории")):page switch {
    "Избранное"=>active.Where(e=>e.Favorite),"Недавние"=>active.OrderByDescending(e=>e.Modified).Take(100),"Документы"=>active.Where(e=>e.Kind==Kind.Document),"Галерея"=>active.Where(e=>Library.IsImage(e.Original)),"Хронология"=>active.Where(e=>e.Kind==Kind.Event).OrderBy(e=>e.StartYear),"Сюжет"=>active.Where(e=>e.Kind==Kind.Scene).OrderBy(e=>Array.IndexOf(Catalog.Stages,e.Stage)).ThenBy(e=>e.Position),"Корзина"=>all.Where(e=>e.Deleted),"Граф связей"=>active.Where(e=>links.Any(l=>l.Source==e.Id||l.Target==e.Id)),_=>active.Where(e=>e.Kind==Kind.World)};
    Items=(page is "Недавние" or "Хронология" or "Сюжет"?result:SortByName?result.OrderBy(e=>e.Position).ThenBy(e=>e.Name):result.OrderByDescending(e=>e.Modified)).ToList();
    Categories=Current==null?[]:active.Where(x=>x.Kind==Kind.Category&&x.ParentId==(Current.Kind is Kind.World or Kind.Category?Current.Id:Current.ParentId)).OrderBy(x=>x.Name).ToList();
    foreach(var key in new[]{nameof(Items),nameof(Featured),nameof(ShowFeatured),nameof(Categories),nameof(Tree),nameof(ActivePage),nameof(Title),nameof(Count),nameof(HasDetail),nameof(HasInspector),nameof(FullText),nameof(Detail),nameof(Crumb),nameof(Lead),nameof(Inspector),nameof(Current)})OnPropertyChanged(key);
 }
 public bool SortByName{get;set;}=true;
 public void Open(Entry? e){if(e!=null&&!e.Deleted)Navigate("Мои вселенные",e.Id);}
 private void Navigate(string name,Guid? id){back.Push((page,current));forward.Clear();Visit((name,id));}
 private void Visit((string Name,Guid? Id) route){page=route.Name;current=route.Id;Selected=null;query="";OnPropertyChanged(nameof(Query));Refresh();}
 private async Task Act(string command)
 {
    if(command=="Быстрый переход"){var jump=new QuickJump(all.Where(e=>e.Kind==Kind.Card&&Library.Visible(e,index)));if(jump.ShowDialog()==true)Open(jump.Selection);return;}
    if(command=="Последняя вселенная"){Open(Featured);return;}
    if(command=="Настройки"){await Settings();return;}
    if(Pages.Contains(command)){Navigate(command,null);if(command=="Граф связей")await Graph();if(command is "Хронология" or "Сюжет"){new PlanningWindow(command=="Хронология",Items.ToList(),Open,library.Save).ShowDialog();await Load();}return;}
    if(command=="Назад"&&back.TryPop(out var prev)){forward.Push((page,current));Visit(prev);return;}
    if(command=="Вперёд"&&forward.TryPop(out var next)){back.Push((page,current));Visit(next);return;}
    var e=Inspector;
    switch(command)
    {
       case "Открыть":Open(e);return;
       case "Новая вселенная":await Edit(new Entry{Kind=Kind.World});break;
       case "Эпоха":case "Произведение":case "Сюжетная арка":case "Глава":case "Заметка":case "Альбом":case "Категория": case "Карточка":case "Событие":case "Сцена":case "Раздел":
          var parent=Current??Selected??PickWorld();if(parent==null)return;
          var kind=command switch{"Категория" or "Альбом"=>Kind.Category,"Эпоха" or "Событие"=>Kind.Event,"Сцена"=>Kind.Scene,"Раздел"=>Kind.Section,_=>Kind.Card};
          var type=command=="Карточка"?"Персонаж":command;
          await Edit(new Entry{Kind=kind,Type=type,Fields=Catalog.Fields(type),ParentId=parent.Id,WorldId=parent.WorldId??parent.Id});break;
       case "Изменить" when e!=null:await Edit(e.Copy());break;
       case "Избранное ±" when e!=null:var star=e.Copy();star.Favorite=!star.Favorite;await library.Save(star);break;
       case "В корзину" when e!=null:
       case "Восстановить" when e!=null:
         var copy=e.Copy();copy.Deleted=command=="В корзину";await library.Save(copy);if(copy.Deleted&&current==copy.Id)Navigate("Корзина",null);Selected=null;break;
       case "По названию / дате":SortByName=!SortByName;Refresh();return;
       default:await MaterialAction(command,e);break;
    }
    await Load();
 }
 private Entry? PickWorld()
 {
    var worlds=all.Where(e=>e.Kind==Kind.World&&!e.Deleted).ToList();
    if(worlds.Count==0)throw new InvalidOperationException("Сначала создайте вселенную.");
    if(worlds.Count==1)return worlds[0];var f=new Form("Выбор вселенной");var box=f.Choose("Вселенная",worlds,worlds[0]);return f.ShowDialog()==true?(Entry?)box.SelectedItem:null;
 }
 private async Task Edit(Entry draft)
 {
    var parents=all.Where(x=>x.Id!=draft.Id&&(x.Id==draft.WorldId||x.WorldId==draft.WorldId)&&Library.Visible(x,index)&&!Ancestors(x).Any(p=>p.Id==draft.Id)).ToList();
    if(!Form.Edit(draft,parents))return;
    await Task.Run(()=>library.Save(draft));Status="Сохранено · "+draft.Name;
 }
}