using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ShopProject.Web.Migrations
{
    /// <inheritdoc />
    public partial class AddSupportTicketMessageSenderType : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsStaff",
                table: "SupportTicketMessages",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.Sql("""
                UPDATE message
                SET IsStaff = CASE WHEN message.SenderUserId <> ticket.CustomerUserId THEN 1 ELSE 0 END
                FROM SupportTicketMessages AS message
                INNER JOIN SupportTickets AS ticket ON ticket.Id = message.SupportTicketId;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsStaff",
                table: "SupportTicketMessages");
        }
    }
}
