# BÁO CÁO KIỂM THỬ TỰ ĐỘNG — TUẦN 07 (xUnit)

## 1. Kiến trúc bộ kiểm thử (`tests/`)

Bộ kiểm thử được tách làm 2 project độc lập theo đúng yêu cầu Tuần 07:

| Project | Loại kiểm thử | Phạm vi | CSDL sử dụng |
|---|---|---|---|
| `tests/QTKD.UnitTests` | Unit Test | Logic nghiệp vụ thuần túy trong `ContractBusinessRules` (`CTR-01`, `CTR-02`, `CTR-03`, `US03`) | Không dùng DB (pure unit test) |
| `tests/QTKD.IntegrationTests` | Integration Test | Gọi API thực tế qua `WebApplicationFactory<Program>`, kiểm tra HTTP status, JSON response và dữ liệu thực tế lưu trong DB | `InMemoryDatabase` riêng biệt (`QtkdTestDb_<Guid>`) — **tuyệt đối không đụng DB `qtkd_dev`** |

---

## 2. Kết quả bảng Test Case tối thiểu (TC01 – TC08)

Tất cả 8 test case yêu cầu đều đã được **tự động hóa 100%** trong `tests/QTKD.IntegrationTests/ContractWorkflowIntegrationTests.cs`:

| Mã TC | Dữ liệu / Thao tác | Kết quả mong đợi | Trạng thái | Hình thức | Test Method tương ứng |
|---|---|---|---|---|---|
| **TC01** | Tạo Customer hợp lệ (`POST /api/customers`) | Tạo được (`201 Created`) và đọc lại đúng từ DB | **Pass** | Tự động (xUnit) | `TC01_CreateCustomer_ValidData_Returns201AndPersistsInDb` |
| **TC02** | Tạo Customer thiếu thông tin bắt buộc (`Name` rỗng) | Bị từ chối (`400 Bad Request`), có thông báo lỗi, không lưu DB | **Pass** | Tự động (xUnit) | `TC02_CreateCustomer_MissingName_Returns400AndDoesNotSave` |
| **TC03** | Sửa Contract ở `Draft` (`PUT /api/contracts/{id}`) | Thành công (`200 OK`) khi dữ liệu hợp lệ, DB cập nhật đúng | **Pass** | Tự động (xUnit) | `TC03_UpdateContract_WhenDraftAndValid_Returns200AndUpdatesDb` |
| **TC04** | Sửa Contract ở `PendingApproval` (`CTR-01`) | Bị từ chối (`409 Conflict`, `CTR-01`), dữ liệu giữ nguyên | **Pass** | Tự động (xUnit) | `TC04_UpdateContract_WhenPendingApproval_Returns409AndKeepsDataUnchanged` |
| **TC05** | Submit Contract thiếu điều kiện `CTR-02` | Bị từ chối (`400 Bad Request`, `CTR-02`), vẫn là `Draft` | **Pass** | Tự động (xUnit) | `TC05_SubmitContract_MissingCtr02Requirements_Returns400AndStaysDraft` |
| **TC06** | Submit Contract hợp lệ (`POST /api/contracts/{id}/submit`) | Chuyển sang `PendingApproval` (`200 OK`), lưu DB | **Pass** | Tự động (xUnit) | `TC06_SubmitContract_ValidContract_Returns200AndTransitionsToPendingApproval` |
| **TC07** | Thử chuyển `Draft` thẳng `Approved` (`CTR-03`) | Bị từ chối (`400 Bad Request`, `CTR-03`), DB vẫn `Draft` | **Pass** | Tự động (xUnit) | `TC07_UpdateContract_DirectDraftToApproved_Returns400AndStaysDraft` |
| **TC08** | Submit lặp một Contract đã `PendingApproval` | Bị từ chối (`409 Conflict`, `INVALID_STATE`), không tạo xử lý trùng | **Pass** | Tự động (xUnit) | `TC08_SubmitContract_RepeatedSubmission_Returns409AndDoesNotDuplicate` |

> Ngoài 8 test case trên, bộ test còn bổ sung thêm:
> - **27 Unit Tests** kiểm tra toàn diện các nhánh đúng/sai của `CTR-01`, `CTR-02`, `CTR-03`, `US03` trong `QTKD.UnitTests`.
> - **1 Integration Test** cho nghiệp vụ bảng giá (`Pricing_CreatePriceListAndAddItem_EnforcesValidationAndCaseInsensitiveDuplicate`).

---

## 3. Lỗi đã phát hiện & Khắc phục trong quá trình kiểm thử

### Lỗi 1: Gọi `POST /api/contracts/{id}/submit` không có body bị lỗi model binding
- **Cách tái hiện:** Gửi HTTP `POST /api/contracts/1/submit` với request body rỗng hoàn toàn (`null` / không gửi `{}`).
- **Nguyên nhân:** Trong ASP.NET Core `[ApiController]`, thuộc tính `[FromBody]` mặc định đặt `EmptyBodyBehavior = EmptyBodyBehavior.Disallow`, dẫn đến trả lỗi 400 của framework (`"A non-empty request body is required."`) thay vì chạy vào service để kiểm tra `CTR-02` hoặc xử lý submit hợp lệ.
- **Cách sửa & Commit:** Bổ sung `[FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)]` tại `ContractsController.Submit` (Commit `75b3ab5`), và đã được kiểm chứng tự động bằng `TC05` và `TC08` khi gọi `PostAsync(..., null)`.

### Lỗi 2: `IsAllowedUpdateTransition` cho phép `PUT` chuyển `Draft` sang `RevisionRequested`
- **Cách tái hiện:** Gửi `PUT /api/contracts/{id}` kèm `"status": "RevisionRequested"` khi hợp đồng đang ở `Draft`.
- **Nguyên nhân:** Điều kiện cũ chỉ chặn `Approved`/`Active` nhưng cho phép trả về `true` với `RevisionRequested` — trong khi trạng thái này chỉ được đặt bởi người duyệt.
- **Cách sửa & Commit:** Siết lại `ContractBusinessRules.IsAllowedUpdateTransition` thành `requestedStatus == currentStatus` (Commit `75b3ab5`).

### Lỗi 3: Chuẩn hóa `ServiceCode` khi kiểm tra trùng trong `PriceList`
- **Cách tái hiện:** Bảng giá đã có `SV-001`, thêm mới `sv-001` (chữ thường) bị lọt qua kiểm tra trùng.
- **Nguyên nhân:** `PriceListService.AddPriceItemAsync` trước đó chỉ gọi `.Trim()` mà chưa chuẩn hóa chữ hoa.
- **Cách sửa & Commit:** Đổi sang `.Trim().ToUpperInvariant()` (Commit `75b3ab5`), và đã được kiểm chứng tự động trong `Pricing_CreatePriceListAndAddItem_EnforcesValidationAndCaseInsensitiveDuplicate`.

---

## 4. Minh chứng chạy `dotnet test`

- **Lệnh thực thi:** `dotnet test`
- **Kết quả:**
  - `QTKD.UnitTests`: **27 Passed, 0 Failed**
  - `QTKD.IntegrationTests`: **9 Passed, 0 Failed**
  - **Tổng cộng: 36/36 Passed**
- **File kết quả TRX lưu tại:**
  - [`docs/unit-tests.trx`](unit-tests.trx)
  - [`docs/integration-tests.trx`](integration-tests.trx)
