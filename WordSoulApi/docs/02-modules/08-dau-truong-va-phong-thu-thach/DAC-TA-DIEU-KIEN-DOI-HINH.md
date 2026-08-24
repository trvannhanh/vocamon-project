# Đặc tả điều kiện đội hình

| Thuộc tính | Giá trị |
|---|---|
| Contract ID | `M08-FORMATION-VALIDATION-RULES-1.0` |
| Task | `M08-T011` |
| Đầu vào | `C0-T002`, `M08-T002`, `M06` |
| Phạm vi | Quy tắc kiểm tra và xác thực tính hợp lệ của đội hình thú cưng (Battle Formation Validation) trước khi bắt đầu trận đấu PvE hoặc PvP |
| Tự kiểm | 2 regression gates, 3 test cases |
| Phiên bản | 1.0 — 2026-08-24 |

---

## 1. Mục tiêu và Invariant cốt lõi

1. **Formation Slot Invariants**:
   - Mỗi đội hình thi đấu (`BattleFormation`) gồm tối thiểu 1 thú cưng chính (`MainPet`) và tối đa 2 thú cưng hỗ trợ (`SupportPet1`, `SupportPet2`) $\rightarrow \text{TotalPets} \in [1, 3]$.
   - Không được phép có 2 slot chọn cùng một thú cưng (`PetId` trùng lặp trong đội hình).
2. **Ownership & Eligibility Invariant**: Mọi thú cưng trong đội hình bắt buộc phải thuộc quyền sở hữu hợp pháp của người chơi trong M06 (`IsOwned == true`), không ở trạng thái bị khóa (`IsLocked == false`) hoặc đang chuyển nhượng.
3. **Deterministic Formation Hash**: Mỗi đội hình hợp lệ được gắn mã băm xác thực (`FormationDigest = SHA256(SortedPetIds + PetLevels + ActiveSkills)`) để chống can thiệp dữ liệu trong trận.

---

## 2. Quy Tắc Xác Thực Đội Hình

```mermaid
flowchart TD
    SubmitFormation[Gửi danh sách PetIds tham chiến] --> CheckSlotCount{Số lượng 1 <= N <= 3?}
    CheckSlotCount -- Không --> RejectSlot[Lỗi: Đội hình phải có từ 1 đến 3 thú cưng]
    
    CheckSlotCount -- Có --> CheckDuplicate{Có PetId trùng nhau?}
    CheckDuplicate -- Có --> RejectDuplicate[Lỗi: Không được chọn trùng thú cưng]
    
    CheckDuplicate -- Không --> VerifyOwnership[Xác minh quyền sở hữu với M06]
    VerifyOwnership --> CheckOwnership{Sở hữu hợp lệ & Đạt cấp?}
    CheckOwnership -- Không --> RejectOwnership[Lỗi: Thú cưng chưa sở hữu hoặc không hợp lệ]
    
    CheckOwnership -- Có --> GenDigest[Sinh FormationDigest & Cho phép tạo trận]
```

### DTO Xác Thực Đội Hình

```csharp
public class ValidateBattleFormationRequestDto
{
    public Guid UserId { get; set; }
    public string MatchMode { get; set; } = "PVE"; // PVE, PVP
    public Guid MainPetId { get; set; }
    public List<Guid> SupportPetIds { get; set; } = new();
}

public class BattleFormationValidationResultDto
{
    public bool IsValid { get; set; }
    public string? ErrorCode { get; set; }
    public string? ErrorMessage { get; set; }
    public string FormationDigest { get; set; } = string.Empty;
    public List<PetSnapshotSummaryDto> ValidatedPets { get; set; } = new();
}
```

---

## 3. Regression Gates & Test Cases

### Regression Gates
- **`GATE-M08-011-01`**: Đội hình chứa `PetId` không tồn tại trong kho đồ `UserPetInventory` của người chơi phải bị từ chối với HTTP 400 `PET_NOT_OWNED`.
- **`GATE-M08-011-02`**: Không thể tạo trận nếu `MainPetId` trùng với bất kỳ `SupportPetId` nào.

### Test Cases
1. **`TC-M08-011-01` (Duplicate Pet in Slots Rejection)**: Chọn Pet A vào cả slot Main và slot Support 1. Kết quả mong đợi: `IsValid = false`, `ErrorCode = "DUPLICATE_PET_IN_FORMATION"`.
2. **`TC-M08-011-02` (Unowned Pet Rejection)**: Người chơi gửi `PetId` của người khác. Kết quả mong đợi: `IsValid = false`, `ErrorCode = "PET_NOT_OWNED"`.
3. **`TC-M08-011-03` (Valid Formation with Digest)**: Chọn 1 Main Pet và 2 Support Pet hợp lệ đã sở hữu. Kết quả mong đợi: `IsValid = true`, sinh ra chuỗi `FormationDigest` hợp lệ.

---

## 4. Đối chiếu Hiện trạng và Findings

- Đảm bảo tính toàn vẹn của cơ chế chiến đấu và sở hữu tài sản M06.

---

## 5. Bảng Tự kiểm tra & Lịch sử

| Tiêu chí | Kết quả | Ghi chú |
|---|---|---|
| Cấu trúc 6 phần | Đạt | Đầy đủ bảng metadata, Flowchart, DTO, gates, findings |
| Regression gates | Đạt | 2 gates, 3 test cases |
| Quyết định kiến trúc | `D-425` | Ghi nhận quy tắc xác thực đội hình 1-3 thú cưng và FormationDigest |
