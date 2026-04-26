using System.IO;
using GooddeggOrderManagement.Models;
using Microsoft.EntityFrameworkCore;

namespace GooddeggOrderManagement.Data;

public class AppDbContext : DbContext
{
    public DbSet<OfficeContact> OfficeContacts => Set<OfficeContact>();
    public DbSet<AppUser> AppUsers => Set<AppUser>();
    public DbSet<StockItem> StockItems => Set<StockItem>();
    public DbSet<ProductItem> ProductItems => Set<ProductItem>();

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        if (optionsBuilder.IsConfigured)
        {
            return;
        }

        string dbPath = Path.Combine(AppContext.BaseDirectory, "gooddegg.db");
        optionsBuilder.UseSqlite($"Data Source={dbPath}");
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<OfficeContact>().HasIndex(x => x.Email);
        modelBuilder.Entity<OfficeContact>().HasIndex(x => x.OfficePhoneNumber);
        modelBuilder.Entity<AppUser>().HasIndex(x => x.Username).IsUnique();
        modelBuilder.Entity<StockItem>().HasIndex(x => x.Sku).IsUnique();
        modelBuilder.Entity<ProductItem>().HasIndex(x => x.Sku).IsUnique();
    }
}
