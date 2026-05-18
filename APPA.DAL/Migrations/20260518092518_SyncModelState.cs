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
            migrationBuilder.AddColumn<float[]>(
                name: "Embedding",
                table: "Taskitems",
                type: "real[]",
                nullable: true);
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
