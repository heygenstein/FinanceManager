using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FinanceManager.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddNewspaperSections : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "image_url",
                table: "news_articles",
                type: "character varying(600)",
                maxLength: 600,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "section",
                table: "news_articles",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "summary",
                table: "news_articles",
                type: "character varying(400)",
                maxLength: 400,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "ix_news_articles_section_published_at",
                table: "news_articles",
                columns: new[] { "section", "published_at" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_news_articles_section_published_at",
                table: "news_articles");

            migrationBuilder.DropColumn(
                name: "image_url",
                table: "news_articles");

            migrationBuilder.DropColumn(
                name: "section",
                table: "news_articles");

            migrationBuilder.DropColumn(
                name: "summary",
                table: "news_articles");
        }
    }
}
