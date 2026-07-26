namespace EDA_Inventory.Model;

public class Products
{
    public int Id { get; set; }
    
    public string Name { get; set; }
    
    public Guid ProductId { get; set; }

    public int  Quantity { get; set; }
}