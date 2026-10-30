using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using ShopProject.Web.Data;

#nullable disable
namespace ShopProject.Web.Migrations;

[DbContext(typeof(ApplicationDbContext))]
[Migration("20261030130000_AddSupportTicketMessageReadStates")]
public partial class AddSupportTicketMessageReadStates : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "SupportTicketMessageReadStates",
            columns: table => new
            {
                SupportTicketMessageId = table.Column<int>(type: "int", nullable: false),
                UserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                ReadAt = table.Column<DateTime>(type: "datetime2", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_SupportTicketMessageReadStates", x => new { x.SupportTicketMessageId, x.UserId });
                table.ForeignKey("FK_SupportTicketMessageReadStates_AspNetUsers_UserId", x => x.UserId, "AspNetUsers", "Id", onDelete: ReferentialAction.Restrict);
                table.ForeignKey("FK_SupportTicketMessageReadStates_SupportTicketMessages_SupportTicketMessageId", x => x.SupportTicketMessageId, "SupportTicketMessages", "Id", onDelete: ReferentialAction.Cascade);
            });
        migrationBuilder.CreateIndex(name: "IX_SupportTicketMessageReadStates_UserId", table: "SupportTicketMessageReadStates", column: "UserId");

        // Messages predating read tracking are existing history, not newly unread notifications.
        migrationBuilder.Sql("""
            INSERT INTO [SupportTicketMessageReadStates] ([SupportTicketMessageId], [UserId], [ReadAt])
            SELECT m.[Id], t.[CustomerUserId], SYSUTCDATETIME()
            FROM [SupportTicketMessages] m INNER JOIN [SupportTickets] t ON t.[Id] = m.[SupportTicketId]
            WHERE m.[IsStaff] = 1;

            INSERT INTO [SupportTicketMessageReadStates] ([SupportTicketMessageId], [UserId], [ReadAt])
            SELECT m.[Id], u.[Id], SYSUTCDATETIME()
            FROM [SupportTicketMessages] m
            CROSS JOIN [AspNetUsers] u
            INNER JOIN [AspNetUserRoles] ur ON ur.[UserId] = u.[Id]
            INNER JOIN [AspNetRoles] r ON r.[Id] = ur.[RoleId] AND r.[Name] = N'Admin'
            WHERE m.[IsStaff] = 0;
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder) => migrationBuilder.DropTable(name: "SupportTicketMessageReadStates");
}
