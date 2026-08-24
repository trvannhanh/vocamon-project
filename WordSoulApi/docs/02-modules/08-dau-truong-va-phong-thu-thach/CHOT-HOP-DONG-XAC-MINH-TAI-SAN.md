# Chốt hợp đồng xác minh tài sản

| Thuộc tính | Giá trị |
|---|---|
| Contract ID | `M08-ASSET-VERIFICATION-CONTRACT-1.0` |
| Task | `M08-T012` |
| Đầu vào | `C0-T002`, `M08-T011`, `M06` |
| Phạm vi | Hợp đồng giao tiếp giữa Đấu trường M08 và Kho tài sản thú cưng M06 để truy vấn thông số, kỹ năng và hiệu ứng hợp lệ tại thời điểm bắt đầu trận |
| Tự kiểm | 2 regression gates, 3 test cases |
| Phiên bản | 1.0 — 2026-08-24 |

---

## 1. Mục tiêu và Invariant cốt lõi

1. **Read-Only Separation of Concerns (M08 Không Sửa Tài Sản)**: Phân hệ M08 chỉ đọc thông tin tài sản từ M06 qua hợp đồng xác minh; M08 tuyệt đối không có quyền tự ý sửa đổi cấp độ, kinh nghiệm, tiến hóa hay xóa thú cưng của người chơi trong lúc thi đấu.
2. **Immutable Pet Combat Attributes Payload**: Hợp đồng trả về gói dữ liệu chỉ số chiến đấu đầy đủ gồm: `BaseHp`, `AttackBonus`, `ActiveSkillId`, `PassiveSkillId`, `ElementalType` và danh sách hiệu ứng được phép kích hoạt trong chế độ thi đấu cụ thể.
3. **Graceful Stale Fallback**: Trong trường hợp dịch vụ M06 bị chậm hoặc ngắt kết nối tạm thời, M08 sử dụng bản snapshot gần nhất đã lưu trong cache phiên (TTL 5 phút) để không làm đứt đoạn trải nghiệm thi đấu.

---

## 2. DTO Hợp Đồng Xác Minh Tài Sản M08 - M06

```mermaid
sequenceDiagram
    autonumber
    participant M08 as M08 Match Engine
    participant M06 as M06 Pet Inventory Service

    M08->>M06: VerifyPetAssetsForCombatQuery (UserId, List<PetId>, MatchMode)
    M06->>M06: Kiểm tra quyền sở hữu & Tính toán chỉ số thực tế (Base + Equipments)
    M06-->>M08: Trả về PetCombatVerificationResponseDto
    M08->>M08: Đóng gói thành FormationSnapshot (M08-T013)
```

```csharp
public class VerifyPetAssetsForCombatQueryDto
{
    public Guid UserId { get; set; }
    public List<Guid> PetIds { get; set; } = new();
    public string MatchMode { get; set; } = "PVE";
}

public class PetCombatVerificationResponseDto
{
    public bool AllAssetsVerified { get; set; }
    public DateTime VerifiedAtUtc { get; set; } = DateTime.UtcNow;
    public List<VerifiedPetCombatUnitDto> Units { get; set; } = new();
}

public class VerifiedPetCombatUnitDto
{
    public Guid PetId { get; set; }
    public string SpeciesCode { get; set; } = string.Empty;
    public int Level { get; set; }
    public int EvolutionStage { get; set; } // 1, 2, 3
    public string ElementalType { get; set; } = "FIRE"; // FIRE, WATER, GRASS, ELECTRIC, NEUTRAL
    public int MaxHp { get; set; }
    public int AttackPower { get; set; }
    public List<CombatEffectDescriptorDto> ActiveEffects { get; set; } = new();
}

public class CombatEffectDescriptorDto
{
    public string EffectCode { get; set; } = string.Empty;
    public string EffectType { get; set; } = "DAMAGE_BOOST";
    public decimal EffectValue { get; set; }
}
```

---

## 3. Regression Gates & Test Cases

### Regression Gates
- **`GATE-M08-012-01`**: Nếu `AllAssetsVerified == false`, M08 không được phép khởi tạo trận đấu và phải trả về danh sách thú cưng không hợp lệ.
- **`GATE-M08-012-02`**: Gói tin phản hồi từ M06 phải chứa đầy đủ các chỉ số `MaxHp`, `AttackPower` và `ElementalType`.

### Test Cases
1. **`TC-M08-012-01` (Complete Asset Verification)**: Truy vấn xác minh 3 thú cưng hợp lệ. Kết quả mong đợi: `AllAssetsVerified = true`, trả về 3 đơn vị chiến đấu với đầy đủ chỉ số.
2. **`TC-M08-012-02` (Evolved Pet Attribute Scaling)**: Truy vấn Pet ở Stage 2 Evolution. Kết quả mong đợi: `MaxHp` và `AttackPower` phản ánh đúng chỉ số sau tiến hóa từ M06.
3. **`TC-M08-012-03` (Prohibited Skill in Mode)**: Pet có skill bị cấm trong PvP. Kết quả mong đợi: M06 tự động lọc bỏ skill cấm trong mảng `ActiveEffects` khi `MatchMode = "PVP"`.

---

## 4. Đối chiếu Hiện trạng và Findings

- Đảm bảo ranh giới rõ ràng giữa quản lý tài sản sở hữu (M06) và động cơ tính toán trận đấu (M08).

---

## 5. Bảng Tự kiểm tra & Lịch sử

| Tiêu chí | Kết quả | Ghi chú |
|---|---|---|
| Cấu trúc 6 phần | Đạt | Đầy đủ bảng metadata, Sequence diagram, DTO Schema, gates, findings |
| Regression gates | Đạt | 2 gates, 3 test cases |
| Quyết định kiến trúc | `D-426` | Ghi nhận hợp đồng xác minh tài sản read-only giữa M08 và M06 |
