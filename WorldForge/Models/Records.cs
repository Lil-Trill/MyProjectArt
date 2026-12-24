namespace WorldForge.Models;

public enum Kind { World, Category, Card, Document, Section, Event, Scene }
public sealed class Entry
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Kind Kind { get; set; }
    public Guid? WorldId { get; set; }
    public Guid? ParentId { get; set; }
    public string Name { get; set; } = "";
    public string Summary { get; set; } = "";
    public string Body { get; set; } = "";
    public string Tags { get; set; } = "";
    public string Notes { get; set; } = "";
    public string Type { get; set; } = "";
    public string Canon { get; set; } = "В разработке";
    public string Stage { get; set; } = "Идея";
    public string Attributes {get;set;}="[]";
    public string Fields { get; set; } = "";
    public string Banner{get;set;}="";
    public double CropX{get;set;}=.5;
    public double CropY{get;set;}=.5;
    public double CropZoom{get;set;}=1;
    public long? BirthYear{get;set;}
    public string Calendar{get;set;}="";
    public string Tint{get;set;}="#C9A96E";
    public string Symbol{get;set;}="Категория";
    public string Cover { get; set; } = "";
    public string FilePath { get; set; } = "";
    public string Original { get; set; } = "";
    public long Size { get; set; }
    public long? StartYear { get; set; }
    public long? EndYear { get; set; }
    public int Position { get; set; }
    public bool Favorite { get; set; }
    public bool Deleted { get; set; }
    public DateTime Created { get; set; } = DateTime.UtcNow;
    public DateTime Modified { get; set; } = DateTime.UtcNow;
    public Entry Copy() => (Entry)MemberwiseClone();
    [System.ComponentModel.DataAnnotations.Schema.NotMapped] public string Metrics {get;set;}="";
    [System.ComponentModel.DataAnnotations.Schema.NotMapped] public double PosterHeight {get;set;}=119;
    public string Label => Kind switch { Kind.World=>"Вселенная", Kind.Category=>"Категория", Kind.Document=>Path.GetExtension(Original).TrimStart('.').ToUpperInvariant(), Kind.Section=>"Раздел", Kind.Event=>"Событие", Kind.Scene=>"Сцена", _=>Type };
    public override string ToString() => Name;
}
public sealed class Link
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid Source { get; set; }
    public Guid Target { get; set; }
    public string Color{get;set;}="#C9A96E";
    public string Description{get;set;}="";
    public string Direction{get;set;}="Прямая";
    public string Relation { get; set; } = "Связано с";
}
