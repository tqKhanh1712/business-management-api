namespace QTKD.Api.Services;

using Microsoft.EntityFrameworkCore;
using QTKD.Api.Data;
using QTKD.Api.Dtos;
using QTKD.Api.Entities;

public class ContractService : IContractService
{
    private readonly QtkdDbContext _db;

    public ContractService(QtkdDbContext db)
    {
        _db = db;
    }

    public async Task<List<ContractDto>> GetAllContractsAsync()
    {
        return await _db.Contracts
            .AsNoTracking()
            .Include(x => x.Customer)
            .OrderBy(x => x.Id)
            .Select(x => MapToDto(x))
            .ToListAsync();
    }

    public async Task<ContractDto?> GetContractByIdAsync(int id)
    {
        var contract = await _db.Contracts
            .AsNoTracking()
            .Include(x => x.Customer)
            .FirstOrDefaultAsync(x => x.Id == id);

        return contract is null ? null : MapToDto(contract);
    }

    public async Task<ServiceResult<ContractDto>> CreateContractAsync(CreateContractRequest request)
    {
        var errors = new List<string>();

        if (string.IsNullOrWhiteSpace(request.ContractNo))
        {
            errors.Add("ContractNo is required.");
        }
        else if (request.ContractNo.Trim().Length > 50)
        {
            errors.Add("ContractNo must not exceed 50 characters.");
        }

        if (request.StartDate.HasValue && request.EndDate.HasValue && request.StartDate.Value > request.EndDate.Value)
        {
            errors.Add("StartDate must be earlier than or equal to EndDate.");
        }

        if (errors.Count > 0)
        {
            return ServiceResult<ContractDto>.Fail(400, "VALIDATION_ERROR", "Invalid contract data.", errors);
        }

        var normalizedNo = request.ContractNo.Trim();
        var duplicateNo = await _db.Contracts.AnyAsync(c => c.ContractNo == normalizedNo);
        if (duplicateNo)
        {
            return ServiceResult<ContractDto>.Fail(409, "DUPLICATE_CONTRACT_NO", $"ContractNo '{normalizedNo}' already exists.");
        }

        var customer = await _db.Customers.AsNoTracking().FirstOrDefaultAsync(c => c.Id == request.CustomerId);
        if (customer is null)
        {
            return ServiceResult<ContractDto>.Fail(400, "INVALID_CUSTOMER", $"Customer {request.CustomerId} does not exist.");
        }
        if (customer.Status != CustomerStatus.Active)
        {
            return ServiceResult<ContractDto>.Fail(400, "INACTIVE_CUSTOMER", $"Customer '{customer.Name}' is {customer.Status}; must be Active.");
        }

        var contract = new Contract
        {
            ContractNo = normalizedNo,
            CustomerId = request.CustomerId,
            StartDate = request.StartDate,
            EndDate = request.EndDate,
            ContentSummary = string.IsNullOrWhiteSpace(request.ContentSummary) ? null : request.ContentSummary.Trim(),
            RequiredDocumentRef = string.IsNullOrWhiteSpace(request.RequiredDocumentRef) ? null : request.RequiredDocumentRef.Trim(),
            Status = ContractStatus.Draft
        };

        _db.Contracts.Add(contract);
        await _db.SaveChangesAsync();

        contract.Customer = customer;
        return ServiceResult<ContractDto>.Created(MapToDto(contract));
    }

