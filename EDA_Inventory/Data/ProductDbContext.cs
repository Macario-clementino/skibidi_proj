using EDA_Inventory.Model;
using Microsoft.EntityFrameworkCore;

namespace EDA_Inventory.Data;

public class ProductDbContext : DbContext
{
    public ProductDbContext()
    {
        
    }

    public ProductDbContext(DbContextOptions dbContextOptions): base(dbContextOptions)
    {
        
    }
    
    public DbSet<Product> Product { get; set; }
    
}