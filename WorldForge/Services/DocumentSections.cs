using System.Text;
using Microsoft.EntityFrameworkCore;
using WorldForge.Models;
namespace WorldForge.Services;

public sealed partial class Library
{
    public List<Entry> PreviewSections(Entry document)
    {
        var sections=new List<Entry>();
        var body=new StringBuilder();
        void Finish(){if(sections.Count>0)sections[^1].Body=body.ToString().TrimEnd();body.Clear();}
        foreach(var (style,text) in Paragraphs(Openable(document)))
        {
            if(text.Trim().Length>0 && new[]{"Heading1","Heading2","Heading3"}.Contains(style,StringComparer.OrdinalIgnoreCase))
            {
                Finish();
                sections.Add(new Entry{ParentId=document.Id,WorldId=document.WorldId,Kind=Kind.Section,Name=text.Trim(),Position=sections.Count+1});
            }
            else if(sections.Count>0) body.AppendLine(text);
        }
        Finish();
        return sections;
    }

    public async Task SaveSections(Entry document,IReadOnlyList<Entry> sections)
    {
        await using var db=Open();
        await using var tx=await db.Database.BeginTransactionAsync();
        if(!await db.Entries.AnyAsync(e=>e.Id==document.Id&&e.Kind==Kind.Document&&!e.Deleted))throw new InvalidOperationException("Документ недоступен.");
        if(sections.Any(s=>s.ParentId!=document.Id||s.WorldId!=document.WorldId||s.Kind!=Kind.Section||string.IsNullOrWhiteSpace(s.Name)))throw new InvalidOperationException("Некорректный раздел документа.");
        db.Entries.AddRange(sections);
        await db.SaveChangesAsync();
        await tx.CommitAsync();
    }
}