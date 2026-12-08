# TÀI LIỆU API & ĐỐI CHIẾU NGHIỆP VỤ — TUẦN 06 (US03 & CTR-01..03)

## 1. Phân tích US03 — Gửi hợp đồng trình duyệt (Từ Phase 1)

### 1.1. Điều kiện gửi hợp đồng (Preconditions & CTR-02)
- **Trạng thái hợp lệ trước khi gửi:** `Draft` hoặc `RevisionRequested` *(mở rộng hợp lý từ `Draft` để hỗ trợ gửi lại ngay sau khi chỉnh sửa theo `CTR-01`; xem chi tiết tại [`docs/phase1-mapping.md`](phase1-mapping.md))*.
- **Khách hàng hợp lệ:** `Customer` được tham chiếu phải tồn tại và có trạng thái `Active`.
- **Ngày hiệu lực hợp lệ:** `StartDate` và `EndDate` không được null, và `StartDate <= EndDate`.
- **Nội dung và tài liệu bắt buộc (Giả định demo):**
  - `ContentSummary` không được trống (đại diện cho nội dung bắt buộc của hợp đồng).
  - `RequiredDocumentRef` không được trống (đại diện cho tệp/tài liệu đính kèm bắt buộc).
  > ⚠️ **Lưu ý giả định cần xác nhận (theo Slide 16 Phase 1):** Tài liệu Phase 1 ghi nhận *"Exact required files/content for each contract type — Needs Confirmation"*. Do đó, hai trường `ContentSummary` và `RequiredDocumentRef` là **giả định dùng trong bản demo Tuần 06**, không tự xem là đặc tả chính thức cố định cho mọi loại hợp đồng.

### 1.2. Trạng thái trước / sau và các trường hợp từ chối
- **Thành công (`200 OK`):** Chuyển trạng thái từ `Draft` (hoặc `RevisionRequested`) ➔ `PendingApproval`, sinh mã hồ sơ trình duyệt mô phỏng `ApprovalReferenceId` (`APR-yyyyMMdd-xxxx`) và ghi `SubmittedAt`.
- **Từ chối do không đạt CTR-02 (`400 Bad Request`):** Thiếu khách hàng Active, thiếu ngày hiệu lực, `StartDate > EndDate`, thiếu `ContentSummary` hoặc thiếu `RequiredDocumentRef`. Dữ liệu hợp đồng giữ nguyên, không đổi trạng thái.
- **Từ chối do sai trạng thái / gửi lặp (`409 Conflict`):** Hợp đồng đã ở `PendingApproval`, `Approved`, `Rejected` hoặc `Active`. Lần gửi thứ 2 không tạo thêm hồ sơ trình duyệt trùng lặp.
- **Từ chối do không tìm thấy (`404 Not Found`):** `Contract` không tồn tại.

### 1.3. Cách mô phỏng việc gửi duyệt & Giới hạn phiên bản hiện tại
- **Cách mô phỏng:** Vì phạm vi Phase 2 chưa yêu cầu xây dựng đầy đủ module Approval/Workflow Engine, khi `POST /api/contracts/{id}/submit` thành công, hệ thống gán `Status = PendingApproval`, lưu `SubmittedAt` (UTC) và sinh mã tham chiếu mô phỏng `ApprovalReferenceId` (`APR-yyyyMMdd-xxxx`).
- **Giới hạn hiện tại:**
  1. Chưa có luồng duyệt thực tế (`Approve` / `Reject` / `RequestRevision`).
  2. Chưa xây dựng xác thực/phân quyền người dùng (`403 Unauthorized` trong AC01).
  3. Chưa lưu file vật lý thực tế (chỉ lưu mã/tên tham chiếu `RequiredDocumentRef`).
  4. Chưa dùng concurrency token (`xmin` của PostgreSQL) để khóa lạc quan khi có 2 request `submit` gửi song song đồng thời cùng mili-giây (hiện tại xử lý tốt trường hợp gửi lặp tuần tự).

---

## 2. Bảng đối chiếu US03 & CTR-01..03 với Mã nguồn

