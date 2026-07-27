using EDA_Customer.Model;

namespace EDA_Customer.Interface;

public interface IProductRepository
{
    ICollection<Product> GetProducts();
    
    Product? GetProductByProductId(Guid productId);
}