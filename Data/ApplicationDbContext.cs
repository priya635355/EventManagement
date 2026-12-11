using EventManagement.Models;
using Microsoft.EntityFrameworkCore;

namespace EventManagement.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<Organization> Organizations { get; set; }
        public DbSet<Event> Events { get; set; }
        public DbSet<LandingSection> LandingSections { get; set; }
        public DbSet<FormField> FormFields { get; set; }
        public DbSet<TicketCategory> TicketCategories { get; set; }
        public DbSet<Registration> Registrations { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Har event ka Slug unique hona chahiye
            modelBuilder.Entity<Event>()
                .HasIndex(e => e.Slug)
                .IsUnique();

            // Registration delete behavior safe rakhne ke liye
            modelBuilder.Entity<Registration>()
                .HasOne(r => r.TicketCategory)
                .WithMany()
                .HasForeignKey(r => r.TicketCategoryId)
                .OnDelete(DeleteBehavior.NoAction);
        }
    }
}