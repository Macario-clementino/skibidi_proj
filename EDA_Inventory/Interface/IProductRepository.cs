using EDA_Inventory.Model;

namespace EDA_Inventory.Interface;

public interface IProductRepository
{
    ICollection<Product> GetProducts();
    
    Product? GetProduct(string name);
    
    Product? GetProductByProductId(Guid id);

    bool ProduceExists(string name);
    
    bool CreateProduct(Product product);
    
    bool UpdateProduct(Product product);

    bool Save();
}