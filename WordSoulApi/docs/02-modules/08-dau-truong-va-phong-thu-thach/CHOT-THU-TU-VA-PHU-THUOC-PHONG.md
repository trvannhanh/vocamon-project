# Chốt thứ tự và phụ thuộc phòng

| Thuộc tính | Giá trị |
|---|---|
| Contract ID | `M08-ROOM-DEPENDENCY-GRAPH-1.0` |
| Task | `M08-T008` |
| Đầu vào | `C0-T002`, `M08-T006` |
| Phạm vi | Mô hình đồ thị phụ thuộc có hướng không chu trình (DAG - Directed Acyclic Graph) của các phòng thử thách PvE và cơ chế xử lý khi có phòng bị vô hiệu hóa / deprecate |
| Tự kiểm | 2 regression gates, 3 test cases |
| Phiên bản | 1.0 — 2026-08-24 |

---

## 1. Mục tiêu và Invariant cốt lõi

1. **Acyclic Dependency Invariant (Cấm phụ thuộc vòng)**: Đồ thị cây phụ thuộc giữa các phòng đấu (`DungeonRoomGraph`) phải là DAG hoàn chỉnh. Nghiêm cấm mọi cấu hình tạo vòng lặp (ví dụ: Phòng A phụ thuộc B, B phụ thuộc C, C phụ thuộc A).
2. **Deprecated Room Bypass Policy**: Nếu một phòng đấu bị vô hiệu hóa (`IsDeprecated = true` hoặc `IsActive = false`) do bảo trì hoặc thay đổi cốt truyện, các phòng con phụ thuộc vào nó sẽ tự động được chuyển tiếp phụ thuộc lên phòng cha trước đó (Bypass Node) để không làm tắc nghẽn hành trình người chơi.
3. **Graph Validation on Seed/Migration**: Mọi thay đổi cấu hình danh mục phòng đấu phải chạy thuật toán kiểm tra chu trình (Cycle Detection / Topological Sort) trước khi commit vào DB.

---

## 2. Mô Hình Đồ Thị Cây Phòng Thử Thách (DAG)

```mermaid
graph TD
    R1["Phòng 1: Rừng Khởi Đầu (Root)"] --> R2["Phòng 2: Hang Động Gió"]
    R2 --> R3["Phòng 3: Thung Lũng Sương Mù"]
    R3 --> R4A["Phòng 4A: Đỉnh Núi Băng (Nhánh 1)"]
    R3 --> R4B["Phòng 4B: Hầm Mỏ Lửa (Nhánh 2)"]
    R4A --> R5["Phòng 5: Lâu Đài Hắc Ám (Boss Cuối)"]
    R4B --> R5
```

### Thuật Toán Kiểm Tra Vòng Phụ Thuộc (Topological Sort)

```csharp
public class DungeonGraphValidator
{
    public static bool HasCycle(List<DungeonRoomConfigDto> rooms)
    {
        var adj = new Dictionary<Guid, List<Guid>>();
        var inDegree = new Dictionary<Guid, int>();
        
        foreach (var r in rooms)
        {
            adj[r.RoomId] = new List<Guid>();
            inDegree[r.RoomId] = 0;
        }
        
        foreach (var r in rooms.Where(x => x.PrerequisiteRoomId.HasValue))
        {
            adj[r.PrerequisiteRoomId!.Value].Add(r.RoomId);
            inDegree[r.RoomId]++;
        }
        
        var queue = new Queue<Guid>(inDegree.Where(kv => kv.Value == 0).Select(kv => kv.Key));
        int visitedCount = 0;
        
        while (queue.Count > 0)
        {
            var u = queue.Dequeue();
            visitedCount++;
            foreach (var v in adj[u])
            {
                inDegree[v]--;
                if (inDegree[v] == 0) queue.Enqueue(v);
            }
        }
        
        return visitedCount != rooms.Count; // Nếu != tổng số node -> có chu trình
    }
}
```

---

## 3. Regression Gates & Test Cases

### Regression Gates
- **`GATE-M08-008-01`**: Seed data hoặc API cập nhật phòng đấu phải bị từ chối nếu `DungeonGraphValidator.HasCycle(...) == true`.
- **`GATE-M08-008-02`**: Khi một phòng bị vô hiệu hóa (`IsActive = false`), người chơi đã hoàn thành phòng trước đó phải có quyền truy cập trực tiếp phòng kế tiếp.

### Test Cases
1. **`TC-M08-008-01` (Cycle Detection Rejection)**: Cấu hình thử nghiệm Phòng 1 $\rightarrow$ Phòng 2 $\rightarrow$ Phòng 3 $\rightarrow$ Phòng 1. Kết quả mong đợi: `HasCycle` trả về `true`, chặn lưu cấu hình.
2. **`TC-M08-008-02` (Valid Branching Graph)**: Cấu hình đồ thị phân nhánh (như sơ đồ trên). Kết quả mong đợi: `HasCycle = false`, thứ tự mở khóa xác định.
3. **`TC-M08-008-03` (Bypass Deprecated Room)**: Phòng 3 bị tắt hoạt động. Người chơi đã qua Phòng 2. Kết quả mong đợi: Phòng 4A và 4B mở khóa bình thường.

---

## 4. Đối chiếu Hiện trạng và Findings

- Đảm bảo hành trình khám phá PvE mạch lạc, linh hoạt mở rộng và không bị kẹt deadlock.

---

## 5. Bảng Tự kiểm tra & Lịch sử

| Tiêu chí | Kết quả | Ghi chú |
|---|---|---|
| Cấu trúc 6 phần | Đạt | Đầy đủ bảng metadata, Sơ đồ DAG Mermaid, C# Topological Sort, gates |
| Regression gates | Đạt | 2 gates, 3 test cases |
| Quyết định kiến trúc | `D-422` | Ghi nhận đồ thị DAG không chu trình và chính sách bypass phòng ngừng dùng |