| Mã quy tắc / Tiêu chí | Ý nghĩa | File & Hàm xử lý tương ứng | Hành vi kiểm tra & HTTP Status | Test chứng minh (Tuần 07) |
|---|---|---|---|---|
| **CTR-01** | Chỉ cho sửa hợp đồng ở `Draft` hoặc `RevisionRequested` | `ContractBusinessRules.CanEdit` (`src/QTKD.Api/Services/ContractBusinessRules.cs`) & `ContractService.UpdateContractAsync` (`src/QTKD.Api/Services/ContractService.cs`) | Sửa khi đang `PendingApproval` / `Approved` ➔ Trả `409 Conflict` (`errorCode: "CTR-01"`), dữ liệu không đổi. | `TC03`, `TC04` + Unit Tests `CTR01_*` |
| **CTR-02** | Chỉ gửi khi Customer Active, ngày hiệu lực, nội dung & tài liệu bắt buộc hợp lệ | `ContractBusinessRules.ValidateForSubmission` (`src/QTKD.Api/Services/ContractBusinessRules.cs`) & `ContractService.SubmitContractAsync` (`src/QTKD.Api/Services/ContractService.cs`) | Thiếu bất kỳ điều kiện nào ➔ Trả `400 Bad Request` (`errorCode: "CTR-02"` + `details`), trạng thái giữ nguyên `Draft`. | `TC05`, `TC06` + Unit Tests `CTR02_*` |
| **CTR-03** | Không được chuyển thẳng `Draft` sang `Approved` (hoặc đổi trạng thái trực tiếp qua `PUT`) | `ContractBusinessRules.IsAllowedUpdateTransition` (`src/QTKD.Api/Services/ContractBusinessRules.cs`) & `ContractService.UpdateContractAsync` (`src/QTKD.Api/Services/ContractService.cs`) | Gửi `status` khác trạng thái hiện tại qua `PUT` (ví dụ `Approved`) ➔ Trả `400 Bad Request` (`errorCode: "CTR-03"`). `Submit` chỉ chuyển sang `PendingApproval`. | `TC07` + Unit Tests `CTR03_*` |
| **US03 — Chống gửi lặp (AC05)** | Gửi cùng một hợp đồng 2 lần không tạo thêm lần xử lý tương đương | `ContractBusinessRules.CanSubmitFromStatus` (`src/QTKD.Api/Services/ContractBusinessRules.cs`) & `ContractService.SubmitContractAsync` (`src/QTKD.Api/Services/ContractService.cs`) | Gửi lần 2 khi đã ở `PendingApproval` ➔ Trả `409 Conflict` (`errorCode: "INVALID_STATE"`), giữ nguyên `ApprovalReferenceId` cũ. | `TC08` + Unit Tests `US03_*` |

---

## 2.1. Mẫu phản hồi lỗi chung & Bảng mã lỗi API

Mọi API trả lỗi theo cấu trúc thống nhất `ApiErrorResponse` (`src/QTKD.Api/Dtos/ApiErrorResponse.cs`):
```json
{
  "errorCode": "CTR-02",
  "message": "Mô tả ngắn gọn lỗi nghiệp vụ.",
  "details": ["Chi tiết lỗi 1", "Chi tiết lỗi 2"]
}
```

| Mã lỗi (`errorCode`) | HTTP Status | Ý nghĩa |
|---|---|---|
| `VALIDATION_ERROR` | `400 Bad Request` | Dữ liệu đầu vào thiếu hoặc sai định dạng (VD: thiếu `Customer.Name`, `UnitPrice <= 0`). |
| `CTR-02` | `400 Bad Request` | Hợp đồng chưa đủ điều kiện gửi duyệt (thiếu Customer Active, ngày hiệu lực, nội dung hoặc tệp bắt buộc). |
| `CTR-03` | `400 Bad Request` | Cố tình đổi trạng thái trực tiếp qua `PUT` (chặn `Draft -> Approved`). |
| `CTR-01` | `409 Conflict` | Cố tình sửa hợp đồng khi trạng thái không phải `Draft` hoặc `RevisionRequested`. |
| `INVALID_STATE` | `409 Conflict` | Gửi duyệt lặp hợp đồng đã ở `PendingApproval` hoặc trạng thái không hợp lệ để submit. |
| `DUPLICATE_CONTRACT_NO` | `409 Conflict` | Trùng mã hợp đồng `ContractNo`. |
| `DUPLICATE_SERVICE_CODE` | `409 Conflict` | Trùng `ServiceCode` trong cùng `PriceList` (không phân biệt hoa/thường). |
| `*_NOT_FOUND` | `404 Not Found` | Không tìm thấy `Customer`, `Contract`, hoặc `PriceList` theo `id`. |

---

## 3. Danh sách API & Request / Response mẫu (Từ Swagger)

