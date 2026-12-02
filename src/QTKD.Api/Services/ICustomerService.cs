namespace QTKD.Api.Services;

using QTKD.Api.Dtos;

public interface ICustomerService
{
    Task<List<CustomerDto>> GetAllCustomersAsync();
    Task<CustomerDto?> GetCustomerByIdAsync(int id);
    Task<ServiceResult<CustomerDto>> CreateCustomerAsync(CreateCustomerRequest request);
    Task<ServiceResult<CustomerDto>> UpdateCustomerAsync(int id, UpdateCustomerRequest request);
}
