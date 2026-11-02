using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using ShopProject.Web.Models;

namespace ShopProject.Web.Data;

public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<Product> Products => Set<Product>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();
    public DbSet<WishlistItem> WishlistItems => Set<WishlistItem>();
    public DbSet<ProductReview> ProductReviews => Set<ProductReview>();
    public DbSet<SupportTicket> SupportTickets => Set<SupportTicket>();
    public DbSet<SupportTicketMessage> SupportTicketMessages => Set<SupportTicketMessage>();
    public DbSet<SupportTicketAttachment> SupportTicketAttachments => Set<SupportTicketAttachment>();
    public DbSet<SupportTicketMessageReadState> SupportTicketMessageReadStates => Set<SupportTicketMessageReadState>();
    public DbSet<ShopBotConversation> ShopBotConversations => Set<ShopBotConversation>();
    public DbSet<ShopBotMessage> ShopBotMessages => Set<ShopBotMessage>();
    public DbSet<ShopBotAdminSettings> ShopBotAdminSettings => Set<ShopBotAdminSettings>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<ShopBotAdminSettings>()
            .Property(s => s.Id)
            .ValueGeneratedOnAdd();

        builder.Entity<ShopBotConversation>().HasIndex(c => new { c.UserId, c.UpdatedAt });
        builder.Entity<ShopBotConversation>().HasIndex(c => c.AnonymousKey);
        builder.Entity<ShopBotConversation>().HasMany(c => c.Messages).WithOne(m => m.Conversation).HasForeignKey(m => m.ConversationId).OnDelete(DeleteBehavior.Cascade);
        builder.Entity<ShopBotMessage>().HasIndex(m => new { m.ConversationId, m.CreatedAt });

        builder.Entity<Product>()
            .Property(p => p.Price)
            .HasPrecision(18, 2);

        builder.Entity<Order>()
            .Property(o => o.Subtotal).HasPrecision(18, 2);
        builder.Entity<Order>()
            .Property(o => o.Shipping).HasPrecision(18, 2);
        builder.Entity<Order>()
            .Property(o => o.Total).HasPrecision(18, 2);

        builder.Entity<OrderItem>()
            .Property(o => o.UnitPrice).HasPrecision(18, 2);
        builder.Entity<OrderItem>()
            .Property(o => o.Total).HasPrecision(18, 2);

        builder.Entity<Order>()
            .HasOne(o => o.ApplicationUser)
            .WithMany()
            .HasForeignKey(o => o.ApplicationUserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Order>()
            .HasMany(o => o.Items)
            .WithOne(i => i.Order)
            .HasForeignKey(i => i.OrderId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<OrderItem>()
            .HasOne(i => i.Product)
            .WithMany()
            .HasForeignKey(i => i.ProductId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Product>()
            .HasOne(p => p.Category)
            .WithMany(c => c.Products)
            .HasForeignKey(p => p.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Category>()
            .HasOne(c => c.Parent)
            .WithMany(c => c.Children)
            .HasForeignKey(c => c.ParentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Category>()
            .HasIndex(c => new { c.ParentId, c.Name })
            .IsUnique();

        builder.Entity<WishlistItem>()
            .HasOne(w => w.ApplicationUser)
            .WithMany()
            .HasForeignKey(w => w.ApplicationUserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<WishlistItem>()
            .HasOne(w => w.Product)
            .WithMany(p => p.WishlistItems)
            .HasForeignKey(w => w.ProductId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<WishlistItem>()
            .HasIndex(w => new { w.ApplicationUserId, w.ProductId })
            .IsUnique();

        builder.Entity<ProductReview>()
            .HasOne(r => r.ApplicationUser)
            .WithMany()
            .HasForeignKey(r => r.ApplicationUserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<ProductReview>()
            .HasOne(r => r.Product)
            .WithMany(p => p.Reviews)
            .HasForeignKey(r => r.ProductId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<ProductReview>()
            .HasIndex(r => new { r.ProductId, r.ApplicationUserId })
            .IsUnique();

        builder.Entity<SupportTicket>()
            .HasIndex(t => t.TicketNumber)
            .IsUnique();
        builder.Entity<SupportTicket>()
            .HasIndex(t => new { t.CustomerUserId, t.UpdatedAt });
        builder.Entity<SupportTicket>()
            .HasOne(t => t.Customer)
            .WithMany()
            .HasForeignKey(t => t.CustomerUserId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.Entity<SupportTicket>()
            .HasMany(t => t.Messages)
            .WithOne(m => m.SupportTicket)
            .HasForeignKey(m => m.SupportTicketId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Entity<SupportTicketMessage>()
            .HasIndex(m => new { m.SupportTicketId, m.CreatedAt });
        builder.Entity<SupportTicketMessage>()
            .HasOne(m => m.Sender)
            .WithMany()
            .HasForeignKey(m => m.SenderUserId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.Entity<SupportTicketAttachment>()
            .HasOne(a => a.Message).WithMany(m => m.Attachments)
            .HasForeignKey(a => a.SupportTicketMessageId).OnDelete(DeleteBehavior.Cascade);
        builder.Entity<SupportTicketMessageReadState>()
            .HasKey(r => new { r.SupportTicketMessageId, r.UserId });
        builder.Entity<SupportTicketMessageReadState>()
            .Property(r => r.UserId).HasMaxLength(450);
        builder.Entity<SupportTicketMessageReadState>()
            .HasIndex(r => r.UserId);
        builder.Entity<SupportTicketMessageReadState>()
            .HasOne(r => r.Message).WithMany()
            .HasForeignKey(r => r.SupportTicketMessageId).OnDelete(DeleteBehavior.Cascade);
        builder.Entity<SupportTicketMessageReadState>()
            .HasOne<ApplicationUser>().WithMany()
            .HasForeignKey(r => r.UserId).OnDelete(DeleteBehavior.Restrict);
    }
}
