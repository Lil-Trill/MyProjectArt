using System.Globalization;
using System.Text.Json;
namespace WorldForge.Models;
public sealed class AttributeValue
{
 public string Name{get;set;}="";
 public string Type{get;set;}="Текст";
 public string Value{get;set;}="";
 public string Options{get;set;}="";
 public static string[] Types=>["Текст","Число","Дата","Многострочный текст","Список","Да / нет","Ссылка на карточку"];
 public static List<AttributeValue> Read(Entry entry)=>JsonSerializer.Deserialize<List<AttributeValue>>(entry.Attributes)??[];
 public static void Store(Entry entry,List<AttributeValue> values)
 {
    foreach(var field in values)
    {
       if(string.IsNullOrWhiteSpace(field.Name))throw new FormatException("Введите название характеристики.");
       if(field.Type=="Число"&&field.Value.Length>0&&!decimal.TryParse(field.Value,out _))throw new FormatException("Требуется число.");
       if(field.Type=="Дата"&&field.Value.Length>0&&!DateOnly.TryParse(field.Value,CultureInfo.CurrentCulture,out _))throw new FormatException("Требуется дата.");
       if(field.Type=="Список"&&field.Value.Length>0&&!field.Options.Split('|').Contains(field.Value))throw new FormatException("Значение отсутствует в списке.");
    }
    entry.Attributes=JsonSerializer.Serialize(values,new JsonSerializerOptions{Encoder=System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping});
 }
}