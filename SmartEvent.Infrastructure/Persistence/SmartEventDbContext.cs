using Microsoft.EntityFrameworkCore;
using SmartEvent.Domain.Entities;

namespace SmartEvent.Infrastructure.Persistence
{
    public class SmartEventDbContext : DbContext
    {
        public SmartEventDbContext(DbContextOptions<SmartEventDbContext> options) : base(options) { }

        public DbSet<User> Users { get; set; } = null!;
        public DbSet<OrganizerProfile> OrganizerProfiles { get; set; } = null!;
        public DbSet<Event> Events { get; set; } = null!;
        public DbSet<EventCategory> EventCategories { get; set; } = null!;
        public DbSet<TicketType> TicketTypes { get; set; } = null!;
        public DbSet<DynamicPricingRule> DynamicPricingRules { get; set; } = null!;

        // New Booking System DbSets
        public DbSet<Booking> Bookings { get; set; }
        public DbSet<Ticket> Tickets { get; set; }
        public DbSet<TicketScanLog> TicketScanLogs { get; set; }

        public DbSet<Payment> Payments { get; set; } = null!;



        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<User>(entity =>
            {
                entity.HasIndex(u => u.Email).IsUnique();
                entity.Property(u => u.FullName).IsRequired().HasMaxLength(100);
                entity.Property(u => u.PhoneNumber).HasMaxLength(20);

                entity.HasOne(u => u.OrganizerProfile)
                      .WithOne(p => p.User)
                      .HasForeignKey<OrganizerProfile>(p => p.UserId)
                      .OnDelete(DeleteBehavior.Cascade);
            });


            //event


            modelBuilder.Entity<EventCategory>(entity =>
            {
                entity.HasIndex(c => c.Name);
                entity.Property(c => c.Name).HasMaxLength(100);
            });

            // Event basic config
            modelBuilder.Entity<Event>(entity =>
            {
                entity.Property(e => e.Title).HasMaxLength(200);
                entity.HasOne(e => e.Category)
                      .WithMany(c => c.Events)
                      .HasForeignKey(e => e.CategoryId)
                      .OnDelete(DeleteBehavior.Restrict);
            });

            // TicketType
            modelBuilder.Entity<TicketType>(entity =>
            {
                entity.Property(t => t.Name).HasMaxLength(100);
                entity.HasOne(t => t.Event)
                      .WithMany(e => e.TicketTypes)
                      .HasForeignKey(t => t.EventId)
                      .OnDelete(DeleteBehavior.Cascade);
            });

            // PricingRule
            modelBuilder.Entity<DynamicPricingRule>(entity =>
            {
                entity.HasOne(r => r.TicketType)
                      .WithMany(t => t.PricingRules)
                      .HasForeignKey(r => r.TicketTypeId)
                      .OnDelete(DeleteBehavior.Cascade);
            });


            // Relationships for Booking
            modelBuilder.Entity<Booking>()
                .HasOne(b => b.Event)
                .WithMany(e => e.Bookings)
                .HasForeignKey(b => b.EventId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Booking>()
     .HasOne(b => b.User)
     .WithMany(u => u.Bookings)
     .HasForeignKey(b => b.UserId)
     .OnDelete(DeleteBehavior.Restrict);


            // Relationships for Ticket
            modelBuilder.Entity<Ticket>()
                .HasOne(t => t.Booking)
                .WithMany(b => b.Tickets)
                .HasForeignKey(t => t.BookingId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Ticket>()
                .HasOne(t => t.Event)
                .WithMany()
                .HasForeignKey(t => t.EventId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Ticket>()
                .HasOne(t => t.TicketType)
                .WithMany()
                .HasForeignKey(t => t.TicketTypeId)
                .OnDelete(DeleteBehavior.Restrict);

            // Relationships for TicketScanLog
            modelBuilder.Entity<TicketScanLog>()
                .HasOne(ts => ts.Ticket)
                .WithMany()
                .HasForeignKey(ts => ts.TicketId)
                .OnDelete(DeleteBehavior.Cascade);


            // Relationships for Payment

            modelBuilder.Entity<Payment>()
        .HasOne(p => p.Booking)
        .WithMany(b => b.Payments)
        .HasForeignKey(p => p.BookingId)
        .OnDelete(DeleteBehavior.Cascade);

        }
    }
}
