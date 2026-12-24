using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
namespace WorldForge.Data;
[DbContext(typeof(LibraryDb)),Migration("202612240003_Presentation")]
public sealed class PresentationMigration:Migration
{
 protected override void Up(MigrationBuilder m)
 {
    m.Sql("""
    ALTER TABLE Entries ADD COLUMN Banner TEXT NOT NULL DEFAULT '';
    ALTER TABLE Entries ADD COLUMN CropX REAL NOT NULL DEFAULT 0.5;
    ALTER TABLE Entries ADD COLUMN CropY REAL NOT NULL DEFAULT 0.5;
    ALTER TABLE Entries ADD COLUMN CropZoom REAL NOT NULL DEFAULT 1;
    ALTER TABLE Entries ADD COLUMN BirthYear INTEGER;
    ALTER TABLE Entries ADD COLUMN Calendar TEXT NOT NULL DEFAULT '';
    ALTER TABLE Entries ADD COLUMN Tint TEXT NOT NULL DEFAULT '#C9A96E';
    ALTER TABLE Entries ADD COLUMN Symbol TEXT NOT NULL DEFAULT 'Категория';
    ALTER TABLE Links ADD COLUMN Color TEXT NOT NULL DEFAULT '#C9A96E';
    ALTER TABLE Links ADD COLUMN Description TEXT NOT NULL DEFAULT '';
    ALTER TABLE Links ADD COLUMN Direction TEXT NOT NULL DEFAULT 'Прямая';
    """);
 }
 protected override void Down(MigrationBuilder m)=>throw new NotSupportedException();
}