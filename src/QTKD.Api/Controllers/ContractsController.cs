namespace QTKD.Api.Controllers;

using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using QTKD.Api.Dtos;
using QTKD.Api.Services;

[ApiController]
[Route("api/contracts")]
public class ContractsController : QtkdControllerBase
{
    private readonly IContractService _contractService;

    public ContractsController(IContractService contractService)
    {
        _contractService = contractService;
    }

    /// <summary>
    /// Lấy danh sách toàn bộ hợp đồng
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(List<ContractDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<ContractDto>>> GetAll()
    {
        var contracts = await _contractService.GetAllContractsAsync();
        return Ok(contracts);
    }

    /// <summary>
    /// Lấy chi tiết hợp đồng theo Id
    /// </summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(ContractDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ContractDto>> GetById(int id)
    {
        var contract = await _contractService.GetContractByIdAsync(id);
        if (contract is null)
        {
            return NotFound(new ApiErrorResponse("CONTRACT_NOT_FOUND", $"Contract {id} was not found."));
        }
        return Ok(contract);
    }

    /// <summary>
    /// Tạo mới hợp đồng (mặc định ở trạng thái Draft)
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(ContractDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ContractDto>> Create([FromBody] CreateContractRequest request)
    {
        var result = await _contractService.CreateContractAsync(request);
        var location = result.IsSuccess ? $"/api/contracts/{result.Data!.Id}" : null;
        return FromServiceResult(result, location);
    }

    /// <summary>
    /// Cập nhật thông tin hợp đồng (CTR-01: chỉ cho sửa ở Draft hoặc RevisionRequested; CTR-03: không chuyển thẳng Draft -> Approved)
    /// </summary>
    [HttpPut("{id:int}")]
    [ProducesResponseType(typeof(ContractDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ContractDto>> Update(int id, [FromBody] UpdateContractRequest request)
    {
        var result = await _contractService.UpdateContractAsync(id, request);
        return FromServiceResult(result);
    }

    /// <summary>
    /// US03: Gửi hợp đồng trình duyệt (Draft/RevisionRequested -> PendingApproval)
    /// </summary>
    [HttpPost("{id:int}/submit")]
    [ProducesResponseType(typeof(SubmitContractResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<SubmitContractResponse>> Submit(
        int id,
        [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] SubmitContractRequest? request = null)
    {
        var result = await _contractService.SubmitContractAsync(id, request);
        return FromServiceResult(result);
    }
}
