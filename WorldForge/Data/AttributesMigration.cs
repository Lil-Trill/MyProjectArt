using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
namespace WorldForge.Data;
[DbContext(typeof(LibraryDb)), Migration("202612240002_Attributes")]
public sealed class AttributesMigration:Migration
{
 protected override void Up(MigrationBuilder m)=>m.Sql("ALTER TABLE Entries ADD COLUMN Attributes TEXT NOT NULL DEFAULT '[]'");
 protected override void Down(MigrationBuilder m)=>throw new NotSupportedException();
}