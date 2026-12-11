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

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<Historical>();
            modelBuilder.Entity<Natural>();
            modelBuilder.Entity<Cultural>();
        }
    }
}
