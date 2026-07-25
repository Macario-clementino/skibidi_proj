namespace EDA_Customer.Model;

public class Product
{
    public int Id { get; set; }
    
    public string Name { get; set; }
    
    public Guid ProductId { get; set; }

    public int  Quantity { get; set; }
}