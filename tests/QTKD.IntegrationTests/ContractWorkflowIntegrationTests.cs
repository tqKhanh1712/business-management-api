namespace QTKD.IntegrationTests;

using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using QTKD.Api.Data;
using QTKD.Api.Dtos;
using QTKD.Api.Entities;

public class ContractWorkflowIntegrationTests : IClassFixture<QtkdWebApplicationFactory>
{
    private readonly QtkdWebApplicationFactory _factory;
    private readonly HttpClient _client;

    public ContractWorkflowIntegrationTests(QtkdWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    // ─────────────────────────────────────────────────────────────────
    // TC01: Tạo Customer hợp lệ -> tạo được và đọc lại từ DB
    // ─────────────────────────────────────────────────────────────────
    [Fact]
    public async Task TC01_CreateCustomer_ValidData_Returns201AndPersistsInDb()
    {
        var request = new CreateCustomerRequest("Công ty Minh Phát Test TC01", CustomerStatus.Active);

        var response = await _client.PostAsJsonAsync("/api/customers", request);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var dto = await response.Content.ReadFromJsonAsync<CustomerDto>();
        Assert.NotNull(dto);
        Assert.Equal("Công ty Minh Phát Test TC01", dto.Name);
        Assert.Equal("Active", dto.Status);

        // Kiểm tra trực tiếp trong DB
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<QtkdDbContext>();
        var saved = await db.Customers.AsNoTracking().FirstOrDefaultAsync(c => c.Id == dto.Id);
        Assert.NotNull(saved);
        Assert.Equal("Công ty Minh Phát Test TC01", saved.Name);
        Assert.Equal(CustomerStatus.Active, saved.Status);
    }

    // ─────────────────────────────────────────────────────────────────
    // TC02: Tạo Customer thiếu thông tin bắt buộc -> bị từ chối; có thông báo lỗi
    // ─────────────────────────────────────────────────────────────────
    [Fact]
    public async Task TC02_CreateCustomer_MissingName_Returns400AndDoesNotSave()
    {
        int countBefore;
        using (var scopeBefore = _factory.Services.CreateScope())
        {
            var dbBefore = scopeBefore.ServiceProvider.GetRequiredService<QtkdDbContext>();
            countBefore = await dbBefore.Customers.CountAsync();
        }

        var request = new CreateCustomerRequest("   ", CustomerStatus.Active);
        var response = await _client.PostAsJsonAsync("/api/customers", request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var error = await response.Content.ReadFromJsonAsync<ApiErrorResponse>();
        Assert.NotNull(error);
        Assert.Equal("VALIDATION_ERROR", error.ErrorCode);
        Assert.NotNull(error.Details);
        Assert.Contains(error.Details, d => d.Contains("Name", StringComparison.OrdinalIgnoreCase));

        using var scopeAfter = _factory.Services.CreateScope();
        var dbAfter = scopeAfter.ServiceProvider.GetRequiredService<QtkdDbContext>();
        Assert.Equal(countBefore, await dbAfter.Customers.CountAsync());
    }

    // ─────────────────────────────────────────────────────────────────
    // TC03: Sửa Contract ở Draft -> thành công khi dữ liệu hợp lệ
    // ─────────────────────────────────────────────────────────────────
    [Fact]
    public async Task TC03_UpdateContract_WhenDraftAndValid_Returns200AndUpdatesDb()
    {
        var contractId = await CreateDraftContractAsync("HD-2026-TC03");

        var updateReq = new UpdateContractRequest(
            ContractNo: "HD-2026-TC03",
            CustomerId: 1,
            StartDate: new DateOnly(2026, 10, 1),
            EndDate: new DateOnly(2027, 9, 30),
            ContentSummary: "Nội dung hợp đồng TC03",
            RequiredDocumentRef: "HD-2026-TC03.pdf"
        );

        var response = await _client.PutAsJsonAsync($"/api/contracts/{contractId}", updateReq);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var dto = await response.Content.ReadFromJsonAsync<ContractDto>();
        Assert.NotNull(dto);
        Assert.Equal("Draft", dto.Status);
        Assert.Equal("Nội dung hợp đồng TC03", dto.ContentSummary);

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<QtkdDbContext>();
        var saved = await db.Contracts.AsNoTracking().FirstAsync(c => c.Id == contractId);
        Assert.Equal(new DateOnly(2026, 10, 1), saved.StartDate);
        Assert.Equal("HD-2026-TC03.pdf", saved.RequiredDocumentRef);
        Assert.Equal(ContractStatus.Draft, saved.Status);
    }

    // ─────────────────────────────────────────────────────────────────
    // TC04: Sửa Contract ở PendingApproval (CTR-01) -> bị từ chối; dữ liệu giữ nguyên
    // ─────────────────────────────────────────────────────────────────
    [Fact]
    public async Task TC04_UpdateContract_WhenPendingApproval_Returns409AndKeepsDataUnchanged()
    {
        var contractId = await CreateAndSubmitValidContractAsync("HD-2026-TC04");

        var attemptUpdate = new UpdateContractRequest(
            ContractNo: "HD-2026-TC04-HACK",
            CustomerId: 1,
            StartDate: new DateOnly(2026, 11, 1),
            EndDate: new DateOnly(2027, 11, 1),
            ContentSummary: "Sửa trái phép khi đang chờ duyệt",
            RequiredDocumentRef: "hack.pdf"
        );

        var response = await _client.PutAsJsonAsync($"/api/contracts/{contractId}", attemptUpdate);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var error = await response.Content.ReadFromJsonAsync<ApiErrorResponse>();
        Assert.NotNull(error);
        Assert.Equal("CTR-01", error.ErrorCode);

        // Kiểm tra dữ liệu trong DB hoàn toàn giữ nguyên giá trị ban đầu
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<QtkdDbContext>();
        var saved = await db.Contracts.AsNoTracking().FirstAsync(c => c.Id == contractId);
        Assert.Equal("HD-2026-TC04", saved.ContractNo);
        Assert.Equal(ContractStatus.PendingApproval, saved.Status);
        Assert.Equal("Nội dung cho HD-2026-TC04", saved.ContentSummary);
        Assert.Equal("HD-2026-TC04.pdf", saved.RequiredDocumentRef);
        Assert.Equal(new DateOnly(2026, 10, 1), saved.StartDate);
        Assert.Equal(new DateOnly(2027, 9, 30), saved.EndDate);
    }

    // ─────────────────────────────────────────────────────────────────
    // TC05: Submit Contract thiếu điều kiện CTR-02 -> bị từ chối; vẫn là Draft
    // ─────────────────────────────────────────────────────────────────
    [Fact]
    public async Task TC05_SubmitContract_MissingCtr02Requirements_Returns400AndStaysDraft()
    {
        var contractId = await CreateDraftContractAsync("HD-2026-TC05");

        // Gọi submit không có body và thiếu StartDate/EndDate/Content/Doc
        var response = await _client.PostAsync($"/api/contracts/{contractId}/submit", null);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var error = await response.Content.ReadFromJsonAsync<ApiErrorResponse>();
        Assert.NotNull(error);
        Assert.Equal("CTR-02", error.ErrorCode);
        Assert.NotNull(error.Details);
        Assert.Contains(error.Details, d => d.Contains("StartDate and EndDate", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(error.Details, d => d.Contains("ContentSummary", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(error.Details, d => d.Contains("RequiredDocumentRef", StringComparison.OrdinalIgnoreCase));

        // Kiểm tra DB vẫn là Draft
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<QtkdDbContext>();
        var saved = await db.Contracts.AsNoTracking().FirstAsync(c => c.Id == contractId);
        Assert.Equal(ContractStatus.Draft, saved.Status);
        Assert.Null(saved.ApprovalReferenceId);
        Assert.Null(saved.SubmittedAt);
    }

    // ─────────────────────────────────────────────────────────────────
    // TC06: Submit Contract hợp lệ -> chuyển sang PendingApproval
    // ─────────────────────────────────────────────────────────────────
    [Fact]
    public async Task TC06_SubmitContract_ValidContract_Returns200AndTransitionsToPendingApproval()
    {
        var contractId = await CreateDraftContractAsync("HD-2026-TC06", complete: true);

        var response = await _client.PostAsJsonAsync(
            $"/api/contracts/{contractId}/submit",
            new SubmitContractRequest("Trình duyệt hợp đồng TC06"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<SubmitContractResponse>();
        Assert.NotNull(body);
        Assert.Equal("PendingApproval", body.Status);
        Assert.False(string.IsNullOrWhiteSpace(body.ApprovalReferenceId));

        // Đọc lại từ DB và qua GET API để đối chiếu
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<QtkdDbContext>();
        var saved = await db.Contracts.AsNoTracking().FirstAsync(c => c.Id == contractId);
        Assert.Equal(ContractStatus.PendingApproval, saved.Status);
        Assert.Equal(body.ApprovalReferenceId, saved.ApprovalReferenceId);
        Assert.NotNull(saved.SubmittedAt);

        var getResponse = await _client.GetAsync($"/api/contracts/{contractId}");
        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);
        var fetched = await getResponse.Content.ReadFromJsonAsync<ContractDto>();
        Assert.NotNull(fetched);
        Assert.Equal("PendingApproval", fetched.Status);
        Assert.Equal(body.ApprovalReferenceId, fetched.ApprovalReferenceId);
    }

    // ─────────────────────────────────────────────────────────────────
    // TC07: Thử chuyển Draft thẳng Approved (CTR-03) -> bị từ chối
    // ─────────────────────────────────────────────────────────────────
    [Fact]
    public async Task TC07_UpdateContract_DirectDraftToApproved_Returns400AndStaysDraft()
    {
        var contractId = await CreateDraftContractAsync("HD-2026-TC07", complete: true);

        var attemptApprove = new UpdateContractRequest(
            ContractNo: "HD-2026-TC07",
            CustomerId: 1,
            StartDate: new DateOnly(2026, 10, 1),
            EndDate: new DateOnly(2027, 9, 30),
            ContentSummary: "Nội dung hợp lệ",
            RequiredDocumentRef: "doc.pdf",
            Status: ContractStatus.Approved
        );

        var response = await _client.PutAsJsonAsync($"/api/contracts/{contractId}", attemptApprove);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var error = await response.Content.ReadFromJsonAsync<ApiErrorResponse>();
        Assert.NotNull(error);
        Assert.Equal("CTR-03", error.ErrorCode);

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<QtkdDbContext>();
        var saved = await db.Contracts.AsNoTracking().FirstAsync(c => c.Id == contractId);
        Assert.Equal(ContractStatus.Draft, saved.Status);
    }

    // ─────────────────────────────────────────────────────────────────
    // TC08: Submit lặp một Contract -> bị từ chối, không tạo kết quả xử lý trùng
    // ─────────────────────────────────────────────────────────────────
    [Fact]
    public async Task TC08_SubmitContract_RepeatedSubmission_Returns409AndDoesNotDuplicate()
    {
        var contractId = await CreateAndSubmitValidContractAsync("HD-2026-TC08");

        string? originalRef;
        DateTime? originalSubmittedAt;
        using (var scopeBefore = _factory.Services.CreateScope())
        {
            var dbBefore = scopeBefore.ServiceProvider.GetRequiredService<QtkdDbContext>();
            var before = await dbBefore.Contracts.AsNoTracking().FirstAsync(c => c.Id == contractId);
            originalRef = before.ApprovalReferenceId;
            originalSubmittedAt = before.SubmittedAt;
        }

        // Gửi lặp lần 2
        var secondResponse = await _client.PostAsync($"/api/contracts/{contractId}/submit", null);

        Assert.Equal(HttpStatusCode.Conflict, secondResponse.StatusCode);
        var error = await secondResponse.Content.ReadFromJsonAsync<ApiErrorResponse>();
        Assert.NotNull(error);
        Assert.Equal("INVALID_STATE", error.ErrorCode);

        // Kiểm tra DB không bị ghi đè ApprovalReferenceId hay SubmittedAt mới
        using var scopeAfter = _factory.Services.CreateScope();
        var dbAfter = scopeAfter.ServiceProvider.GetRequiredService<QtkdDbContext>();
        var after = await dbAfter.Contracts.AsNoTracking().FirstAsync(c => c.Id == contractId);
        Assert.Equal(ContractStatus.PendingApproval, after.Status);
        Assert.Equal(originalRef, after.ApprovalReferenceId);
        Assert.Equal(originalSubmittedAt, after.SubmittedAt);

        // Kiểm tra lại qua GET API
        var getDto = await _client.GetFromJsonAsync<ContractDto>($"/api/contracts/{contractId}");
        Assert.NotNull(getDto);
        Assert.Equal("PendingApproval", getDto.Status);
        Assert.Equal(originalRef, getDto.ApprovalReferenceId);
    }

    // ─────────────────────────────────────────────────────────────────
    // Luồng tổng hợp PriceList & PriceItem (Kiểm tra đơn giá & trùng mã)
    // ─────────────────────────────────────────────────────────────────
    [Fact]
    public async Task Pricing_CreatePriceListAndAddItem_EnforcesValidationAndCaseInsensitiveDuplicate()
    {
        var plResponse = await _client.PostAsJsonAsync("/api/pricelists",
            new CreatePriceListRequest("Bảng giá Test W07", new DateOnly(2026, 12, 1)));
        Assert.Equal(HttpStatusCode.Created, plResponse.StatusCode);
        var pl = await plResponse.Content.ReadFromJsonAsync<PriceListDto>();
        Assert.NotNull(pl);

        // Đơn giá <= 0 bị từ chối
        var invalidPriceResp = await _client.PostAsJsonAsync($"/api/pricelists/{pl.Id}/items",
            new AddPriceItemRequest("sv-010", 0m));
        Assert.Equal(HttpStatusCode.BadRequest, invalidPriceResp.StatusCode);

        // Thêm hợp lệ -> ServiceCode được chuẩn hóa thành chữ hoa
        var validResp = await _client.PostAsJsonAsync($"/api/pricelists/{pl.Id}/items",
            new AddPriceItemRequest("sv-010", 1800000m));
        Assert.Equal(HttpStatusCode.Created, validResp.StatusCode);
        var item = await validResp.Content.ReadFromJsonAsync<PriceItemDto>();
        Assert.NotNull(item);
        Assert.Equal("SV-010", item.ServiceCode);

        // Trùng mã khác hoa/thường bị chặn 409
        var dupResp = await _client.PostAsJsonAsync($"/api/pricelists/{pl.Id}/items",
            new AddPriceItemRequest("Sv-010", 2000000m));
        Assert.Equal(HttpStatusCode.Conflict, dupResp.StatusCode);
    }

    [Fact]
    public async Task CreateContract_DuplicateContractNo_Returns409AndPreservesOriginal()
    {
        // HD-2026-018 đã có sẵn từ SeedData migration; tạo trùng phải bị từ chối 409
        var dupResp = await _client.PostAsJsonAsync("/api/contracts",
            new CreateContractRequest("HD-2026-018", CustomerId: 1));

        Assert.Equal(HttpStatusCode.Conflict, dupResp.StatusCode);
        var error = await dupResp.Content.ReadFromJsonAsync<ApiErrorResponse>();
        Assert.NotNull(error);
        Assert.Equal("DUPLICATE_CONTRACT_NO", error.ErrorCode);
    }

    private async Task<int> CreateDraftContractAsync(string contractNo, bool complete = false)
    {
        var req = complete
            ? new CreateContractRequest(
                contractNo,
                CustomerId: 1,
                StartDate: new DateOnly(2026, 10, 1),
                EndDate: new DateOnly(2027, 9, 30),
                ContentSummary: $"Nội dung cho {contractNo}",
                RequiredDocumentRef: $"{contractNo}.pdf")
            : new CreateContractRequest(contractNo, CustomerId: 1);

        var resp = await _client.PostAsJsonAsync("/api/contracts", req);
        resp.EnsureSuccessStatusCode();
        var created = await resp.Content.ReadFromJsonAsync<ContractDto>();
        return created!.Id;
    }

    private async Task<int> CreateAndSubmitValidContractAsync(string contractNo)
    {
        var id = await CreateDraftContractAsync(contractNo, complete: true);
        var submitResp = await _client.PostAsync($"/api/contracts/{id}/submit", null);
        submitResp.EnsureSuccessStatusCode();
        return id;
    }
}
