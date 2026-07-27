using EDA_Customer.Data;
using EDA_Customer.Interface;
using EDA_Customer.Model;

namespace EDA_Customer.Repository;

public class CustomerRepository: ICustomerRepository
{
    private readonly CustomerDbContext _customerDbContext;

    public CustomerRepository(CustomerDbContext customerDbContext)
    {
        _customerDbContext = customerDbContext;
    }
    public ICollection<Customer> GetCustomers()
    {
        return _customerDbContext.Customers.ToList();
    }

    public Customer? GetCustomer(int id)
    {
        return _customerDbContext.Customers.FirstOrDefault(a => a.Id == id);
    }

    public bool CreateCustomer(Customer customer)
    {
        _customerDbContext.Customers.Add(customer);
        return Save();
    }

    public bool Save()
    {
        var saved = _customerDbContext.SaveChanges();
        return saved > 0 ? true : false;
    }
}