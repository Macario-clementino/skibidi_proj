using System.Text.Json;
using EDA_Customer.Data;
using EDA_Customer.Model;
using EDA_Customer.RabbitMq;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EDA_Customer.Controllers;

[ApiController]
[Route("[controller]")]

public class CustomerController : ControllerBase
{
    private readonly CustomerDbContext _customerDbContext;
    private readonly IRabbitMqUtil _rabbitMqUtil;

    public CustomerController(CustomerDbContext customerDbContext, IRabbitMqUtil  rabbitMqUtil)
    {
        _customerDbContext = customerDbContext;
        _rabbitMqUtil = rabbitMqUtil;
    }
    
    [HttpGet]
    [Route("/customers")]
    public async Task<ActionResult<IEnumerable<Customer>>> GetCustomers()
    {
        return await _customerDbContext.Customers.ToListAsync();
    }
    
    [HttpGet]
    [Route("/products")]
    public async Task<ActionResult<IEnumerable<Product>>> GetProducts()
    {
        return await _customerDbContext.Product.ToListAsync();
    }

    [HttpPost]
    public async Task PostCustomer(Customer customer)
    {
        _customerDbContext.Add(customer);
        await _customerDbContext.SaveChangesAsync();

        var product = JsonSerializer.Serialize(new
        {
            customer.ProductId,
            TotalBought = customer.ItemInCart
        });
        
        await _rabbitMqUtil.PublishMessageQueue("inventory.customer", product);

    }
    
    
    
}