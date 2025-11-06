using Microsoft.EntityFrameworkCore;
using ConfigurationReader.Web.Models;

namespace ConfigurationReader.Web.Data
{
    public class ConfigurationDbContext : DbContext
    {
        public ConfigurationDbContext(DbContextOptions<ConfigurationDbContext> options)
            : base(options)
        {
        }

        public DbSet<ConfigurationItem> ConfigurationItems { get; set; } = null!;

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<ConfigurationItem>()
                .HasIndex(c => new { c.ApplicationName, c.Name })
                .IsUnique()
                .HasDatabaseName("UQ_ApplicationName_Name");

            modelBuilder.Entity<ConfigurationItem>()
                .HasIndex(c => c.ApplicationName)
                .HasDatabaseName("IX_ApplicationName");

            modelBuilder.Entity<ConfigurationItem>()
                .HasIndex(c => c.IsActive)
                .HasDatabaseName("IX_IsActive");
        }
    }
}

