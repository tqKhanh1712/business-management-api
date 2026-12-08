# ĐỐI CHIẾU THIẾT KẾ PHASE 1 VỚI MÃ NGUỒN PHASE 2

Tài liệu đối chiếu giữa đặc tả Phase 1 (`Week_02_Requirements_Analysis_QTKD.pdf`) và mã nguồn thực thi ở Phase 2 (Tuần 05–07).

---

## 0. User Story US03 & Quy tắc nghiệp vụ gốc (Nguyên văn từ Phase 1)

* **US03 — User Story (Slide 6 & 16):**
  > *"As a Sales Staff member, I want to submit a completed contract for approval, so it can be reviewed and approved through the defined process."*
* **Source Rules (Slide 5):**
  * **CTR-01:** *"Editing is allowed only in Draft or Revision Requested."*
  * **CTR-02:** *"Submission requires a valid customer, valid effective dates, and all mandatory information."*
  * **CTR-03:** *"No direct transition from Draft to Approved."*

---

## 1. Sơ đồ trạng thái hợp đồng (State Machine Diagram — Slide 10)

| Trạng thái Phase 1 (Slide 10) | Enum `ContractStatus` trong Phase 2 | Ghi chú tương thích |
|---|---|---|
| `Draft` | `ContractStatus.Draft` | Khớp 100% |
| `Pending Approval` | `ContractStatus.PendingApproval` | Khớp 100% |
| `Revision Requested` | `ContractStatus.RevisionRequested` | Khớp 100% |
| `Approved` | `ContractStatus.Approved` | Khớp 100% |
| `Rejected` | `ContractStatus.Rejected` | Khớp 100% |
| `Active` | `ContractStatus.Active` | Bổ sung ở Tuần 06 cho khớp 100% sơ đồ Slide 10 (enum lưu dạng chuỗi nên không ảnh hưởng dữ liệu cũ). |

### Mở rộng có chủ đích ở luồng `Submit`:
- **Trong Slide 10 Phase 1:** `Revision Requested` có nhánh `Revise` quay về `Draft`, sau đó mới `Submit [CTR-02]` sang `Pending Approval`.
- **Trong Phase 2 (Tuần 06):** Cho phép `POST /api/contracts/{id}/submit` thực hiện được từ cả `Draft` và `RevisionRequested`.
- **Lý do cập nhật:** Vì ở Tuần 06 hợp đồng ở `RevisionRequested` đã được phép chỉnh sửa trực tiếp theo `CTR-01` (*"Editing is allowed only in Draft or Revision Requested"*), việc cho phép nhân viên kinh doanh gửi duyệt lại ngay sau khi sửa giúp giảm thao tác dư thừa mà vẫn đảm bảo kiểm tra đầy đủ `CTR-02`.

---

## 2. Đối chiếu Acceptance Criteria (US03 — Slide 11 & Slide 19)

| Mã AC | Yêu cầu ở Phase 1 | Mức độ đáp ứng ở Tuần 06 |
|---|---|---|
| **AC01** | Unauthorized user ➔ reject (403) | **Chưa xây dựng** (phạm vi Tuần 05–06 chưa yêu cầu Auth/RBAC; ghi nhận ở phần giới hạn). |
| **AC02** | Contract not in submittable state ➔ reject (409) | **Đã đáp ứng:** Trả về `409 Conflict` (`INVALID_STATE`), giữ nguyên trạng thái. |
| **AC03** | CTR-02 unmet ➔ không tạo workflow, trả danh sách lỗi (400) | **Đã đáp ứng:** Trả về `400 Bad Request` (`CTR-02`) kèm `details[]` liệt kê các điều kiện thiếu. |
| **AC04** | All conditions met ➔ tạo approval workflow & đặt `PendingApproval` (200) | **Đã đáp ứng (mô phỏng):** Đổi sang `PendingApproval`, ghi `SubmittedAt` và sinh `ApprovalReferenceId`. |
| **AC05** | Repeated/concurrent requests không tạo trùng approval instance | **Đáp ứng một phần:** Đã chặn gửi lặp tuần tự (`409 Conflict`); gửi song song đồng thời (race condition) được ghi nhận ở phần giới hạn phiên bản hiện tại. |

---

## 3. Giả định cho CTR-02 (Slide 16 — Needs Confirmation)
- Slide 16 Phase 1 ghi nhận: *"Exact required files/content for each contract type — Needs Confirmation"*.
- Do đó, ở bản demo Tuần 06, hệ thống sử dụng 2 trường giả định trên `Contract`:
  1. `ContentSummary` (nội dung bắt buộc của hợp đồng)
  2. `RequiredDocumentRef` (tên/mã tham chiếu tài liệu đính kèm bắt buộc)
- Đây là **giả định phục vụ demo**, cần được xác nhận chi tiết theo từng loại hợp đồng khi triển khai chính thức.