### 3.1. Customer APIs (`/api/customers`)
- `GET /api/customers` — Lấy danh sách khách hàng
- `GET /api/customers/{id}` — Lấy chi tiết khách hàng
- `POST /api/customers` — Tạo mới khách hàng
  - **Request:**
    ```json
    {
      "name": "Công ty Thành Công",
      "status": "Active"
    }
    ```
  - **Response (`201 Created`):**
    ```json
    {
      "id": 3,
      "name": "Công ty Thành Công",
      "status": "Active"
    }
    ```
- `PUT /api/customers/{id}` — Cập nhật khách hàng

### 3.2. Contract APIs (`/api/contracts`)
- `GET /api/contracts` — Lấy danh sách hợp đồng
- `GET /api/contracts/{id}` — Lấy chi tiết hợp đồng
- `POST /api/contracts` — Tạo mới hợp đồng (mặc định `Draft`)
  - **Request (tạo Draft thiếu thông tin để demo CTR-02):**
    ```json
    {
      "contractNo": "HD-2026-019",
      "customerId": 1
    }
    ```
  - **Response (`201 Created`):**
    ```json
    {
      "id": 2,
      "contractNo": "HD-2026-019",
      "customerId": 1,
      "customerName": "Công ty Minh Phát",
      "startDate": null,
      "endDate": null,
      "status": "Draft",
      "contentSummary": null,
      "requiredDocumentRef": null,
      "approvalReferenceId": null,
      "submissionComment": null,
      "submittedAt": null
    }
    ```
- `PUT /api/contracts/{id}` — Bổ sung/cập nhật hợp đồng (`status` là `ContractStatus?` nullable — bỏ trống hoặc `null` sẽ giữ nguyên trạng thái hiện tại; kiểm tra CTR-01, CTR-03)
  - **Request (bổ sung đầy đủ thông tin):**
    ```json
    {
      "contractNo": "HD-2026-019",
      "customerId": 1,
      "startDate": "2026-10-01",
      "endDate": "2027-09-30",
      "contentSummary": "Hợp đồng dịch vụ cảng biển năm 2026-2027",
      "requiredDocumentRef": "HD-2026-019-signed-draft.pdf"
    }
    ```
- `POST /api/contracts/{id}/submit` — **US03: Gửi hợp đồng trình duyệt** *(Body là tùy chọn: có thể gửi kèm `{ "comment": "..." }` hoặc để trống hoàn toàn không có body)*
  - **Request (tùy chọn):**
    ```json
    {
      "comment": "Kính trình duyệt hợp đồng HD-2026-019"
    }
    ```
  - **Response Thành công (`200 OK`):**
    ```json
    {
      "contractId": 2,
      "contractNo": "HD-2026-019",
      "status": "PendingApproval",
      "approvalReferenceId": "APR-20261202-0002",
      "submittedAt": "2026-12-02T19:24:59.2483481Z",
      "message": "Contract submitted for approval successfully (simulated approval workflow)."
    }
    ```
  - **Response Lỗi thiếu điều kiện CTR-02 (`400 Bad Request`):**
    ```json
    {
      "errorCode": "CTR-02",
      "message": "Contract does not meet submission requirements (CTR-02). Status remains unchanged.",
      "details": [
        "StartDate and EndDate are required before submission.",
        "ContentSummary (required contract content) is missing.",
        "RequiredDocumentRef (required attachment reference) is missing."
      ]
    }
    ```
  - **Response Lỗi gửi lặp (`409 Conflict`):**
    ```json
    {
      "errorCode": "INVALID_STATE",
      "message": "Contract 'HD-2026-019' has already been submitted (ApprovalReferenceId: APR-20261202-0002). Duplicate submission is not allowed.",
      "details": null
    }
    ```

### 3.3. Pricing APIs (`/api/pricelists`)
- `GET /api/pricelists` — Xem danh sách bảng giá kèm các `PriceItem`
- `GET /api/pricelists/{id}` — Xem chi tiết bảng giá
- `POST /api/pricelists` — Tạo mới bảng giá
  - **Request:** `{ "name": "Bảng giá Q4 2026", "effectiveDate": "2026-10-01" }`
- `GET /api/pricelists/{id}/items` — Xem danh sách đơn giá thuộc bảng giá
- `POST /api/pricelists/{id}/items` — Thêm đơn giá vào bảng giá (chuẩn hóa `ServiceCode` viết hoa, kiểm tra `UnitPrice > 0`, không trùng `ServiceCode`)
  - **Request:** `{ "serviceCode": "SV-003", "unitPrice": 3500000 }`
