using EDA_Customer.Model;

namespace EDA_Customer.Interface;

public interface ICustomerRepository
{
    ICollection<Customer> GetCustomers();
    
    Customer? GetCustomer(int id);
    
    bool CreateCustomer(Customer customer);
    
    bool Save();
}