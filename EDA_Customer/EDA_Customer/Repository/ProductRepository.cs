using EDA_Customer.Data;
using EDA_Customer.Interface;
using EDA_Customer.Model;
using Microsoft.EntityFrameworkCore;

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

    public async Task<bool> UpsertProductAsync(Guid productId, string name, int quantity, CancellationToken cancellationToken)
    {
        var existingProduct =
            await _customerDbContext.Product.FirstOrDefaultAsync(a => a.ProductId == productId, cancellationToken);

        if (existingProduct != null)
        {
            existingProduct.Name = name;
            existingProduct.Quantity = quantity;
            await _customerDbContext.SaveChangesAsync(cancellationToken);
            return true;
        }

        var newProduct = new Product
        {
            ProductId = productId,
            Name = name,
            Quantity = quantity,
        };

        _customerDbContext.Product.Add(newProduct);

        try
        {
            await _customerDbContext.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException)
        {
            _customerDbContext.Entry(newProduct).State = EntityState.Detached;

            var winningProd = await _customerDbContext.Product.FirstOrDefaultAsync(a => a.ProductId == productId, cancellationToken);

            if (winningProd == null)
            {
                return false;
            }
            
            winningProd.Name = name;
            winningProd.Quantity = quantity;
            await _customerDbContext.SaveChangesAsync(cancellationToken);
            return true;
        }
    }
}