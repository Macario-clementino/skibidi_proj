using EDA_Inventory.Data;
using EDA_Inventory.Interface;
using EDA_Inventory.Model;

namespace EDA_Inventory.Repository;

public class ProductRepository : IProductRepository
{
    private readonly ProductDbContext _prodDbContext;

    public ProductRepository(ProductDbContext prodDbContext)
    {
        _prodDbContext = prodDbContext;
    }

    public ICollection<Product> GetProducts()
    {
        return _prodDbContext.Product.ToList();
    }

    public Product? GetProduct(string name)
    {
        return _prodDbContext.Product.FirstOrDefault(a => a.Name == name);
    }

    public Product? GetProductByProductId(Guid id)
    {
        return _prodDbContext.Product.FirstOrDefault(a => a.ProductId == id);
    }

    public bool ProduceExists(string name)
    {
        return _prodDbContext.Product.Any(a => a.Name == name);
    }

    public bool CreateProduct(Product product)
    {
        _prodDbContext.Product.Add(product);
        return Save();
    }

    public bool UpdateProduct(Product product)
    {
        _prodDbContext.Product.Update(product);
        return Save();
    }

    public bool Save()
    {
        var saved = _prodDbContext.SaveChanges();
        return saved > 0 ? true : false;
    }
}