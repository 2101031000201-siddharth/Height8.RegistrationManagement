
using Height8.RegistrationManagement.Identity;
using Height8.RegistrationManagement.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Height8.RegistrationManagement.Data
{
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
    {
        public ApplicationDbContext(
            DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        // Registration table
        public DbSet<Registration> Registrations { get; set; }
        public DbSet<RegistrationDocument> RegistrationDocuments { get; set; }

        public DbSet<State> States { get; set; }
        public DbSet<City> Cities { get; set; }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            // One-to-One relationship between ApplicationUser And Registration
            builder.Entity<Registration>()
                .HasOne(r => r.ApplicationUser)
                .WithOne()
                .HasForeignKey<Registration>(r => r.ApplicationUserId)
                .OnDelete(DeleteBehavior.Cascade);

            // One-to-many relationship between Registration and Documents
            builder.Entity<Registration>()
                .HasMany(r => r.Documents)
                .WithOne(d => d.Registration)
                .HasForeignKey(d => d.RegistrationId)
                .OnDelete(DeleteBehavior.Cascade);

            // One-to-many: State and Cities
            builder.Entity<State>()
                .HasMany(s => s.Cities)
                .WithOne(c => c.State)
                .HasForeignKey(c => c.StateId)
                .OnDelete(DeleteBehavior.Restrict);

            // One-to-many: State and Registrations
            builder.Entity<State>()
                .HasMany(s => s.Registrations)
                .WithOne(r => r.State)
                .HasForeignKey(r => r.StateId)
                .OnDelete(DeleteBehavior.Restrict);

            // One-to-many: City and Registrations
            builder.Entity<City>()
                .HasMany(c => c.Registrations)
                .WithOne(r => r.City)
                .HasForeignKey(r => r.CityId)
                .OnDelete(DeleteBehavior.Restrict);


            // Prevent duplicate state names
            builder.Entity<State>()
                .HasIndex(s => s.Name)
                .IsUnique();

            // Prevent duplicate city names within the same state
            builder.Entity<City>()
                .HasIndex(c => new { c.StateId, c.Name })
                .IsUnique();
        }
    }
}
