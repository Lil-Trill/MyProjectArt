using WorldForge.Models;
using WorldForge.Views;
namespace WorldForge.ViewModels;
public sealed partial class Workspace
{
 private async Task Characteristics(Entry entry)
 {
    var values=AttributeValue.Read(entry);var form=new Form("Характеристики");
    var choices=values.Select(v=>v.Name).Prepend("Добавить характеристику").ToArray();
    var pick=form.Choose("Характеристика",choices,choices[0]);var type=form.Choose("Тип нового поля",AttributeValue.Types,AttributeValue.Types[0]);
    var remove=form.Choose("Действие",new[]{"Редактировать","Удалить"},"Редактировать");
    if(form.ShowDialog()!=true)return;
    var index=pick.SelectedIndex-1;
    if(remove.SelectedIndex==1){if(index<0)return;values.RemoveAt(index);}
    else
    {
       var field=index<0?new AttributeValue{Type=(string)type.SelectedItem}:values[index];
       var edit=new Form(field.Type);var name=edit.Text("Название",field.Name);
       var options=field.Type=="Список"?edit.Text("Варианты через |",field.Options):null;
       Func<string> read;
       if(field.Type=="Ссылка на карточку"){var cards=all.Where(e=>e.Kind==Kind.Card&&e.WorldId==entry.WorldId&&!e.Deleted).ToList();var box=edit.Choose("Карточка",cards,cards.FirstOrDefault(e=>e.Id.ToString()==field.Value)??cards.FirstOrDefault());read=()=>((Entry?)box.SelectedItem)?.Id.ToString()??"";}
       else if(field.Type=="Да / нет"){var box=edit.Choose("Значение",new[]{"Да","Нет"},field.Value=="Да"?"Да":"Нет");read=()=>(string)box.SelectedItem;}
       else if(options!=null){var opts=field.Options.Split('|');var box=edit.Choose("Значение",opts,field.Value);options.TextChanged+=(_,_)=>{box.ItemsSource=options.Text.Split('|');box.SelectedIndex=0;};read=()=>box.SelectedItem?.ToString()??"";}
       else{var text=edit.Text("Значение",field.Value,field.Type=="Многострочный текст");read=()=>text.Text;}
       if(edit.ShowDialog()!=true)return;field.Name=name.Text.Trim();field.Options=options?.Text??"";field.Value=read();if(index<0)values.Add(field);
    }
    var draft=entry.Copy();AttributeValue.Store(draft,values);await library.Save(draft);
 }
}