    public async Task<ServiceResult<ContractDto>> UpdateContractAsync(int id, UpdateContractRequest request)
    {
        var contract = await _db.Contracts
            .Include(x => x.Customer)
            .FirstOrDefaultAsync(x => x.Id == id);

        if (contract is null)
        {
            return ServiceResult<ContractDto>.Fail(404, "CONTRACT_NOT_FOUND", $"Contract {id} was not found.");
        }

        // CTR-01: Chỉ cho sửa hợp đồng ở trạng thái Draft hoặc RevisionRequested
        if (!ContractBusinessRules.CanEdit(contract.Status))
        {
            return ServiceResult<ContractDto>.Fail(
                409,
                "CTR-01",
                $"Cannot edit contract '{contract.ContractNo}' while status is '{contract.Status}'. Editing is only allowed in Draft or RevisionRequested."
            );
        }

        // CTR-03: Không cho phép chuyển thẳng Draft -> Approved (hoặc Active) qua API cập nhật
        if (request.Status.HasValue && !ContractBusinessRules.IsAllowedUpdateTransition(contract.Status, request.Status.Value))
        {
            return ServiceResult<ContractDto>.Fail(
                400,
                "CTR-03",
                $"Direct status transition from '{contract.Status}' to '{request.Status.Value}' is not allowed. Use POST /api/contracts/{id}/submit to move to PendingApproval."
            );
        }

        var errors = new List<string>();
        if (string.IsNullOrWhiteSpace(request.ContractNo))
        {
            errors.Add("ContractNo is required.");
        }
        else if (request.ContractNo.Trim().Length > 50)
        {
            errors.Add("ContractNo must not exceed 50 characters.");
        }

        if (request.StartDate.HasValue && request.EndDate.HasValue && request.StartDate.Value > request.EndDate.Value)
        {
            errors.Add("StartDate must be earlier than or equal to EndDate.");
        }

        if (errors.Count > 0)
        {
            return ServiceResult<ContractDto>.Fail(400, "VALIDATION_ERROR", "Invalid contract data.", errors);
        }

        var normalizedNo = request.ContractNo.Trim();
        var duplicateNo = await _db.Contracts.AnyAsync(c => c.ContractNo == normalizedNo && c.Id != id);
        if (duplicateNo)
        {
            return ServiceResult<ContractDto>.Fail(409, "DUPLICATE_CONTRACT_NO", $"ContractNo '{normalizedNo}' already exists.");
        }

        var customer = await _db.Customers.AsNoTracking().FirstOrDefaultAsync(c => c.Id == request.CustomerId);
        if (customer is null)
        {
            return ServiceResult<ContractDto>.Fail(400, "INVALID_CUSTOMER", $"Customer {request.CustomerId} does not exist.");
        }
        if (customer.Status != CustomerStatus.Active)
        {
            return ServiceResult<ContractDto>.Fail(400, "INACTIVE_CUSTOMER", $"Customer '{customer.Name}' is {customer.Status}; must be Active.");
        }

        contract.ContractNo = normalizedNo;
        contract.CustomerId = request.CustomerId;
        contract.StartDate = request.StartDate;
        contract.EndDate = request.EndDate;
        contract.ContentSummary = string.IsNullOrWhiteSpace(request.ContentSummary) ? null : request.ContentSummary.Trim();
        contract.RequiredDocumentRef = string.IsNullOrWhiteSpace(request.RequiredDocumentRef) ? null : request.RequiredDocumentRef.Trim();

        if (request.Status.HasValue)
        {
            contract.Status = request.Status.Value;
        }

        await _db.SaveChangesAsync();
        contract.Customer = customer;
        return ServiceResult<ContractDto>.Ok(MapToDto(contract));
    }

    public async Task<ServiceResult<SubmitContractResponse>> SubmitContractAsync(int id, SubmitContractRequest? request = null)
    {
        var contract = await _db.Contracts
            .Include(x => x.Customer)
            .FirstOrDefaultAsync(x => x.Id == id);

        if (contract is null)
        {
            return ServiceResult<SubmitContractResponse>.Fail(404, "CONTRACT_NOT_FOUND", $"Contract {id} was not found.");
        }

        // AC02 & AC05: Chặn gửi lặp hoặc gửi khi không ở trạng thái Draft/RevisionRequested
        if (!ContractBusinessRules.CanSubmitFromStatus(contract.Status))
        {
            var reason = contract.Status == ContractStatus.PendingApproval
                ? $"Contract '{contract.ContractNo}' has already been submitted (ApprovalReferenceId: {contract.ApprovalReferenceId}). Duplicate submission is not allowed."
                : $"Cannot submit contract '{contract.ContractNo}' when status is '{contract.Status}'. Only Draft or RevisionRequested contracts can be submitted.";

            return ServiceResult<SubmitContractResponse>.Fail(409, "INVALID_STATE", reason);
        }

        // CTR-02: Kiểm tra Customer hợp lệ, ngày hiệu lực, nội dung và tài liệu bắt buộc
        var unmetConditions = ContractBusinessRules.ValidateForSubmission(contract, contract.Customer);
        if (unmetConditions.Count > 0)
        {
            return ServiceResult<SubmitContractResponse>.Fail(
                400,
                "CTR-02",
                "Contract does not meet submission requirements (CTR-02). Status remains unchanged.",
                unmetConditions
            );
        }

        // CTR-03 & AC04: Chỉ chuyển sang PendingApproval và mô phỏng khởi tạo hồ sơ trình duyệt
        var submittedAt = DateTime.UtcNow;
        var approvalRefId = $"APR-{submittedAt:yyyyMMdd}-{contract.Id:D4}";

        contract.Status = ContractStatus.PendingApproval;
        contract.SubmittedAt = submittedAt;
        contract.ApprovalReferenceId = approvalRefId;
        contract.SubmissionComment = string.IsNullOrWhiteSpace(request?.Comment) ? null : request.Comment.Trim();

        await _db.SaveChangesAsync();

        return ServiceResult<SubmitContractResponse>.Ok(new SubmitContractResponse(
            contract.Id,
            contract.ContractNo,
            contract.Status.ToString(),
            approvalRefId,
            submittedAt,
            "Contract submitted for approval successfully (simulated approval workflow)."
        ));
    }

    private static ContractDto MapToDto(Contract contract) => new(
        contract.Id,
        contract.ContractNo,
        contract.CustomerId,
        contract.Customer?.Name ?? string.Empty,
        contract.StartDate,
        contract.EndDate,
        contract.Status.ToString(),
        contract.ContentSummary,
        contract.RequiredDocumentRef,
        contract.ApprovalReferenceId,
        contract.SubmissionComment,
        contract.SubmittedAt
    );
}
