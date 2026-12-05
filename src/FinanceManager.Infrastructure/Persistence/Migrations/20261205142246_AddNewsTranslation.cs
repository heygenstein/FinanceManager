using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FinanceManager.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddNewsTranslation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "language",
                table: "news_articles",
                type: "character varying(8)",
                maxLength: 8,
                nullable: false,
                defaultValue: "tr");

            migrationBuilder.AddColumn<bool>(
                name: "needs_translation",
                table: "news_articles",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "original_title",
                table: "news_articles",
                type: "character varying(400)",
                maxLength: 400,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "ix_news_articles_needs_translation",
                table: "news_articles",
                column: "needs_translation",
                filter: "needs_translation");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_news_articles_needs_translation",
                table: "news_articles");

            migrationBuilder.DropColumn(
                name: "language",
                table: "news_articles");

            migrationBuilder.DropColumn(
                name: "needs_translation",
                table: "news_articles");

            migrationBuilder.DropColumn(
                name: "original_title",
                table: "news_articles");
        }
    }
}
