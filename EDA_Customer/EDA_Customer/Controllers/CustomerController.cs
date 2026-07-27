using System.Text.Json;
using AutoMapper;
using EDA_Customer.Data;
using EDA_Customer.Dto;
using EDA_Customer.Interface;
using EDA_Customer.Model;
using EDA_Customer.RabbitMq;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EDA_Customer.Controllers;

[ApiController]
[Route("[controller]")]

public class CustomerController : ControllerBase
{
    private readonly ICustomerRepository _customerRepository;
    private readonly IRabbitMqUtil _rabbitMqUtil;
    private readonly IProductRepository _productRepository;
    private readonly IMapper _mapper;


    public CustomerController(ICustomerRepository customerRepository, IRabbitMqUtil rabbitMqUtil, IProductRepository productRepository, IMapper mapper)
    {
        _customerRepository = customerRepository;
        _rabbitMqUtil = rabbitMqUtil;
        _productRepository = productRepository;
        _mapper = mapper;
    }

    [HttpGet]
    [Route("/customers")]
    [ProducesResponseType(200, Type = typeof(IEnumerable<CustomerDto>))]

    public ActionResult<IEnumerable<CustomerDto>> GetCustomers()
    {
        var customers = _mapper.Map<List<CustomerDto>>(_customerRepository.GetCustomers());
        
        if(!ModelState.IsValid)
            return BadRequest(ModelState);
        
        return Ok(customers);
    }
    
    [HttpGet("{id}")]
    public ActionResult<CustomerDto> GetCustomer(int id)
    {

        var customer = _mapper.Map<CustomerDto>(_customerRepository.GetCustomer(id));

        if(customer == null)
            return NotFound();
        
        if(!ModelState.IsValid)
            return BadRequest(ModelState);

        return Ok(customer);
    }
    
    [HttpGet]
    [Route("/products")]
    [ProducesResponseType(200, Type = typeof(IEnumerable<Product>))]
    public ActionResult<IEnumerable<Product>> GetProducts()
    {
        var products = _productRepository.GetProducts();

        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        return Ok(products);
    }

    [HttpPost]
    [ProducesResponseType(201, Type = typeof(CustomerDto))]
    [ProducesResponseType(400)]
    [ProducesResponseType(404)]
    public async Task<ActionResult<CustomerDto>> PostCustomer(Customer customerCreate)
    {
        if (customerCreate == null)
            return BadRequest(ModelState);

        if (customerCreate.ItemInCart <= 0)
        {
            ModelState.AddModelError("", "ItemInCart must be greater than zero");
            return BadRequest(ModelState);
        }

        var product = _productRepository.GetProductByProductId(customerCreate.ProductId); //
        if (product == null)
        {
            ModelState.AddModelError("", "No product exists with this ProductId");
            return NotFound(ModelState);
        }

        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var customerMap = _mapper.Map<CustomerDto>(customerCreate);

        if (!_customerRepository.CreateCustomer(customerCreate))
        {
            ModelState.AddModelError("", "Something went wrong while saving");
            return StatusCode(500, ModelState);
        }

        var productEvent = JsonSerializer.Serialize(new
        {
            customerCreate.ProductId,
            TotalBought = customerCreate.ItemInCart
        });

        await _rabbitMqUtil.PublishMessageQueue("inventory.customer", productEvent);

        return CreatedAtAction(nameof(GetCustomer), new { id =  customerCreate.Id }, customerMap);
    }
}