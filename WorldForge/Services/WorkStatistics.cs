using System.Text.RegularExpressions;
using WorldForge.Models;
namespace WorldForge.Services;

public sealed record WorkStatistics(int Scenes, int Complete, long Words)
{
    public static WorkStatistics Calculate(Guid root, IEnumerable<Entry> records, IEnumerable<Link> links)
    {
        var entries = records.ToDictionary(e => e.Id);
        var children = entries.Values.ToLookup(e => e.ParentId);
        var relationships = links.SelectMany(l => new[]{(l.Source, l.Target),(l.Target,l.Source)})
            .ToLookup(pair => pair.Item1, pair => pair.Item2);
        var counted = new HashSet<Guid>();
        var pending = new Stack<Guid>();
        pending.Push(root);
        int scenes = 0, complete = 0;
        long words = 0;
        while (pending.TryPop(out var id))
        {
            if (!counted.Add(id) || !entries.TryGetValue(id, out var item) || !Library.Visible(item,entries)) continue;
            if (item.Kind == Kind.Scene) { scenes++; if (item.Stage == "Завершено") complete++; }
            // Текст документа уже включает текст автоматически выделенных разделов.
            if (item.Kind != Kind.Section || !entries.TryGetValue(item.ParentId ?? Guid.Empty,out var parent) || parent.Kind != Kind.Document)
                words += Regex.Count(item.Body, @"[\p{L}\p{N}]+(?:[-’'][\p{L}\p{N}]+)*");
            if (item.Kind == Kind.Document) continue;
            foreach (var child in children[id]) pending.Push(child.Id);
            foreach (var linked in relationships[id])
                if (entries.TryGetValue(linked,out var material) && material.Kind == Kind.Document) pending.Push(linked);
        }
        return new(scenes,complete,words);
    }
    public override string ToString() => $"Сцен завершено {Complete} из {Scenes} · Слов в доступном тексте {Words:N0}";
}