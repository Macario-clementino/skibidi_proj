using EDA_Customer.Data;
using EDA_Customer.Interface;
using EDA_Customer.Model;

namespace EDA_Customer.Repository;

public class ProductRepository : IProductRepository
{
    private readonly CustomerDbContext _customerDbContext;

    public ProductRepository(CustomerDbContext customerDbContext)
    {
        _customerDbContext = customerDbContext;
    }
    public ICollection<Product> GetProducts()
    {
        return _customerDbContext.Product.ToList();
    }

    public Product? GetProductByProductId(Guid productId)
    {
        return _customerDbContext.Product.FirstOrDefault(a => a.ProductId == productId);
    }
}