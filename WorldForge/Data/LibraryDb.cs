using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using WorldForge.Models;

namespace WorldForge.Data;
public sealed class LibraryDb(DbContextOptions<LibraryDb> options) : DbContext(options)
{
    public DbSet<Entry> Entries => Set<Entry>();
    public DbSet<Link> Links => Set<Link>();
}
[DbContext(typeof(LibraryDb)), Migration("202612240001_Library")]
public sealed class InitialLibrary : Migration
{
    protected override void Up(MigrationBuilder m) => m.Sql("""
        CREATE TABLE Entries (
        Id TEXT PRIMARY KEY, Kind INTEGER NOT NULL, WorldId TEXT REFERENCES Entries(Id), ParentId TEXT REFERENCES Entries(Id),
        Name TEXT NOT NULL, Summary TEXT NOT NULL, Body TEXT NOT NULL, Tags TEXT NOT NULL, Notes TEXT NOT NULL,
        Type TEXT NOT NULL, Canon TEXT NOT NULL, Stage TEXT NOT NULL, Fields TEXT NOT NULL, Cover TEXT NOT NULL,
        FilePath TEXT NOT NULL, Original TEXT NOT NULL, Size INTEGER NOT NULL, StartYear INTEGER, EndYear INTEGER,
        Position INTEGER NOT NULL, Favorite INTEGER NOT NULL, Deleted INTEGER NOT NULL, Created TEXT NOT NULL, Modified TEXT NOT NULL);
        CREATE INDEX ix_entries_parent ON Entries(ParentId);
        CREATE TABLE Links (Id TEXT PRIMARY KEY, Source TEXT NOT NULL REFERENCES Entries(Id), Target TEXT NOT NULL REFERENCES Entries(Id), Relation TEXT NOT NULL, UNIQUE(Source,Target,Relation));
        """);
    protected override void Down(MigrationBuilder m) => throw new NotSupportedException();
}
