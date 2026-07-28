using EDA_Inventory.Model;

namespace EDA_Inventory.Interface;

public interface IProductRepository
{
    ICollection<Product> GetProducts();
    
    Product? GetProduct(string name);
    
    Product? GetProductByProductId(Guid id);
    
    Task <Product?> GetProductByProductIdAsync(Guid id, CancellationToken cancellationToken);

    bool ProduceExists(string name);
    
    bool CreateProduct(Product product);
    
    bool UpdateProduct(Product product);

    bool Save();
    
    Task<bool> SaveChangesAsync(CancellationToken cancellationToken);
}