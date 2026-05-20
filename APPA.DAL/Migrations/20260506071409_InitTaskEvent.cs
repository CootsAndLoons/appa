using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace APPA.DAL.Migrations
{
    /// <inheritdoc />
    public partial class InitTaskEvent : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Taskitems_AspNetUsers_UserId",
                table: "Taskitems");

            migrationBuilder.DropPrimaryKey(
                name: "PK_Taskitems",
                table: "Taskitems");

            migrationBuilder.RenameTable(
                name: "Taskitems",
                newName: "TaskEvent");

            migrationBuilder.RenameIndex(
                name: "IX_Taskitems_UserId",
                table: "TaskEvent",
                newName: "IX_TaskEvent_UserId");

            migrationBuilder.Sql(
    @"ALTER TABLE ""TaskEvent""
      ALTER COLUMN ""When"" TYPE timestamp with time zone
      USING ""When""::timestamp with time zone;"
);

            migrationBuilder.AddPrimaryKey(
                name: "PK_TaskEvent",
                table: "TaskEvent",
                column: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_TaskEvent_AspNetUsers_UserId",
                table: "TaskEvent",
                column: "UserId",
                principalTable: "AspNetUsers",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_TaskEvent_AspNetUsers_UserId",
                table: "TaskEvent");

            migrationBuilder.DropPrimaryKey(
                name: "PK_TaskEvent",
                table: "TaskEvent");

            migrationBuilder.RenameTable(
                name: "TaskEvent",
                newName: "Taskitems");

            migrationBuilder.RenameIndex(
                name: "IX_TaskEvent_UserId",
                table: "Taskitems",
                newName: "IX_Taskitems_UserId");

            migrationBuilder.AlterColumn<string>(
                name: "When",
                table: "Taskitems",
                type: "text",
                nullable: true,
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone");

            migrationBuilder.AddPrimaryKey(
                name: "PK_Taskitems",
                table: "Taskitems",
                column: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Taskitems_AspNetUsers_UserId",
                table: "Taskitems",
                column: "UserId",
                principalTable: "AspNetUsers",
                principalColumn: "Id");
        }
    }
}
