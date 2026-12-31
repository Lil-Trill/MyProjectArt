using System.IO;
using System.IO.Compression;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Microsoft.Extensions.Logging.Abstractions;
using WorldForge;
using WorldForge.Models;
using WorldForge.Services;
using WorldForge.Views;
using WorldForge.ViewModels;

internal static class Program
{
 static void Check(bool value,string label){if(!value)throw new InvalidOperationException(label);Console.WriteLine("PASS  "+label);}
 [STAThread] static int Main()
 {
    var temp=Path.Combine(Path.GetTempPath(),"WorldForgeTests-"+Guid.NewGuid());Directory.CreateDirectory(temp);
    try{var lib=new Library(Path.Combine(temp,"Library"));Scenario(lib,temp).GetAwaiter().GetResult();Visual(lib);return 0;}
    catch(Exception ex){Console.Error.WriteLine(ex);return 1;}finally{Directory.Delete(temp,true);}
 }
 static async Task Scenario(Library lib,string temp)
 {
    await lib.Initialize();var world=new Entry{Kind=Kind.World,Name="Тест"};await lib.Save(world);
    Check((await lib.All()).Count(x=>x.WorldId==world.Id)==17,"Вселенная и категории созданы");
    var a=new Entry{Kind=Kind.Category,ParentId=world.Id,WorldId=world.Id,Name="А"};await lib.Save(a);
    var b=a.Copy();b.Id=Guid.NewGuid();b.Name="Б";await lib.Save(b);b.ParentId=a.Id;await lib.Save(b);
    var loop=a.Copy();loop.ParentId=b.Id;try{await lib.Save(loop);throw new Exception("Пропущен цикл");}catch(InvalidOperationException){}
    Check((await lib.All()).Single(x=>x.Id==b.Id).ParentId==a.Id,"Перемещение категории и отклонение цикла");
    var c=new Entry{Kind=Kind.Card,Type="Персонаж",Name="Автор",WorldId=world.Id,ParentId=b.Id};await lib.Save(c);
    c.Name="Персонаж";await lib.Save(c);c.Deleted=true;await lib.Save(c);Check((await lib.All()).Single(x=>x.Id==c.Id).Deleted,"CRUD карточки и корзина");c.Deleted=false;await lib.Save(c);
    var poster=Path.Combine(temp,"poster.png");await File.WriteAllBytesAsync(poster,Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAwMCAO+jRZkAAAAASUVORK5CYII="));var art=await lib.Import(c,poster);c.Cover=art.FilePath;await lib.Save(c);
    var original=Path.Combine(temp,"Работа.docx");DocxFixture.Write(original);
    var first=await lib.Import(c,original);var second=await lib.Import(c,original);File.Delete(original);
    Check(first.FilePath!=second.FilePath&&File.Exists(lib.Openable(first))&&File.Exists(lib.Openable(second))&&first.Body=="Глава","DOCX, извлечение текста и защита одноимённых копий");
    var originalBytes=await File.ReadAllBytesAsync(lib.Openable(first));var sections=lib.PreviewSections(first);await lib.SaveSections(first,sections);
    var bytesAfter=await File.ReadAllBytesAsync(lib.Openable(first));Check(sections.Single().Name=="Глава" && (await lib.All()).Any(e=>e.ParentId==first.Id&&e.Kind==Kind.Section) && originalBytes.SequenceEqual(bytesAfter),"Разбиение DOCX создаёт раздел и сохраняет байты документа");
    await lib.Connect(c,first,"Источник");var reopened=new Library(lib.Root);await reopened.Initialize();
    Check((await reopened.Links()).Any(x=>x.Source==c.Id&&x.Target==first.Id)&&(await reopened.All()).Single(x=>x.Id==c.Id).Cover==art.FilePath,"Повторное открытие, постер и связи");
    var archive=Path.Combine(temp,"test.zip");await lib.Backup(archive);c.Name="Изменён";await lib.Save(c);await lib.Restore(archive);
    Check((await lib.All()).Single(x=>x.Id==c.Id).Name=="Персонаж"&&File.Exists(lib.Openable(first)),"Согласованный архив и восстановление");
    using(var zip=ZipFile.Open(archive,ZipArchiveMode.Update)){using var w=new StreamWriter(zip.CreateEntry("Settings/../escape").Open());w.Write("test");}
    try{await lib.Restore(archive);throw new Exception("Принят неверный архив");}catch(InvalidDataException){}
    Check((await lib.All()).Any(x=>x.Id==world.Id),"Отказ при повреждённом архиве сохраняет библиотеку");
    var cloned=await lib.Duplicate(world);var clonedEntries=(await lib.All()).Where(x=>x.WorldId==cloned.Id).ToList();var copied=clonedEntries.Single(x=>x.Id!=first.Id&&x.Original==first.Original&&x.FilePath.EndsWith(Path.GetFileName(first.FilePath)));
    Check(File.Exists(lib.Openable(copied))&&copied.FilePath!=first.FilePath,"Дублирование мира с независимой копией документа");
    var single=Path.Combine(temp,"single.zip");await lib.ExportWorld(cloned,single);var portable=new Library(Path.Combine(temp,"portable"));await portable.Initialize();await portable.Restore(single);
    Check((await portable.All()).Count(x=>x.Kind==Kind.World)==1&&File.Exists(portable.Openable(copied)),"Перенос одной вселенной");
    cloned.Deleted=true;await lib.Save(cloned);await lib.Purge(cloned);Check(!(await lib.All()).Any(x=>x.WorldId==cloned.Id)&&File.Exists(lib.Openable(first)),"Окончательное удаление копии сохраняет оригинал");
    var historical=new Entry{Kind=Kind.Event,WorldId=world.Id,ParentId=world.Id,Name="Эпоха",StartYear=-5000000000,EndYear=10000};await lib.Save(historical);Check((await lib.All()).Single(x=>x.Id==historical.Id).StartYear==-5000000000,"Годы за пределами Int32");
    var textFile=Path.Combine(temp,"draft.md");await File.WriteAllTextAsync(textFile,"Первая версия");
    var text=await lib.Import(c,textFile);await lib.CaptureVersion(text);var before=lib.Versions(text).Single();
    await File.WriteAllTextAsync(lib.Openable(text),"Вторая версия");await lib.RestoreVersion(text,before);
    Check(await File.ReadAllTextAsync(lib.Openable(text))=="Первая версия"&&lib.Versions(text).Count==2&&(await lib.All()).Single(x=>x.Id==text.Id).Body=="Первая версия","Восстановление версии с сохранением предыдущего содержимого");
    await lib.Demo();
 }
 static void Visual(Library lib)
 {
    var app=new Application();SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext(app.Dispatcher));app.Resources.MergedDictionaries.Add(new ResourceDictionary{Source=new Uri("pack://application:,,,/WorldForge;component/Styles/Theme.xaml")});
    var vm=new Workspace(lib,NullLogger<Workspace>.Instance);
    var load=vm.Initialize();var frame=new DispatcherFrame();load.ContinueWith(_=>app.Dispatcher.BeginInvoke(()=>frame.Continue=false));Dispatcher.PushFrame(frame);load.GetAwaiter().GetResult();
    var window=new MainWindow(vm){Width=1240,Height=760};window.Show();window.Measure(new Size(1240,760));window.Arrange(new Rect(0,0,1240,760));window.UpdateLayout();
    var person=Task.Run(lib.All).GetAwaiter().GetResult().First(x=>x.Kind==Kind.Card);vm.Open(person);
    var dropFile=Path.Combine(Path.GetDirectoryName(lib.Root)!,"Материал.docx");DocxFixture.Write(dropFile);var data=new DataObject(DataFormats.FileDrop,new[]{dropFile});
    var args=(DragEventArgs)Activator.CreateInstance(typeof(DragEventArgs),System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic,null,new object[]{data,DragDropKeyStates.None,DragDropEffects.Copy,window,new Point(200,150)},null)!;args.RoutedEvent=UIElement.DropEvent;window.RaiseEvent(args);
    var deadline=DateTime.UtcNow.AddSeconds(12);while(!vm.Status.Contains("Импортировано")&&DateTime.UtcNow<deadline){var pump=new DispatcherFrame();app.Dispatcher.BeginInvoke(DispatcherPriority.Background,()=>pump.Continue=false);Dispatcher.PushFrame(pump);Thread.Sleep(10);}
    Check(Task.Run(lib.All).GetAwaiter().GetResult().Any(e=>e.Original=="Материал.docx"&&e.ParentId==person.Id),"Событие WPF Drop прикрепляет файл к открытой карточке");
    var navigation=vm.Action.ExecuteAsync("Главная");while(!navigation.IsCompleted){var pump=new DispatcherFrame();app.Dispatcher.BeginInvoke(DispatcherPriority.Background,()=>pump.Continue=false);Dispatcher.PushFrame(pump);}navigation.GetAwaiter().GetResult();window.UpdateLayout();
    if(Environment.GetEnvironmentVariable("WORLDFORGE_SMOKE_EXPORT") is string export){lib.Backup(export).GetAwaiter().GetResult();}
    var image=new RenderTargetBitmap(1240,760,96,96,PixelFormats.Pbgra32);image.Render(window);var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(image));var dir=Path.GetFullPath("artifacts");Directory.CreateDirectory(dir);using var file=File.Create(Path.Combine(dir,"workspace.png"));encoder.Save(file);Check(image.PixelWidth==1240,"Загрузка WPF, шаблонов и отрисовка окна");
    var preferences = new Preferences { Light = true, Glass = false, Animate = false };
    preferences.Apply();window.UpdateLayout();
    Check(window.Background is LinearGradientBrush light && light.GradientStops.All(stop=>stop.Color.A==255)
        && !WorldForge.Controls.Motion.Enabled && ((SolidColorBrush)app.FindResource("Ink")).Color.R<80,
        "Светлая тема и отключение стекла и анимаций");
    var form = new Form("Проверка оформления");
    var choice = form.Choose("Тема",new[]{"Тёмная","Светлая"},"Светлая");
    var field = form.Text("Значение","Текст проверки");
    form.Show();form.UpdateLayout();
    var textBounds = field.GetRectFromCharacterIndex(0);
    Check(!textBounds.IsEmpty && textBounds.Top >= 0 && textBounds.Bottom <= field.ActualHeight,"Текст в поле диалога помещается по высоте");
    choice.IsDropDownOpen=true;form.UpdateLayout();
    Check(choice.Template.FindName("PART_Popup",choice) is System.Windows.Controls.Primitives.Popup{IsOpen:true}
        && (string)choice.SelectedItem=="Светлая","Открытие выпадающего списка в оформленном диалоге");
    choice.IsDropDownOpen=false;form.Close();
    window.Close();
 }
}
