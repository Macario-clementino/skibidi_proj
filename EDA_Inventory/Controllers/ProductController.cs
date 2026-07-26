using System.Text.Json.Serialization;
using EDA_Inventory.Data;
using EDA_Inventory.Model;
using EDA_Inventory.RabbitMq;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using JsonSerializer = System.Text.Json.JsonSerializer;

namespace EDA_Inventory.Controllers;

[ApiController]
[Route("[controller]")]

public class ProductController : ControllerBase
{
    private readonly ProductDbContext _productDbContext;
    private readonly IRabbitMqUtil _rabbitMqUtil;

    public ProductController(ProductDbContext productDbContext, IRabbitMqUtil  rabbitMqUtil)
    {
        _productDbContext = productDbContext;
        _rabbitMqUtil = rabbitMqUtil;
    }
    
    [HttpGet]
    public ActionResult<IEnumerable<Products>> GetProducts()
    {
        return _productDbContext.Products.ToList();
    }
    
    [HttpPut]
    public async Task<ActionResult<Products>> UpdateProducts(Products products)
    {
        _productDbContext.Products.Attach(products);
        
        await _productDbContext.SaveChangesAsync();

        var prod = JsonSerializer.Serialize(new
        {
            products.Id,
            NewName = products.Name,
            products.Quantity
        });
        
        return CreatedAtAction("GetProducts", new {products.Id}, products);
    }

    [HttpPost]
    public async Task<ActionResult<Products>> PostProducts(Products products)
    {
        _productDbContext.Products.Add(products);
        await _productDbContext.SaveChangesAsync();

        var prod = JsonSerializer.Serialize(new
        {
            products.Id,
            products.Name,
            products.Quantity,
            products.ProductId
        });
        
        await _rabbitMqUtil.PublishMessageQueue("inventory.product", prod);

        return CreatedAtAction("GetProducts", new { id = products.Id }, products);
    }
    
    
}