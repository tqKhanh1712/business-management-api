namespace QTKD.Api.Services;

using Microsoft.EntityFrameworkCore;
using QTKD.Api.Data;
using QTKD.Api.Dtos;
using QTKD.Api.Entities;

public class CustomerService : ICustomerService
{
    private readonly QtkdDbContext _db;

    public CustomerService(QtkdDbContext db)
    {
        _db = db;
    }

    public async Task<List<CustomerDto>> GetAllCustomersAsync()
    {
        return await _db.Customers
            .AsNoTracking()
            .OrderBy(c => c.Id)
            .Select(c => new CustomerDto(c.Id, c.Name, c.Status.ToString()))
            .ToListAsync();
    }

    public async Task<CustomerDto?> GetCustomerByIdAsync(int id)
    {
        var customer = await _db.Customers
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == id);

        return customer is null ? null : MapToDto(customer);
    }

    public async Task<ServiceResult<CustomerDto>> CreateCustomerAsync(CreateCustomerRequest request)
    {
        var validationErrors = ValidateCustomer(request.Name, request.Status);
        if (validationErrors.Count > 0)
        {
            return ServiceResult<CustomerDto>.Fail(400, "VALIDATION_ERROR", "Invalid customer data.", validationErrors);
        }

        var customer = new Customer
        {
            Name = request.Name.Trim(),
            Status = request.Status
        };

        _db.Customers.Add(customer);
        await _db.SaveChangesAsync();

        return ServiceResult<CustomerDto>.Created(MapToDto(customer));
    }

    public async Task<ServiceResult<CustomerDto>> UpdateCustomerAsync(int id, UpdateCustomerRequest request)
    {
        var customer = await _db.Customers.FirstOrDefaultAsync(c => c.Id == id);
        if (customer is null)
        {
            return ServiceResult<CustomerDto>.Fail(404, "CUSTOMER_NOT_FOUND", $"Customer {id} was not found.");
        }

        var validationErrors = ValidateCustomer(request.Name, request.Status);
        if (validationErrors.Count > 0)
        {
            return ServiceResult<CustomerDto>.Fail(400, "VALIDATION_ERROR", "Invalid customer data.", validationErrors);
        }

        customer.Name = request.Name.Trim();
        customer.Status = request.Status;

        await _db.SaveChangesAsync();
        return ServiceResult<CustomerDto>.Ok(MapToDto(customer));
    }

    private static List<string> ValidateCustomer(string? name, CustomerStatus status)
    {
        var errors = new List<string>();
        if (string.IsNullOrWhiteSpace(name))
        {
            errors.Add("Customer Name is required.");
        }
        else if (name.Trim().Length > 200)
        {
            errors.Add("Customer Name must not exceed 200 characters.");
        }

        if (!Enum.IsDefined(status))
        {
            errors.Add("Customer Status is invalid.");
        }

        return errors;
    }

    private static CustomerDto MapToDto(Customer c) => new(c.Id, c.Name, c.Status.ToString());
}
