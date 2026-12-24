using Microsoft.EntityFrameworkCore;
using Microsoft.Data.Sqlite;
using WorldForge.Data;
using WorldForge.Models;

namespace WorldForge.Services;
public sealed partial class Library
{
    public string Root { get; }
    public string Database => Path.Combine(Root,"Database","worldforge.db");
    private readonly DbContextOptions<LibraryDb> options;
    public Library(string root)
    {
        Root = Path.GetFullPath(root);
        options = new DbContextOptionsBuilder<LibraryDb>().UseSqlite(new SqliteConnectionStringBuilder { DataSource=Database, ForeignKeys=true, Pooling=false }.ToString()).Options;
    }
    private LibraryDb Open() => new(options);
    public async Task Initialize()
    {
        foreach(var folder in new[]{"Database","Storage/Worlds","Thumbnails","Backups","Logs","Settings"})
            Directory.CreateDirectory(Path.Combine(Root,folder));
        await using var db=Open();
        await db.Database.MigrateAsync();
    }
    public async Task<List<Entry>> All()
    {
        await using var db=Open();
        return await db.Entries.AsNoTracking().ToListAsync();
    }
    public async Task Save(Entry e)
    {
        if(string.IsNullOrWhiteSpace(e.Name)) throw new InvalidOperationException("Введите название.");
        if(e.EndYear < e.StartYear) throw new InvalidOperationException("Конец периода предшествует началу.");
        await using var db=Open();
        await using var tx=await db.Database.BeginTransactionAsync();
        if(e.Kind!=Kind.World)
        {
            var id=e.ParentId;
            var seen=new HashSet<Guid>{e.Id};
            while(id.HasValue)
            {
                if(!seen.Add(id.Value)) throw new InvalidOperationException("Циклическая вложенность запрещена.");
                var parent=await db.Entries.AsNoTracking().SingleAsync(p=>p.Id==id.Value);
                if(parent.Deleted || (parent.WorldId??parent.Id)!=e.WorldId) throw new InvalidOperationException("Недоступный родитель.");
                if(parent.Kind==Kind.World) break;
                id=parent.ParentId;
            }
            if(id!=e.WorldId || id==null) throw new InvalidOperationException("Выберите вселенную.");
        }
        var fresh=!await db.Entries.AnyAsync(p=>p.Id==e.Id);
        e.Modified=DateTime.UtcNow;
        if(fresh) db.Add(e); else db.Update(e);
        await db.SaveChangesAsync();
        if(fresh && e.Kind==Kind.World)
        {
            foreach(var name in Catalog.Categories)
                db.Add(new Entry{Kind=Kind.Category,WorldId=e.Id,ParentId=e.Id,Name=name});
            await db.SaveChangesAsync();
        }
        await tx.CommitAsync();
    }
    public async Task<List<Link>> Links()
    {
        await using var db=Open();
        return await db.Links.AsNoTracking().ToListAsync();
    }
    public async Task Connect(Entry a,Entry b,string relation,string color="#C9A96E",string description="",string direction="Прямая")
    {
        if(a.Id==b.Id || a.WorldId!=b.WorldId || string.IsNullOrWhiteSpace(relation)) throw new InvalidOperationException("Выберите две разные записи одной вселенной и тип связи.");
        await using var db=Open();
        db.Add(new Link{Source=a.Id, Target=b.Id,Relation=relation.Trim(),Color=color,Description=description,Direction=direction});
        await db.SaveChangesAsync();
    }
    public async Task Disconnect(Guid id)
    {
        await using var db=Open();
        await db.Links.Where(x=>x.Id==id).ExecuteDeleteAsync();
    }
    public async Task Demo()
    {
        var world=new Entry{Kind=Kind.World,Name="Элизион",Summary="Древняя космическая цивилизация долгоживущих сверхлюдей, построившая аристократическую республику после разрушительной гражданской войны."};
        await using var db=Open();await using var tx=await db.Database.BeginTransactionAsync();
        db.Add(world);await db.SaveChangesAsync();
        var categories=Catalog.Categories.Select(n=>new Entry{Kind=Kind.Category,Name=n,WorldId=world.Id,ParentId=world.Id}).ToDictionary(x=>x.Name);
        db.AddRange(categories.Values);await db.SaveChangesAsync();
        var people=new List<Entry>();
        foreach(var (name,summary) in new[]{("Ливия","Молодая аристократка, изучающая дипломатию и межцивилизационные отношения. Интеллектуально одарена, физически значительно слабее большинства сородичей."),("Марк","Близкий друг Ливии с юности. Физически одарённый элизионец, предпочитающий практические занятия."),("Октавия","Двоюродная сестра и соперница Ливии."),("Кассиан","Молодой элизионец, связанный с военной сюжетной линией.")})
        {
            var person=new Entry{Kind=Kind.Card,Type="Персонаж",Name=name,Summary=summary,WorldId=world.Id,ParentId=categories["Персонажи"].Id,Fields=Catalog.Fields("Персонаж")};
            db.Add(person); people.Add(person);
        }
        await db.SaveChangesAsync();db.Add(new Link{Source=people[1].Id,Target=people[0].Id,Relation="Друг"});db.Add(new Link{Source=people[2].Id,Target=people[0].Id,Relation="Соперница"});
        foreach(var name in "Детство и образование Ливии|Трункунсианская арка|Великое Посольство|Передовая|Поход Эгиды".Split('|'))
            db.Add(new Entry{Kind=Kind.Card,Type="Сюжетная арка",Name=name,WorldId=world.Id,ParentId=categories["Сюжетные арки"].Id,Fields=Catalog.Fields("Сюжетная арка")});
        await db.SaveChangesAsync();await tx.CommitAsync();
    }
    public static bool Visible(Entry e,IReadOnlyDictionary<Guid,Entry> index)
    {
        var seen=new HashSet<Guid>();
        while(!e.Deleted && seen.Add(e.Id))
        {
            if(e.ParentId==null) return true;
            if(!index.TryGetValue(e.ParentId.Value,out var next)) return false;
            e=next;
        }
        return false;
    }
}