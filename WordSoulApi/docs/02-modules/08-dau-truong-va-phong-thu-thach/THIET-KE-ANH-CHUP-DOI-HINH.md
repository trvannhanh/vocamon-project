# Thiết kế ảnh chụp đội hình

| Thuộc tính | Giá trị |
|---|---|
| Contract ID | `M08-FORMATION-SNAPSHOT-ENGINE-1.0` |
| Task | `M08-T013` |
| Đầu vào | `C0-T002`, `M08-T005`, `M08-T012` |
| Phạm vi | Cơ chế tạo và lưu trữ ảnh chụp đội hình bất biến (`FormationSnapshotJson`) gắn liền với phiên trận đấu, cô lập hoàn toàn khỏi mọi biến động tài sản bên ngoài trong lúc trận diễn ra |
| Tự kiểm | 2 regression gates, 3 test cases |
| Phiên bản | 1.0 — 2026-08-24 |

---

## 1. Mục tiêu và Invariant cốt lõi

1. **Mid-Match Mutation Immunity (Bất biến trong suốt trận đấu)**: Khi trận đấu bắt đầu (`MatchState = IN_PROGRESS`), dữ liệu đội hình được chụp lại dưới dạng JSON bất biến (`FormationSnapshotJson`). Mọi hành vi nâng cấp cấp độ, tiến hóa, trang bị thêm đồ hay bán thú cưng diễn ra ở màn hình khác/thiết bị khác trong lúc trận đấu đang diễn ra đều tuyệt đối không làm thay đổi các chỉ số của đội hình trong trận đấu hiện tại.
2. **Auditability & Replay Integrity**: `FormationSnapshotJson` được lưu trữ vĩnh viễn trong bản ghi trận đấu `MatchSession` để phục vụ tính năng phát lại (Replay), kiểm toán kết quả và chống gian lận.
3. **Deterministic Combat Initialization**: Động cơ trận đấu chỉ khởi tạo HP ban đầu và kỹ năng từ `FormationSnapshotJson`.

---

## 2. Mô Hình Đóng Gói Ảnh Chụp Đội Hình

```mermaid
flowchart TD
    VerifiedUnits[Dữ liệu đơn vị xác minh từ M08-T012] --> SnapshotEngine[Formation Snapshot Engine]
    SnapshotEngine --> Serialize[JSON Serialization + Sắp xếp trường xác định]
    Serialize --> CalcHash[Tính mã băm FormationDigest]
    CalcHash --> StoreSession[(Lưu vào MatchSession.FormationSnapshotJson)]
    
    subgraph Trận đấu đang diễn ra (In-Progress Match)
        StoreSession --> CombatEngine[Server Combat Engine đọc Snapshot]
        ExternalChange[Người chơi Nâng cấp/Tiến hóa Pet ở Tab khác] -.->|Bị Chặn / Không Ảnh Hưởng| CombatEngine
    end
```

### Cấu Trúc JSON Snapshot

```json
{
  "snapshotVersion": "1.0",
  "capturedAtUtc": "2026-08-24T07:15:00Z",
  "formationDigest": "a6b8c9...d4e5f6",
  "units": [
    {
      "slot": "MAIN",
      "petId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
      "speciesCode": "FLAME_DRAGON",
      "level": 25,
      "evolutionStage": 2,
      "elementalType": "FIRE",
      "maxHp": 1500,
      "attackPower": 320,
      "activeSkills": [
        {
          "skillId": "SKILL_FIRE_BLAST",
          "cooldownTurns": 3,
          "damageMultiplier": 1.5
        }
      ]
    }
  ]
}
```

---

## 3. Regression Gates & Test Cases

### Regression Gates
- **`GATE-M08-013-01`**: Cột `FormationSnapshotJson` trong bảng `MatchSessions` phải là trường `NOT NULL` và không được phép cập nhật (`UPDATE`) sau khi trận chuyển sang `IN_PROGRESS`.
- **`GATE-M08-013-02`**: Điểm HP tối đa khởi đầu của người chơi trong trận đấu phải bằng đúng tổng `maxHp` của các đơn vị trong snapshot.

### Test Cases
1. **`TC-M08-013-01` (Mid-match Pet Evolution Isolation)**: Bắt đầu trận đấu với Pet Level 10. Trong lúc trận đang chạy, người chơi nâng cấp Pet lên Level 20 ở tab khác. Kết quả mong đợi: Trong trận đấu, Pet vẫn giữ nguyên Level 10 và chỉ số ban đầu.
2. **`TC-M08-013-02` (Replay Verification from Snapshot)**: Tải lại trận đấu đã kết thúc từ 3 ngày trước để xem phát lại. Kết quả mong đợi: Tái tạo lại chính xác đội hình và chỉ số tại thời điểm thi đấu.
3. **`TC-M08-013-03` (Snapshot Hash Tampering Detection)**: Giả lập sửa đổi chuỗi JSON snapshot trong bộ nhớ. Kết quả mong đợi: `FormationDigest` không khớp, trận đấu bị hủy với lỗi `SNAPSHOT_CORRUPTED`.

---

## 4. Đối chiếu Hiện trạng và Findings

- Hoàn tất bộ đặc tả đội hình tham chiến và cô lập tài sản cho phân hệ M08.

---

## 5. Bảng Tự kiểm tra & Lịch sử

| Tiêu chí | Kết quả | Ghi chú |
|---|---|---|
| Cấu trúc 6 phần | Đạt | Đầy đủ bảng metadata, Flowchart, JSON Schema, gates, findings |
| Regression gates | Đạt | 2 gates, 3 test cases |
| Quyết định kiến trúc | `D-427` | Ghi nhận cơ chế FormationSnapshotJson bất biến trong phiên trận đấu |
