using System.Security.Cryptography;
using WorldForge.Models;

namespace WorldForge.Services;

public sealed record DocumentVersion(string FileName, DateTime Written, long Bytes)
{
    public override string ToString() => $"{Written:dd.MM.yyyy HH:mm:ss} · {Bytes:N0} байт";
}

public sealed partial class Library
{
    private string VersionsDirectory(Entry entry) => Resolve($"Storage/Worlds/{entry.WorldId}/Versions/{entry.Id}");

    public IReadOnlyList<DocumentVersion> Versions(Entry entry)
    {
        var folder = VersionsDirectory(entry);
        if (!Directory.Exists(folder)) return [];
        return new DirectoryInfo(folder).EnumerateFiles()
            .Where(file => file.Extension.Equals(Path.GetExtension(entry.FilePath), StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(file => file.LastWriteTimeUtc)
            .Select(file => new DocumentVersion(file.Name, file.LastWriteTime, file.Length)).ToList();
    }

    public async Task CaptureVersion(Entry entry)
    {
        var source = Openable(entry);
        var folder = VersionsDirectory(entry);
        Directory.CreateDirectory(folder);
        await using var input = File.OpenRead(source);
        var digest = Convert.ToHexString(await SHA256.HashDataAsync(input));
        if (Directory.EnumerateFiles(folder, "*-" + digest + Path.GetExtension(source)).Any()) return;
        var name = DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fffffff") + "-" + digest + Path.GetExtension(source);
        var temporary = Path.Combine(folder, Guid.NewGuid() + ".tmp");
        try
        {
            input.Position = 0;
            await using (var output = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, true))
                await input.CopyToAsync(output);
            File.Move(temporary, Path.Combine(folder, name));
        }
        finally { File.Delete(temporary); }
    }

    public async Task RestoreVersion(Entry entry, DocumentVersion version)
    {
        if (!Versions(entry).Any(item => item.FileName == version.FileName)) throw new IOException("Версия отсутствует.");
        var file = Openable(entry);
        var temporary = Path.Combine(Path.GetDirectoryName(file)!, Guid.NewGuid() + Path.GetExtension(file));
        await CaptureVersion(entry);
        try
        {
            await using (var input = File.OpenRead(Path.Combine(VersionsDirectory(entry), version.FileName)))
            await using (var output = File.Create(temporary)) await input.CopyToAsync(output);
            var revised = entry.Copy();
            revised.Body = await Extract(temporary);
            revised.Size = new FileInfo(temporary).Length;
            File.Move(temporary, file, true);
            await Save(revised);
        }
        finally { File.Delete(temporary); }
    }
}