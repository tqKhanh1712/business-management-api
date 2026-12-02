namespace QTKD.Api.Services;

using QTKD.Api.Dtos;

public interface IContractService
{
    Task<List<ContractDto>> GetAllContractsAsync();
    Task<ContractDto?> GetContractByIdAsync(int id);
    Task<ServiceResult<ContractDto>> CreateContractAsync(CreateContractRequest request);
    Task<ServiceResult<ContractDto>> UpdateContractAsync(int id, UpdateContractRequest request);
    Task<ServiceResult<SubmitContractResponse>> SubmitContractAsync(int id, SubmitContractRequest? request = null);
}
