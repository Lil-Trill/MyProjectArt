using WorldForge.Models;
using WorldForge.Views;
using System.Windows;
namespace WorldForge.ViewModels;
public sealed partial class Workspace
{
 private async Task EditText(Entry e)
 {
    var path=library.Openable(e);var timestamp=File.GetLastWriteTimeUtc(path);var text=await File.ReadAllTextAsync(path);
    var folder=library.Resolve("Settings/Drafts");Directory.CreateDirectory(folder);var draft=Path.Combine(folder,e.Id+".txt");
    if(File.Exists(draft)&&MessageBox.Show("Открыть сохранённый черновик?","Редактор",MessageBoxButton.YesNo)==MessageBoxResult.Yes)text=await File.ReadAllTextAsync(draft);
    var gate=new SemaphoreSlim(1);bool closing=false;
    async Task SaveDraft(string content){await gate.WaitAsync();try{if(closing)return;await File.WriteAllTextAsync(draft+".tmp",content);File.Move(draft+".tmp",draft,true);}finally{gate.Release();}}
    var editor=new DocumentEditor(e.Name,text,prefs.AutosaveSeconds,SaveDraft);bool commit=editor.ShowDialog()==true;closing=true;await gate.WaitAsync();
    try{
       if(commit){
          if(File.GetLastWriteTimeUtc(path)!=timestamp&&MessageBox.Show("Документ изменён другим приложением. Сохранить поверх новой версии?","Редактор",MessageBoxButton.YesNo)!=MessageBoxResult.Yes){await File.WriteAllTextAsync(draft,editor.Text);return;}
          await Snapshot(e);await File.WriteAllTextAsync(path+".tmp",editor.Text);File.Move(path+".tmp",path,true);await UpdateFile(e);
       }
       File.Delete(draft);
    }finally{gate.Release();}
 }
}