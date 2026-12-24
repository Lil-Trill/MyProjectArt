using System.IO.Compression;
using System.Xml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using System.Windows.Media.Imaging;
using WorldForge.Models;
namespace WorldForge.Services;
public sealed partial class Library
{
 private static readonly string[] Images=[".jpg",".jpeg",".png",".webp",".bmp"];
 private static readonly string[] Extensions=[..Images,".doc",".docx",".odt",".txt",".rtf",".pdf",".md",".markdown",".mp3",".wav",".mp4"];
 public static bool IsImage(string name)=>Images.Contains(Path.GetExtension(name).ToLowerInvariant());
 public string Resolve(string relative)
 {
    if(Path.IsPathRooted(relative))throw new IOException("Недопустимый путь.");
    var full=Path.GetFullPath(Path.Combine(Root,relative));
    if(!full.StartsWith(Path.TrimEndingDirectorySeparator(Root)+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))throw new IOException("Путь вне библиотеки.");
    return full;
 }
 public async Task<Entry> Import(Entry parent,string path)
 {
    var ext=Path.GetExtension(path).ToLowerInvariant();
    if(!Extensions.Contains(ext))throw new IOException("Неподдерживаемый тип файла: "+ext);
    var item=new Entry{WorldId=parent.WorldId??parent.Id,ParentId=parent.Id,Kind=Kind.Document,Original=Path.GetFileName(path),Name=Path.GetFileNameWithoutExtension(path)};
    string folder=IsImage(path)?"Images":ext==".mp4"?"Video":ext is ".mp3" or ".wav"?"Audio":"Documents";
    item.FilePath=$"Storage/Worlds/{item.WorldId}/{folder}/{item.Id}{ext}";
    var dest=Resolve(item.FilePath);Directory.CreateDirectory(Path.GetDirectoryName(dest)!);
    bool created=false;try{await using(var input=File.OpenRead(path))
    {
       await using var output=new FileStream(dest,FileMode.CreateNew,FileAccess.Write,FileShare.None,81920,true);
       created=true;await input.CopyToAsync(output);item.Size=output.Length;
    }
    item.Body=await Extract(dest);await Save(item);}catch{if(created)File.Delete(dest);throw;}
    return item;
 }
 public static async Task<string> Extract(string path)
 {
    var ext=Path.GetExtension(path).ToLowerInvariant();
    if(ext is ".txt" or ".md" or ".markdown"){using var reader=File.OpenText(path);var buffer=new char[240000];return new string(buffer,0,await reader.ReadBlockAsync(buffer));}
    if(ext!=".docx")return "";
    return await Task.Run(()=>string.Join(Environment.NewLine,Paragraphs(path).Select(x=>x.Text)).Truncate(240000));
 }
 public static List<(string Style,string Text)> Paragraphs(string path)
 {
    using var document=WordprocessingDocument.Open(path,false,new OpenSettings{MaxCharactersInPart=32000000});
    var main=document.MainDocumentPart??throw new InvalidDataException("Отсутствует текст DOCX.");
    var styles=main.StyleDefinitionsPart?.Styles?.Elements<Style>().Where(s=>s.StyleId?.Value!=null).ToDictionary(s=>s.StyleId!.Value!)??new Dictionary<string,Style>();
    string GetStyle(Paragraph p)
    {
       string key=p.ParagraphProperties?.ParagraphStyleId?.Val?.Value??"";var seen=new HashSet<string>();
       while(styles.TryGetValue(key,out var definition)&&seen.Add(key))
       {
          var level=definition.StyleParagraphProperties?.OutlineLevel?.Val?.Value;if(level is >=0 and <=2)return "Heading"+(level+1);
          var name=definition.StyleName?.Val?.Value?.Replace(" ","");
          if(name is not null&&new[]{"Heading1","Heading2","Heading3"}.Contains(name,StringComparer.OrdinalIgnoreCase))return name;
          key=definition.BasedOn?.Val?.Value??"";
       }
       return p.ParagraphProperties?.ParagraphStyleId?.Val?.Value??"";
    }
    return main.Document.Descendants<Paragraph>().Select(p=>(GetStyle(p),p.InnerText)).ToList();
 }
 public BitmapSource Thumbnail(string path)
 {
    var original=Resolve(path);
    var cache=Resolve($"Thumbnails/{Path.GetFileNameWithoutExtension(original)}-{File.GetLastWriteTimeUtc(original).Ticks}.png");
    if(File.Exists(cache)){using var stream=File.OpenRead(cache);return Decode(stream);}
    using var input=File.OpenRead(original);var bitmap=Decode(input);
    var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(bitmap));
    var tmp=cache+"."+Guid.NewGuid();try{using(var output=File.Create(tmp))encoder.Save(output);File.Move(tmp,cache,true);}finally{File.Delete(tmp);}
    return bitmap;
 }
 private static BitmapImage Decode(Stream stream){var b=new BitmapImage();b.BeginInit();b.CacheOption=BitmapCacheOption.OnLoad;b.DecodePixelWidth=640;b.StreamSource=stream;b.EndInit();b.Freeze();return b;}
 public string Openable(Entry e){var path=Resolve(e.FilePath);if(!Extensions.Contains(Path.GetExtension(path).ToLowerInvariant())||!File.Exists(path))throw new IOException("Файл отсутствует или имеет недоступный формат.");return path;}
}
internal static class TextLimit{public static string Truncate(this string text,int length)=>text.Length>length?text[..length]:text;}