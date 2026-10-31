using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ShopProject.Web.Migrations;

public partial class AddShopBotConversations : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(name: "ShopBotConversations", columns: table => new
        {
            Id = table.Column<int>(type: "int", nullable: false).Annotation("SqlServer:Identity", "1, 1"),
            UserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
            AnonymousKey = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
            CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
            UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
        }, constraints: table => { table.PrimaryKey("PK_ShopBotConversations", x => x.Id); });
        migrationBuilder.CreateTable(name: "ShopBotMessages", columns: table => new
        {
            Id = table.Column<int>(type: "int", nullable: false).Annotation("SqlServer:Identity", "1, 1"),
            ConversationId = table.Column<int>(type: "int", nullable: false),
            Role = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
            Content = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
            CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
        }, constraints: table => { table.PrimaryKey("PK_ShopBotMessages", x => x.Id); table.ForeignKey("FK_ShopBotMessages_ShopBotConversations_ConversationId", x => x.ConversationId, "ShopBotConversations", "Id", onDelete: ReferentialAction.Cascade); });
        migrationBuilder.CreateIndex(name: "IX_ShopBotConversations_AnonymousKey", table: "ShopBotConversations", column: "AnonymousKey");
        migrationBuilder.CreateIndex(name: "IX_ShopBotConversations_UserId_UpdatedAt", table: "ShopBotConversations", columns: new[] { "UserId", "UpdatedAt" });
        migrationBuilder.CreateIndex(name: "IX_ShopBotMessages_ConversationId_CreatedAt", table: "ShopBotMessages", columns: new[] { "ConversationId", "CreatedAt" });
    }
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "ShopBotMessages");
        migrationBuilder.DropTable(name: "ShopBotConversations");
    }
}
