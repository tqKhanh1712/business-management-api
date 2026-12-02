namespace QTKD.Api.Entities;

public class Contract
{
    public int Id { get; set; }
    public string ContractNo { get; set; } = string.Empty;
    public int CustomerId { get; set; }
    public Customer? Customer { get; set; }
    public DateOnly? StartDate { get; set; }
    public DateOnly? EndDate { get; set; }
    public ContractStatus Status { get; set; } = ContractStatus.Draft;

    // Tuần 06 — Trường phục vụ US03 & CTR-02 (giả định demo cho nội dung và tài liệu bắt buộc)
    public string? ContentSummary { get; set; }
    public string? RequiredDocumentRef { get; set; }

    // Tuần 06 — Trường mô phỏng kết quả gửi trình duyệt (chưa có module Approval đầy đủ)
    public string? ApprovalReferenceId { get; set; }
    public string? SubmissionComment { get; set; }
    public DateTime? SubmittedAt { get; set; }
}
