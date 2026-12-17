using Microsoft.EntityFrameworkCore;
using Rotalia.Models;
using System.Security.Cryptography.X509Certificates;

namespace Rotalia.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) 
        {
        }
        public DbSet<City> Cities { get; set; }
        public DbSet<Place> Places { get; set; }
        public DbSet<Cultural> Culturals { get; set; }
        public DbSet<Historical> Historicals { get; set; }
        public DbSet<Natural> Naturals { get; set; }

        public DbSet<TravelDuration> TravelDurations { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<Place>()
                .HasIndex(p => p.GooglePlaceId)
                .IsUnique();
            
            modelBuilder.Entity<TravelDuration>()// a->b formunu tekrar kaydetmesini engelliyormuş ?????
                .HasIndex(t => new { t.CityId, t.FromPlaceId, t.ToPlaceId })
                .IsUnique();
        }
    }
}
