namespace QTKD.Api.Dtos;

using QTKD.Api.Entities;

public record CustomerDto(int Id, string Name, string Status);

public record CreateCustomerRequest(
    string Name,
    CustomerStatus Status = CustomerStatus.Active
);

public record UpdateCustomerRequest(
    string Name,
    CustomerStatus Status
);
