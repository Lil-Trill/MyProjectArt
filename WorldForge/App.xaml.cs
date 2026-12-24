using System.Windows;
using System.Reflection;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using WorldForge.Services;
using WorldForge.Views;
using WorldForge.ViewModels;
namespace WorldForge;
public partial class App : Application
{
 public static Library Library{get;private set;}=null!;
 public static bool IsBeta=>typeof(App).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion.Split('+')[0].Contains("-beta",StringComparison.OrdinalIgnoreCase)==true;
 public static string DefaultRoot=>Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),IsBeta?"WorldForge-Beta":"WorldForge");
 public static string Pointer=>Path.Combine(DefaultRoot,"Settings","library.path");
 private FileStream? instance;
 private System.Windows.Threading.DispatcherTimer? backupTimer;
 protected override async void OnStartup(StartupEventArgs e)
 {
    base.OnStartup(e);
    try{
       var root=e.Args.Length==2&&e.Args[0]=="--library"?Path.GetFullPath(e.Args[1]):File.Exists(Pointer)?File.ReadAllText(Pointer).Trim():DefaultRoot;
       Library=new Library(root);Directory.CreateDirectory(root);
       try
       {
          instance=new FileStream(Path.Combine(root,"library.lock"),FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None);
       }
       catch(IOException exc) when((exc.HResult & 0xFFFF) is 32 or 33)
       {
          MessageBox.Show($"Эта библиотека уже открыта в другом экземпляре WorldForge. Закройте его и повторите запуск.\n\nПапка библиотеки: {root}","Запуск WorldForge",MessageBoxButton.OK,MessageBoxImage.Information);
          Shutdown(1);
          return;
       }
       await Task.Run(Library.Initialize);
       var di=new ServiceCollection().AddSingleton(Library).AddLogging(b=>b.AddProvider(new FileLogger(Library.Resolve("Logs/worldforge.log")))).AddSingleton<Workspace>().BuildServiceProvider();
       var vm=di.GetRequiredService<Workspace>();await vm.Initialize();
       var win=new MainWindow(vm);if(IsBeta)win.Title="WorldForge Beta";MainWindow=win;win.Show();
       var marker=Library.Resolve("Settings/welcome");
       if(!File.Exists(marker)){if(!(await Library.All()).Any()&&MessageBox.Show(win,"Создать демонстрационную вселенную «Элизион»?","Добро пожаловать в WorldForge",MessageBoxButton.YesNo)==MessageBoxResult.Yes)await Task.Run(Library.Demo);await File.WriteAllTextAsync(marker,"1");await vm.Load();}
       await vm.Run(vm.AutoBackup);
       backupTimer=new System.Windows.Threading.DispatcherTimer { Interval=TimeSpan.FromMinutes(15) };
       backupTimer.Tick+=async(_,_)=>{backupTimer.Stop();try{await vm.Run(vm.AutoBackup);}finally{if(!Dispatcher.HasShutdownStarted)backupTimer.Start();}};
       backupTimer.Start();
    }catch(Exception exc){MessageBox.Show(exc.GetBaseException().Message,"Запуск WorldForge");Shutdown(1);}
 }
 protected override void OnExit(ExitEventArgs e){backupTimer?.Stop();instance?.Dispose();base.OnExit(e);}
}