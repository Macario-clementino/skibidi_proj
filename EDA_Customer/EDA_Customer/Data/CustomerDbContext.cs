using EDA_Customer.Model;
using Microsoft.EntityFrameworkCore;

namespace EDA_Customer.Data;

public class CustomerDbContext : DbContext
{
    public CustomerDbContext()
    {
        
    }

    public CustomerDbContext(DbContextOptions dbContextOptions): base(dbContextOptions)
    {
        
    }
    
    public DbSet<Customer> Customers { get; set; }
    public DbSet<Product> Product { get; set; }
    
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.Entity<Product>()
            .HasIndex(p => p.ProductId)
            .IsUnique();
    }
    
}