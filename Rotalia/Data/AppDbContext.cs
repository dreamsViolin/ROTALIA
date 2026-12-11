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
    }
}
