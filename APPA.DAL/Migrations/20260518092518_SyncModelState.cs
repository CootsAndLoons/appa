using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace APPA.DAL.Migrations
{
    /// <inheritdoc />
    public partial class SyncModelState : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                @"ALTER TABLE ""Taskitems"" ADD COLUMN IF NOT EXISTS ""Embedding"" real[]");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Embedding",
                table: "Taskitems");
        }
    }
}
