namespace EDA_Customer.Dto;

public class CustomerDto
{
    public string Name { get; set; }
    
    public Guid ProductId { get; set; }

    public int ItemInCart { get; set; }
}