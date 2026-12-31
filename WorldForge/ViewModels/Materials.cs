using Microsoft.Win32;
using System.Diagnostics;
using System.Windows;
using WorldForge.Models;
using WorldForge.Services;
using WorldForge.Views;
namespace WorldForge.ViewModels;
public sealed partial class Workspace
{
 private Preferences prefs=new();
 public double TileWidth=>prefs.Width;
 public string[] Commands
 {
   get{
    var e=Inspector;if(e==null)return [];
    if(e.Deleted)return ["Восстановить","Удалить навсегда"];
    var list=new List<string>{"Открыть","Изменить","Обложка","Избранное ±"};
    if(e.Kind==Kind.World)list.AddRange(["Фон вселенной","Дублировать","Экспорт вселенной"]);
    if(e.Cover.Length>0)list.Add("Кадрировать");
    if(e.Original.EndsWith(".pdf",StringComparison.OrdinalIgnoreCase))list.Add("Предпросмотр PDF");
    if(Library.IsImage(e.Original))list.Add("Просмотр изображения");
    if(e.Kind==Kind.Document){list.AddRange(["Открыть файл","Расположение","Экспорт файла","Версии"]);if(Path.GetExtension(e.Original).ToLowerInvariant() is ".txt" or ".md" or ".markdown")list.Add("Редактор текста");if(e.Original.EndsWith(".docx",StringComparison.OrdinalIgnoreCase))list.Add("Разделить по заголовкам");}
    if(e.WorldId!=null)list.AddRange(["Создать связь","Связанные записи"]);
    if(e.Kind==Kind.Card)list.AddRange(["Характеристики","В другую категорию"]);
    list.Add("В корзину");return list.ToArray();
   }
 }
 public async Task Initialize(){var savedTemplates=library.Resolve("Settings/templates.json");if(File.Exists(savedTemplates))foreach(var pair in System.Text.Json.JsonSerializer.Deserialize<Dictionary<string,string>>(await File.ReadAllTextAsync(savedTemplates))??[])Catalog.Templates[pair.Key]=pair.Value;prefs=Preferences.Read(library);prefs.Apply();PropertyChanged+=(_,e)=>{if(e.PropertyName==nameof(Inspector))OnPropertyChanged(nameof(Commands));};await Load();}
 public async Task Import(string[] files,Entry? parent)
 {
    parent??=PickWorld();if(parent==null)return;
    var errors=new List<string>();var count=0;
    foreach(var file in files)
    {
       if(all.Any(x=>x.WorldId==(parent.WorldId??parent.Id)&&x.Original.Equals(Path.GetFileName(file),StringComparison.OrdinalIgnoreCase))&&MessageBox.Show("Файл с таким именем уже есть. Импортировать отдельную копию?","Импорт",MessageBoxButton.YesNo)!=MessageBoxResult.Yes)continue;
       try{var item=await Task.Run(()=>library.Import(parent,file));all.Add(item);count++;}catch(Exception ex){errors.Add(Path.GetFileName(file)+" — "+ex.GetBaseException().Message);}
    }
    await Load();Status="Импортировано файлов: "+count;if(errors.Count>0)MessageBox.Show(string.Join(Environment.NewLine,errors),"Результаты импорта");
 }
 private static void Shell(string file)=>Process.Start(new ProcessStartInfo(file){UseShellExecute=true});
 private async Task MaterialAction(string cmd,Entry? e)
 {
    if(cmd=="Импорт"){var dlg=new OpenFileDialog{Multiselect=true,Title="Импорт материалов"};if(dlg.ShowDialog()==true)await Import(dlg.FileNames,Current??Selected);return;}
    if(e==null)return;
    switch(cmd)
    {
       case "Удалить навсегда":if(MessageBox.Show("Окончательно удалить запись «"+e.Name+"» и всё её содержимое?","Корзина",MessageBoxButton.YesNo,MessageBoxImage.Warning,MessageBoxResult.No)==MessageBoxResult.Yes){await library.Purge(e);Selected=null;}break;
       case "Характеристики":await Characteristics(e);break;
       case "Дублировать":await Task.Run(()=>library.Duplicate(e));break;
       case "Экспорт вселенной":var archive=new SaveFileDialog{Filter="Архив ZIP|*.zip",FileName="Вселенная"};if(archive.ShowDialog()==true){await Task.Run(()=>library.ExportWorld(e,archive.FileName));Status="Вселенная экспортирована";}break;
       case "Предпросмотр PDF":new PdfWindow(library.Openable(e),library.Resolve("Thumbnails/WebView2")).ShowDialog();break;
       case "Просмотр изображения":new PictureWindow(library,all.Where(x=>Library.IsImage(x.Original)&&Library.Visible(x,index)).ToList(),e).ShowDialog();break;
       case "Кадрировать":
          var crop=new Form("Кадрирование обложки");var cx=crop.Text("Горизонтальный центр, %",(e.CropX*100).ToString("0"));var cy=crop.Text("Вертикальный центр, %",(e.CropY*100).ToString("0"));var z=crop.Text("Масштаб, %",(e.CropZoom*100).ToString("0"));if(crop.ShowDialog()==true){var draft=e.Copy();draft.CropX=Math.Clamp(int.Parse(cx.Text),0,100)/100.0;draft.CropY=Math.Clamp(int.Parse(cy.Text),0,100)/100.0;draft.CropZoom=Math.Clamp(int.Parse(z.Text),100,400)/100.0;await library.Save(draft);}break;
       case "Фон вселенной":
       case "Обложка":
         var cover=new OpenFileDialog{Filter="Изображения|*.png;*.jpg;*.jpeg;*.bmp;*.webp"};if(cover.ShowDialog()==true){var image=await Task.Run(()=>library.Import(e,cover.FileName));var update=e.Copy();if(cmd=="Фон вселенной")update.Banner=image.FilePath;else update.Cover=image.FilePath;await library.Save(update);}break;
       case "Открыть файл":await Snapshot(e);Shell(library.Openable(e));break;
       case "Расположение":Shell(Path.GetDirectoryName(library.Openable(e))!);break;
       case "Экспорт файла":
          var dest=new SaveFileDialog{FileName=e.Original};if(dest.ShowDialog()==true)await Task.Run(()=>File.Copy(library.Openable(e),dest.FileName,true));break;
       case "Редактор текста":
          await EditText(e);break;
       case "Версии":
          var versions=library.Versions(e);
          var history=new Form("Версии документа");
          var version=history.Choose("Сохранённые копии",versions,versions.FirstOrDefault());
          var choice=history.Choose("Действие",new[]{"Сохранить текущую версию","Восстановить выбранную"},"Сохранить текущую версию");
          if(history.ShowDialog()==true){if(choice.SelectedIndex==0)await library.CaptureVersion(e);else if(version.SelectedItem is DocumentVersion selectedVersion)await library.RestoreVersion(e,selectedVersion);else throw new InvalidOperationException("Выберите версию.");}
          break;
       case "Разделить по заголовкам":
          var parts=await Task.Run(()=>library.PreviewSections(e));
          if(parts.Count==0){MessageBox.Show("Заголовки Heading 1–3 не найдены.","Разделы");break;}
          if(MessageBox.Show(string.Join(Environment.NewLine,parts.Select(p=>p.Name)),"Создать разделы?",MessageBoxButton.YesNo)==MessageBoxResult.Yes)await library.SaveSections(e,parts);break;
       case "В другую категорию":case "Создать связь":
          var targets=all.Where(x=>x.WorldId==e.WorldId&&x.Id!=e.Id&&Library.Visible(x,index)&&(cmd=="Создать связь"||x.Kind==Kind.Category)).OrderBy(x=>x.Name).ToList();
          if(targets.Count==0)throw new InvalidOperationException("В этой вселенной нет доступных записей.");
          var link=new Form(cmd);var to=link.Choose("Запись",targets,targets[0]);var rel=cmd=="Создать связь"?link.Text("Тип отношения","Связано с"):null;
          var description=rel==null?null:link.Text("Описание","",true);
          var color=rel==null?null:link.Text("Цвет связи","#C9A96E");
          var direction=rel==null?null:link.Choose("Направление",new[]{"Прямая","Обратная","Двусторонняя","Без направления"},"Прямая");
          if(link.ShowDialog()==true){var other=(Entry)to.SelectedItem;if(rel==null)await library.Connect(other,e,"В категории");else{_=System.Windows.Media.ColorConverter.ConvertFromString(color!.Text);await library.Connect(e,other,rel.Text,color.Text,description!.Text,(string)direction!.SelectedItem);}}break;
       case "Связанные записи":
          var connected=links.Where(l=>l.Source==e.Id||l.Target==e.Id).Select(l=>(l,index[l.Source==e.Id?l.Target:l.Source])).Where(p=>Library.Visible(p.Item2,index)).ToList();
          if(connected.Count==0){MessageBox.Show("У записи пока нет связей.","Связи");break;}
          var picker=new Form("Связанные записи");var choices=connected.Select(p=>p.l.Relation+" · "+p.Item2.Name).ToList();var pick=picker.Choose("Связь",choices,choices[0]);var operation=picker.Choose("Действие",new[]{"Перейти","Удалить связь"},"Перейти");if(picker.ShowDialog()==true){var chosen=connected[pick.SelectedIndex];if(operation.SelectedIndex==0)Open(chosen.Item2);else await library.Disconnect(chosen.l.Id);}break;
    }
 }
 private Task Snapshot(Entry e)=>library.CaptureVersion(e);
 private async Task UpdateFile(Entry e){var path=library.Openable(e);var updated=e.Copy();updated.Size=new FileInfo(path).Length;updated.Body=await Library.Extract(path);await library.Save(updated);}
 public async Task SyncFiles()
 {
    bool changed=false;foreach(var e in all.Where(e=>e.Kind==Kind.Document&&!e.Deleted).ToList()){var path=library.Resolve(e.FilePath);if(File.Exists(path)&&File.GetLastWriteTimeUtc(path)>e.Modified){await Task.Run(()=>UpdateFile(e));changed=true;}}if(changed)await Load();
 }
 public async Task AutoBackup()
 {
   if(prefs.BackupDays<=0||!all.Any()||(DateTime.UtcNow-prefs.LastBackup).TotalDays<prefs.BackupDays)return;
   var dir=string.IsNullOrWhiteSpace(prefs.BackupFolder)?library.Resolve("Backups"):prefs.BackupFolder;Directory.CreateDirectory(dir);await library.Backup(Path.Combine(dir,"WorldForge-"+DateTime.Now.ToString("yyyyMMdd-HHmmss")+".zip"));prefs.LastBackup=DateTime.UtcNow;prefs.Write(library);Status="Автоматическая резервная копия сохранена";
 }
 private async Task Settings()
 {
    var f=new Form("WorldForge 0.1 · Настройки");var theme=f.Choose("Оформление",new[]{"Тёмное","Светлое"},prefs.Light?"Светлое":"Тёмное");var accent=f.Text("Акцентный цвет",prefs.Accent);
    var font=f.Text("Размер шрифта",prefs.FontSize.ToString());var animation=f.Choose("Анимации",new[]{"Включены","Выключены"},prefs.Animate?"Включены":"Выключены");var glass=f.Choose("Эффект стекла",new[]{"Включён","Выключен"},prefs.Glass?"Включён":"Выключен");var saveInterval=f.Text("Автосохранение черновика текста, секунд (0 — отключить)",prefs.AutosaveSeconds.ToString());var width=f.Text("Ширина карточки (160–420)",prefs.Width.ToString());var days=f.Text("Резервная копия каждые N дней (0 — отключить)",prefs.BackupDays.ToString());
    var dir=f.Text("Папка архивов",prefs.BackupFolder);var action=f.Choose("Библиотека",new[]{"Сохранить параметры","Создать архив","Восстановить архив","Выбрать библиотеку при следующем запуске","Открыть папку журналов","Шаблоны карточек"},"Сохранить параметры");
    if(f.ShowDialog()!=true)return;
    _=System.Windows.Media.ColorConverter.ConvertFromString(accent.Text);var newWidth=Math.Clamp(int.Parse(width.Text),160,420);var newDays=Math.Max(0,int.Parse(days.Text));
    prefs.FontSize=Math.Clamp(int.Parse(font.Text),12,20);prefs.AutosaveSeconds=Math.Clamp(int.Parse(saveInterval.Text),0,3600);prefs.Animate=animation.SelectedIndex==0;prefs.Glass=glass.SelectedIndex==0;prefs.Light=theme.SelectedIndex==1;prefs.Accent=accent.Text;prefs.Width=newWidth;prefs.BackupDays=newDays;prefs.BackupFolder=dir.Text;prefs.Apply();prefs.Write(library);OnPropertyChanged(nameof(TileWidth));
    switch(action.SelectedIndex){
    case 1:var save=new SaveFileDialog{Filter="Архив ZIP|*.zip",FileName="WorldForge-"+DateTime.Today.ToString("yyyy-MM-dd")};if(save.ShowDialog()==true){await library.Backup(save.FileName);Status="Архив сохранён";}break;
    case 2:var open=new OpenFileDialog{Filter="Архив ZIP|*.zip"};if(open.ShowDialog()==true&&MessageBox.Show("Заменить текущую библиотеку содержимым архива? Текущие данные будут сохранены в Backups.","Восстановление",MessageBoxButton.YesNo)==MessageBoxResult.Yes){await library.Restore(open.FileName);back.Clear();forward.Clear();Visit(("Главная",null));await Initialize();Status="Библиотека восстановлена";}break;
    case 3:var folder=new OpenFolderDialog();if(folder.ShowDialog()==true){Directory.CreateDirectory(Path.GetDirectoryName(App.Pointer)!);await File.WriteAllTextAsync(App.Pointer,folder.FolderName);Status="Выбранная библиотека откроется после перезапуска";}break;
    case 4:Shell(library.Resolve("Logs"));break;
    case 5:var form=new Form("Шаблоны карточек");var name=form.Text("Название");var templates=form.Choose("Основа",Catalog.Templates.Keys,Catalog.Templates.Keys.First());var fields=form.Text("Названия характеристик через |",Catalog.Templates.Values.First(),true);templates.SelectionChanged+=(_,_)=>{name.Text=(string)templates.SelectedItem;fields.Text=Catalog.Templates[name.Text];};if(form.ShowDialog()==true){var key=string.IsNullOrWhiteSpace(name.Text)?(string)templates.SelectedItem:name.Text.Trim();Catalog.Templates[key]=fields.Text;await File.WriteAllTextAsync(library.Resolve("Settings/templates.json"),System.Text.Json.JsonSerializer.Serialize(Catalog.Templates));}break;
    }
 }
 private Task Graph(){new GraphWindow(all.Where(x=>x.Kind==Kind.Card&&Library.Visible(x,index)).ToList(),links,Open,library).ShowDialog();return Task.CompletedTask;}
}