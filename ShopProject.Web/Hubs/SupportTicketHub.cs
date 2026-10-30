using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using ShopProject.Web.Data;

namespace ShopProject.Web.Hubs;

[Authorize]
public sealed class SupportTicketHub(ApplicationDbContext db, UserManager<ApplicationUser> users) : Hub
{
    public async Task JoinInbox()
    {
        var userId = users.GetUserId(Context.User!);
        if (string.IsNullOrEmpty(userId)) throw new HubException("Sign in to view support tickets.");
        await Groups.AddToGroupAsync(Context.ConnectionId, InboxGroup(Context.User!.IsInRole("Admin") ? null : userId));
    }

    public Task LeaveInbox()
    {
        var userId = users.GetUserId(Context.User!);
        return string.IsNullOrEmpty(userId) ? Task.CompletedTask : Groups.RemoveFromGroupAsync(Context.ConnectionId,
            InboxGroup(Context.User!.IsInRole("Admin") ? null : userId));
    }

    public async Task JoinTicket(int ticketId)
    {
        var userId = users.GetUserId(Context.User!);
        var allowed = await db.SupportTickets.AsNoTracking().AnyAsync(t => t.Id == ticketId &&
            (t.CustomerUserId == userId || Context.User!.IsInRole("Admin")));
        if (!allowed) throw new HubException("You are not authorized to view this conversation.");
        await Groups.AddToGroupAsync(Context.ConnectionId, Group(ticketId));
    }

    public Task LeaveTicket(int ticketId) => Groups.RemoveFromGroupAsync(Context.ConnectionId, Group(ticketId));
    public static string Group(int id) => $"support-ticket-{id}";
    public static string InboxGroup(string? customerUserId) => customerUserId is null
        ? "support-inbox-admin" : $"support-inbox-customer-{customerUserId}";
}
