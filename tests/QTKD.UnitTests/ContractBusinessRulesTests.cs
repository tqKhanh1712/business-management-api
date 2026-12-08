namespace QTKD.UnitTests;

using QTKD.Api.Entities;
using QTKD.Api.Services;

public class ContractBusinessRulesTests
{
    // ─────────────────────────────────────────────────────────────────
    // CTR-01: Chỉ cho sửa hợp đồng ở Draft hoặc RevisionRequested
    // ─────────────────────────────────────────────────────────────────
    [Theory]
    [InlineData(ContractStatus.Draft)]
    [InlineData(ContractStatus.RevisionRequested)]
    public void CTR01_CanEdit_WhenDraftOrRevisionRequested_ReturnsTrue(ContractStatus status)
    {
        var result = ContractBusinessRules.CanEdit(status);
        Assert.True(result);
    }

    [Theory]
    [InlineData(ContractStatus.PendingApproval)]
    [InlineData(ContractStatus.Approved)]
    [InlineData(ContractStatus.Rejected)]
    [InlineData(ContractStatus.Active)]
    public void CTR01_CanEdit_WhenNotEditableStatus_ReturnsFalse(ContractStatus status)
    {
        var result = ContractBusinessRules.CanEdit(status);
        Assert.False(result);
    }

    // ─────────────────────────────────────────────────────────────────
    // CTR-02: Chỉ gửi khi Customer Active, ngày hiệu lực, nội dung & tệp bắt buộc hợp lệ
    // ─────────────────────────────────────────────────────────────────
    [Fact]
    public void CTR02_ValidateForSubmission_WhenAllRequirementsMet_ReturnsNoErrors()
    {
        var customer = new Customer { Id = 1, Name = "Công ty Minh Phát", Status = CustomerStatus.Active };
        var contract = new Contract
        {
            Id = 1,
            ContractNo = "HD-2026-018",
            CustomerId = 1,
            StartDate = new DateOnly(2026, 10, 1),
            EndDate = new DateOnly(2027, 9, 30),
            ContentSummary = "Hợp đồng dịch vụ cảng biển",
            RequiredDocumentRef = "HD-2026-018.pdf",
            Status = ContractStatus.Draft
        };

        var errors = ContractBusinessRules.ValidateForSubmission(contract, customer);

        Assert.Empty(errors);
    }

    [Fact]
    public void CTR02_ValidateForSubmission_WhenCustomerIsNull_ReturnsError()
    {
        var contract = CreateValidDraftContract();

        var errors = ContractBusinessRules.ValidateForSubmission(contract, null);

        Assert.Contains(errors, e => e.Contains("does not exist", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void CTR02_ValidateForSubmission_WhenCustomerInactive_ReturnsError()
    {
        var customer = new Customer { Id = 1, Name = "Công ty Ngưng HĐ", Status = CustomerStatus.Inactive };
        var contract = CreateValidDraftContract();

        var errors = ContractBusinessRules.ValidateForSubmission(contract, customer);

        Assert.Contains(errors, e => e.Contains("Active", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void CTR02_ValidateForSubmission_WhenDatesMissing_ReturnsError()
    {
        var customer = new Customer { Id = 1, Name = "Công ty Minh Phát", Status = CustomerStatus.Active };
        var contract = CreateValidDraftContract();
        contract.StartDate = null;
        contract.EndDate = null;

        var errors = ContractBusinessRules.ValidateForSubmission(contract, customer);

        Assert.Contains(errors, e => e.Contains("StartDate and EndDate", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void CTR02_ValidateForSubmission_WhenStartDateAfterEndDate_ReturnsError()
    {
        var customer = new Customer { Id = 1, Name = "Công ty Minh Phát", Status = CustomerStatus.Active };
        var contract = CreateValidDraftContract();
        contract.StartDate = new DateOnly(2027, 10, 1);
        contract.EndDate = new DateOnly(2026, 9, 30);

        var errors = ContractBusinessRules.ValidateForSubmission(contract, customer);

        Assert.Contains(errors, e => e.Contains("earlier than or equal", StringComparison.OrdinalIgnoreCase));
    }

    [Theory]
    [InlineData(null, "doc.pdf")]
    [InlineData("   ", "doc.pdf")]
    [InlineData("Nội dung", null)]
    [InlineData("Nội dung", "")]
    public void CTR02_ValidateForSubmission_WhenContentOrDocumentMissing_ReturnsError(string? content, string? docRef)
    {
        var customer = new Customer { Id = 1, Name = "Công ty Minh Phát", Status = CustomerStatus.Active };
        var contract = CreateValidDraftContract();
        contract.ContentSummary = content;
        contract.RequiredDocumentRef = docRef;

        var errors = ContractBusinessRules.ValidateForSubmission(contract, customer);

        Assert.NotEmpty(errors);
    }

    // ─────────────────────────────────────────────────────────────────
    // CTR-03: Không được chuyển thẳng Draft sang Approved/Active qua PUT
    // ─────────────────────────────────────────────────────────────────
    [Theory]
    [InlineData(ContractStatus.Draft, ContractStatus.Draft)]
    [InlineData(ContractStatus.RevisionRequested, ContractStatus.RevisionRequested)]
    public void CTR03_IsAllowedUpdateTransition_WhenStatusUnchanged_ReturnsTrue(
        ContractStatus current, ContractStatus requested)
    {
        var result = ContractBusinessRules.IsAllowedUpdateTransition(current, requested);
        Assert.True(result);
    }

    [Theory]
    [InlineData(ContractStatus.Draft, ContractStatus.Approved)]
    [InlineData(ContractStatus.Draft, ContractStatus.Active)]
    [InlineData(ContractStatus.Draft, ContractStatus.PendingApproval)]
    [InlineData(ContractStatus.Draft, ContractStatus.RevisionRequested)]
    [InlineData(ContractStatus.RevisionRequested, ContractStatus.Approved)]
    public void CTR03_IsAllowedUpdateTransition_WhenDirectStatusChangeAttempted_ReturnsFalse(
        ContractStatus current, ContractStatus requested)
    {
        var result = ContractBusinessRules.IsAllowedUpdateTransition(current, requested);
        Assert.False(result);
    }

    [Theory]
    [InlineData(ContractStatus.Draft, true)]
    [InlineData(ContractStatus.RevisionRequested, true)]
    [InlineData(ContractStatus.PendingApproval, false)]
    [InlineData(ContractStatus.Approved, false)]
    [InlineData(ContractStatus.Rejected, false)]
    [InlineData(ContractStatus.Active, false)]
    public void US03_CanSubmitFromStatus_ReturnsExpectedResult(ContractStatus status, bool expected)
    {
        var result = ContractBusinessRules.CanSubmitFromStatus(status);
        Assert.Equal(expected, result);
    }

    private static Contract CreateValidDraftContract() => new()
    {
        Id = 1,
        ContractNo = "HD-2026-018",
        CustomerId = 1,
        StartDate = new DateOnly(2026, 10, 1),
        EndDate = new DateOnly(2027, 9, 30),
        ContentSummary = "Hợp đồng dịch vụ cảng biển",
        RequiredDocumentRef = "HD-2026-018.pdf",
        Status = ContractStatus.Draft
    };
}
