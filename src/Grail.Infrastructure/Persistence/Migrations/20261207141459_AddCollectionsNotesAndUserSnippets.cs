using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Grail.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddCollectionsNotesAndUserSnippets : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_RecentlyViewed_EntityKind_Slug",
                table: "RecentlyViewed");

            migrationBuilder.DropIndex(
                name: "IX_Bookmarks_EntityKind_Slug",
                table: "Bookmarks");

            migrationBuilder.AddColumn<string>(
                name: "OwnerKey",
                table: "RecentlyViewed",
                type: "TEXT",
                maxLength: 64,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<DateTime>(
                name: "CreatedUtc",
                table: "CodeSnippets",
                type: "TEXT",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.AddColumn<bool>(
                name: "IsUserCreated",
                table: "CodeSnippets",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "OwnerKey",
                table: "CodeSnippets",
                type: "TEXT",
                maxLength: 64,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<DateTime>(
                name: "UpdatedUtc",
                table: "CodeSnippets",
                type: "TEXT",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.AddColumn<int>(
                name: "CollectionId",
                table: "Bookmarks",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Notes",
                table: "Bookmarks",
                type: "TEXT",
                maxLength: 500,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "OwnerKey",
                table: "Bookmarks",
                type: "TEXT",
                maxLength: 64,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<DateTime>(
                name: "UpdatedUtc",
                table: "Bookmarks",
                type: "TEXT",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.CreateTable(
                name: "BookmarkCollections",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Name = table.Column<string>(type: "TEXT", maxLength: 80, nullable: false),
                    Description = table.Column<string>(type: "TEXT", maxLength: 240, nullable: false),
                    ColorTag = table.Column<string>(type: "TEXT", maxLength: 24, nullable: false),
                    OwnerKey = table.Column<string>(type: "TEXT", maxLength: 64, nullable: false),
                    CreatedUtc = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BookmarkCollections", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_RecentlyViewed_OwnerKey_EntityKind_Slug",
                table: "RecentlyViewed",
                columns: new[] { "OwnerKey", "EntityKind", "Slug" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Bookmarks_CollectionId",
                table: "Bookmarks",
                column: "CollectionId");

            migrationBuilder.CreateIndex(
                name: "IX_Bookmarks_OwnerKey_EntityKind_Slug",
                table: "Bookmarks",
                columns: new[] { "OwnerKey", "EntityKind", "Slug" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_BookmarkCollections_OwnerKey_Name",
                table: "BookmarkCollections",
                columns: new[] { "OwnerKey", "Name" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Bookmarks_BookmarkCollections_CollectionId",
                table: "Bookmarks",
                column: "CollectionId",
                principalTable: "BookmarkCollections",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Bookmarks_BookmarkCollections_CollectionId",
                table: "Bookmarks");

            migrationBuilder.DropTable(
                name: "BookmarkCollections");

            migrationBuilder.DropIndex(
                name: "IX_RecentlyViewed_OwnerKey_EntityKind_Slug",
                table: "RecentlyViewed");

            migrationBuilder.DropIndex(
                name: "IX_Bookmarks_CollectionId",
                table: "Bookmarks");

            migrationBuilder.DropIndex(
                name: "IX_Bookmarks_OwnerKey_EntityKind_Slug",
                table: "Bookmarks");

            migrationBuilder.DropColumn(
                name: "OwnerKey",
                table: "RecentlyViewed");

            migrationBuilder.DropColumn(
                name: "CreatedUtc",
                table: "CodeSnippets");

            migrationBuilder.DropColumn(
                name: "IsUserCreated",
                table: "CodeSnippets");

            migrationBuilder.DropColumn(
                name: "OwnerKey",
                table: "CodeSnippets");

            migrationBuilder.DropColumn(
                name: "UpdatedUtc",
                table: "CodeSnippets");

            migrationBuilder.DropColumn(
                name: "CollectionId",
                table: "Bookmarks");

            migrationBuilder.DropColumn(
                name: "Notes",
                table: "Bookmarks");

            migrationBuilder.DropColumn(
                name: "OwnerKey",
                table: "Bookmarks");

            migrationBuilder.DropColumn(
                name: "UpdatedUtc",
                table: "Bookmarks");

            migrationBuilder.CreateIndex(
                name: "IX_RecentlyViewed_EntityKind_Slug",
                table: "RecentlyViewed",
                columns: new[] { "EntityKind", "Slug" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Bookmarks_EntityKind_Slug",
                table: "Bookmarks",
                columns: new[] { "EntityKind", "Slug" },
                unique: true);
        }
    }
}
