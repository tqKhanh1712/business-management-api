namespace QTKD.Api.Dtos;

using QTKD.Api.Entities;

public record ContractDto(
    int Id,
    string ContractNo,
    int CustomerId,
    string CustomerName,
    DateOnly? StartDate,
    DateOnly? EndDate,
    string Status,
    string? ContentSummary = null,
    string? RequiredDocumentRef = null,
    string? ApprovalReferenceId = null,
    string? SubmissionComment = null,
    DateTime? SubmittedAt = null
);

public record CreateContractRequest(
    string ContractNo,
    int CustomerId,
    DateOnly? StartDate = null,
    DateOnly? EndDate = null,
    string? ContentSummary = null,
    string? RequiredDocumentRef = null
);

public record UpdateContractRequest(
    string ContractNo,
    int CustomerId,
    DateOnly? StartDate,
    DateOnly? EndDate,
    string? ContentSummary,
    string? RequiredDocumentRef,
    ContractStatus? Status = null
);

public record SubmitContractRequest(string? Comment = null);

public record SubmitContractResponse(
    int ContractId,
    string ContractNo,
    string Status,
    string ApprovalReferenceId,
    DateTime SubmittedAt,
    string Message
);
