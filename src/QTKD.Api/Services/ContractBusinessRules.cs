namespace QTKD.Api.Services;

using QTKD.Api.Entities;

/// <summary>
/// Tập trung các quy tắc nghiệp vụ cốt lõi (CTR-01, CTR-02, CTR-03) để dễ kiểm thử đơn vị (Unit Test).
/// </summary>
public static class ContractBusinessRules
{
    /// <summary>
    /// CTR-01: Chỉ cho phép chỉnh sửa hợp đồng khi đang ở trạng thái Draft hoặc RevisionRequested.
    /// </summary>
    public static bool CanEdit(ContractStatus status)
        => status is ContractStatus.Draft or ContractStatus.RevisionRequested;

    /// <summary>
    /// Kiểm tra hợp đồng có đang ở trạng thái được phép gửi trình duyệt (US03).
    /// </summary>
    public static bool CanSubmitFromStatus(ContractStatus status)
        => status is ContractStatus.Draft or ContractStatus.RevisionRequested;

    /// <summary>
    /// CTR-03: Không cho phép chuyển thẳng từ Draft (hoặc RevisionRequested) sang Approved/Active.
    /// Khi cập nhật thông tin hợp đồng, chỉ giữ ở trạng thái chỉnh sửa hợp lệ.
    /// </summary>
    public static bool IsAllowedUpdateTransition(ContractStatus currentStatus, ContractStatus requestedStatus)
    {
        if (currentStatus == ContractStatus.Draft && requestedStatus == ContractStatus.Approved)
            return false;

        if (currentStatus == ContractStatus.Draft && requestedStatus == ContractStatus.Active)
            return false;

        if (currentStatus == ContractStatus.RevisionRequested && requestedStatus is ContractStatus.Approved or ContractStatus.Active)
            return false;

        return requestedStatus is ContractStatus.Draft or ContractStatus.RevisionRequested;
    }

    /// <summary>
    /// CTR-02: Kiểm tra đầy đủ điều kiện gửi hợp đồng trình duyệt:
    /// - Customer tồn tại và đang Active
    /// - StartDate và EndDate hợp lệ (không null và StartDate &lt;= EndDate)
    /// - Nội dung và tài liệu bắt buộc đã được bổ sung (giả định demo: ContentSummary, RequiredDocumentRef)
    /// </summary>
    public static List<string> ValidateForSubmission(Contract contract, Customer? customer)
    {
        var errors = new List<string>();

        if (customer is null)
        {
            errors.Add("Customer does not exist.");
        }
        else if (customer.Status != CustomerStatus.Active)
        {
            errors.Add($"Customer '{customer.Name}' is {customer.Status}; only Active customers are allowed.");
        }

        if (!contract.StartDate.HasValue || !contract.EndDate.HasValue)
        {
            errors.Add("StartDate and EndDate are required before submission.");
        }
        else if (contract.StartDate.Value > contract.EndDate.Value)
        {
            errors.Add("StartDate must be earlier than or equal to EndDate.");
        }

        if (string.IsNullOrWhiteSpace(contract.ContentSummary))
        {
            errors.Add("ContentSummary (required contract content) is missing.");
        }

        if (string.IsNullOrWhiteSpace(contract.RequiredDocumentRef))
        {
            errors.Add("RequiredDocumentRef (required attachment reference) is missing.");
        }

        return errors;
    }
}
