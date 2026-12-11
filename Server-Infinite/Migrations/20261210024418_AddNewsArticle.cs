using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ServerInfinite.Migrations
{
    /// <inheritdoc />
    public partial class AddNewsArticle : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "exvs2ob_news_article",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Category = table.Column<string>(type: "TEXT", maxLength: 32, nullable: false),
                    PublishedAt = table.Column<ulong>(type: "INTEGER", nullable: false),
                    IsEnabled = table.Column<bool>(type: "INTEGER", nullable: false),
                    TitleZhHans = table.Column<string>(type: "TEXT", nullable: false),
                    TitleZhHant = table.Column<string>(type: "TEXT", nullable: false),
                    TitleZhHantTw = table.Column<string>(type: "TEXT", nullable: false),
                    TitleJa = table.Column<string>(type: "TEXT", nullable: false),
                    TitleEn = table.Column<string>(type: "TEXT", nullable: false),
                    BodyZhHans = table.Column<string>(type: "TEXT", nullable: false),
                    BodyZhHant = table.Column<string>(type: "TEXT", nullable: false),
                    BodyZhHantTw = table.Column<string>(type: "TEXT", nullable: false),
                    BodyJa = table.Column<string>(type: "TEXT", nullable: false),
                    BodyEn = table.Column<string>(type: "TEXT", nullable: false),
                    CreateTime = table.Column<DateTime>(type: "TEXT", nullable: false),
                    UpdateTime = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_exvs2ob_news_article", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_exvs2ob_news_article_Category_PublishedAt",
                table: "exvs2ob_news_article",
                columns: new[] { "Category", "PublishedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_exvs2ob_news_article_Id",
                table: "exvs2ob_news_article",
                column: "Id");

            migrationBuilder.CreateIndex(
                name: "IX_exvs2ob_news_article_PublishedAt",
                table: "exvs2ob_news_article",
                column: "PublishedAt");
        }


        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "exvs2ob_news_article");
        }
    }
}
