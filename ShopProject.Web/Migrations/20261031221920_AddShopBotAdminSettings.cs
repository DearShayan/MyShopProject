using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ShopProject.Web.Migrations
{
    /// <inheritdoc />
    public partial class AddShopBotAdminSettings : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ShopBotAdminSettings",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Enabled = table.Column<bool>(type: "bit", nullable: false),
                    Model = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    SuggestedQuestionsJson = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    MaxMessageLength = table.Column<int>(type: "int", nullable: false),
                    RateLimitPerMinute = table.Column<int>(type: "int", nullable: false),
                    AnonymousRetentionDays = table.Column<int>(type: "int", nullable: false),
                    AuthenticatedRetentionDays = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ShopBotAdminSettings", x => x.Id);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ShopBotAdminSettings");
        }
    }
}
