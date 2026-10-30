using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using ShopProject.Web.Data;

#nullable disable
namespace ShopProject.Web.Migrations;

[DbContext(typeof(ApplicationDbContext))]
[Migration("20261029150000_AddSupportTicketAttachments")]
public partial class AddSupportTicketAttachments : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "SupportTicketAttachments",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false).Annotation("SqlServer:Identity", "1, 1"),
                SupportTicketMessageId = table.Column<int>(type: "int", nullable: false),
                StorageName = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                ContentType = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                DisplayName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                Length = table.Column<long>(type: "bigint", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_SupportTicketAttachments", x => x.Id);
                table.ForeignKey("FK_SupportTicketAttachments_SupportTicketMessages_SupportTicketMessageId", x => x.SupportTicketMessageId, "SupportTicketMessages", "Id", onDelete: ReferentialAction.Cascade);
            });
        migrationBuilder.CreateIndex(name: "IX_SupportTicketAttachments_SupportTicketMessageId", table: "SupportTicketAttachments", column: "SupportTicketMessageId");
    }
    protected override void Down(MigrationBuilder migrationBuilder) => migrationBuilder.DropTable(name: "SupportTicketAttachments");
}
