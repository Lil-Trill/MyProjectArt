using System.Text.Json;
using System.Windows;
using System.Windows.Media;
namespace WorldForge.Services;
public sealed class Preferences
{
 public int FontSize{get;set;}=14;
 public bool Animate{get;set;}=true;
 public int AutosaveSeconds{get;set;}=30;
 public bool Light{get;set;}
 public double Width{get;set;}=210;
 public string Accent{get;set;}="#C9A96E";
 public int BackupDays{get;set;}=7;
 public string BackupFolder{get;set;}="";
 public DateTime LastBackup{get;set;}
 public static Preferences Read(Library lib)=>File.Exists(lib.Resolve("Settings/interface.json"))?JsonSerializer.Deserialize<Preferences>(File.ReadAllText(lib.Resolve("Settings/interface.json")))??new():new();
 public void Write(Library lib){string path=lib.Resolve("Settings/interface.json");File.WriteAllText(path+".tmp",JsonSerializer.Serialize(this));File.Move(path+".tmp",path,true);}
 public void Apply(){Application.Current.Resources["BodyFontSize"]=(double)FontSize;Application.Current.Resources["Animate"]=Animate;string[] colors=Light?["#F4F2EF","#FBFAF7","#FFFFFF","#E8E4DA","#222632","#596477","#D1CCBF"]:["#111318","#171A21","#1E222B","#282E39","#E8E8EA","#9CA3AF","#303641"];int i=0;foreach(var key in new[]{"Ground","Panel","Card","Hover","Ink","Muted","Line"})Application.Current.Resources[key]=new SolidColorBrush((Color)ColorConverter.ConvertFromString(colors[i++]));Application.Current.Resources["Gold"]=new SolidColorBrush((Color)ColorConverter.ConvertFromString(Accent));}
}