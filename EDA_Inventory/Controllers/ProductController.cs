using System.Text.Json.Serialization;
using AutoMapper;
using EDA_Inventory.Data;
using EDA_Inventory.Interface;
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
    private readonly IProductRepository _productRepository;
    private readonly IRabbitMqUtil _rabbitMqUtil;
    private readonly IMapper _mapper;

    public ProductController(IProductRepository productRepository, IRabbitMqUtil  rabbitMqUtil, IMapper mapper)
    {
        _productRepository = productRepository;
        _rabbitMqUtil = rabbitMqUtil;
        _mapper = mapper;
    }
    
    [HttpGet]
    [ProducesResponseType(200, Type = typeof(IEnumerable<ProductDto>))]
    public ActionResult<IEnumerable<ProductDto>> GetProducts()
    {
        var products = _mapper.Map<List<ProductDto>>(_productRepository.GetProducts());
        
        if(!ModelState.IsValid)
            return BadRequest(ModelState);
        
        return Ok(products);
    }
    
    [HttpGet("{name}")]
    public ActionResult<ProductDto> GetProduct(string name)
    {
        if(!_productRepository.ProduceExists(name))
            return NotFound();
        
        var product = _mapper.Map<ProductDto>(_productRepository.GetProduct(name));

        if(!ModelState.IsValid)
            return BadRequest(ModelState);

        return Ok(product);
    }
    
    [HttpPut]
    [ProducesResponseType(200, Type = typeof(ProductDto))]
    [ProducesResponseType(400)]
    [ProducesResponseType(404)]
    public async Task<ActionResult<ProductDto>> UpdateProducts(Product productUpdate) 
    {

        if (productUpdate == null)
            return BadRequest(ModelState);

        if (!_productRepository.ProduceExists(productUpdate.Name))
            return NotFound();

        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var productMap = _mapper.Map<ProductDto>(productUpdate);

        if (!_productRepository.UpdateProduct(productUpdate))
        {
            ModelState.AddModelError("", "SOmething went wrong while updating the product");
            return StatusCode(500, ModelState);
        }
        
        var prod = JsonSerializer.Serialize(new
        {
            productUpdate.Id,
            NewName = productUpdate.Name,
            productUpdate.Quantity
        });
        
        await _rabbitMqUtil.PublishMessageQueue("inventory.product", prod);
        
        return CreatedAtAction(nameof(GetProduct), new { name = productUpdate.Name  }, productMap);
        
    }

    [HttpPost]
    [ProducesResponseType(201, Type = typeof(ProductDto))]
    [ProducesResponseType(400)]
    [ProducesResponseType(404)]
    public async Task<ActionResult<ProductDto>> PostProducts(Product productCreate)
    {
        if(productCreate == null)
            return BadRequest(ModelState);

        var existing = _productRepository.GetProductByProductId(productCreate.ProductId);

        if (existing != null)
        {
            ModelState.AddModelError("", "A product with this ProductId already exists");
            return StatusCode(422, ModelState);
        }

        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var productMap = _mapper.Map<ProductDto>(productCreate);

        if (!_productRepository.CreateProduct(productCreate))
        {
            ModelState.AddModelError("", "Something went wrong while saving");
            return StatusCode(500, ModelState);
        }
        
        var prod = JsonSerializer.Serialize(new
        {
            productCreate.Id,
            productCreate.Name,
            productCreate.Quantity,
            productCreate.ProductId
        });
        
        await _rabbitMqUtil.PublishMessageQueue("inventory.product", prod);

        return CreatedAtAction(nameof(GetProduct), new { name = productCreate.Name  }, productMap);
    }
    
    
}