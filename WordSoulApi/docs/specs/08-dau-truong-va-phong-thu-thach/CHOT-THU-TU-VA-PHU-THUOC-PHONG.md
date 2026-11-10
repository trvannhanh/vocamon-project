# Chốt thứ tự và phụ thuộc phòng

| Thuộc tính | Giá trị |
|---|---|
| Contract ID | `M08-ROOM-DEPENDENCY-GRAPH-1.0` |
| Task | `M08-T008` |
| Đầu vào implementation local | `C0-T003`, `M08-T006` |
| Release/runtime gate | `C0-T002` |
| Phạm vi | DAG một prerequisite trực tiếp cho mỗi phòng, kiểm tra cấu hình và bypass phòng inactive; không mở rộng sang nhiều prerequisite cho một phòng |
| Tự kiểm | 2 regression gates, 3 policy cases, 3 integration cases |
| Phiên bản | 1.1 — 2026-09-07 |

---

## 1. Invariant

1. Mỗi phòng có không quá một `PrerequisiteGymLeaderId`; một phòng cha có thể có nhiều phòng con. Mô hình này tạo DAG dạng forest phân nhánh và tương thích schema hiện tại.
2. Mọi prerequisite phải tồn tại, không được tự tham chiếu và toàn catalog không được có chu trình.
3. Thứ tự topo luôn xác định: node sẵn sàng được xếp theo `(GymOrder, RoomId)`. `GymOrder` là thứ tự trình bày, không thay thế cạnh dependency.
4. Phòng `IsActive = false` không thể bắt đầu trận. Với phòng active phụ thuộc qua một chuỗi inactive, prerequisite hiệu lực là tổ tiên active gần nhất; nếu không còn tổ tiên active thì phòng trở thành root hiệu lực.
5. API trả đồng thời prerequisite cấu hình và prerequisite hiệu lực, cùng `M08-ROOM-DEPENDENCY-GRAPH-1.0`, để learner giải thích chính xác lý do khóa/bypass.
6. Trạng thái progress đã lưu không tự cấp quyền. Mỗi lần list/detail/create battle vẫn đánh giá catalog hiện tại; bật lại một phòng có thể làm dependency hiệu lực quay về node đó.

## 2. Đồ thị và bypass

```mermaid
graph TD
    R1[Room 1 active] --> R2[Room 2 inactive]
    R2 --> R3[Room 3 inactive]
    R3 --> R4[Room 4 active]
    R1 -. effective prerequisite after bypass .-> R4
```

`RoomDependencyGraphPolicy.Analyze` dùng Kahn topological sort để kiểm tra DAG. Sau khi graph hợp lệ, resolver đi ngược chuỗi prerequisite của từng phòng và bỏ qua node inactive cho tới tổ tiên active gần nhất. Resolver không chạy trên graph chưa được kiểm tra, nên không có vòng lặp vô hạn.

## 3. Mutation quản trị

- `PUT /api/admin/gyms/{id}/dependency` nhận trọn cấu hình cạnh của phòng: `PrerequisiteRoomId` nullable và `IsActive`.
- Endpoint giữ role `Admin,SuperAdmin` từ controller.
- Service mở transaction `Serializable`, đọc toàn catalog, áp dụng thay đổi trong memory, chạy validator rồi mới `SaveChanges` và commit.
- Cấu hình vòng, self-reference hoặc tham chiếu phòng không tồn tại trả HTTP 409 với code ổn định và danh sách room ID liên quan; transaction không lưu một phần.
- Update thông tin gym cũ không thay đổi cạnh dependency. Seed/migration dùng cùng invariant trong policy tests; migration tăng dần thêm `IsActive=true` cho dữ liệu hiện hữu.

## 4. Hành vi learner và battle

- Response learner có `IsActive`, `PrerequisiteRoomId`, `EffectivePrerequisiteRoomId` và `DependencyGraphVersion`.
- Phòng inactive trả requirement `ROOM_INACTIVE` từ `GymLeaders.IsActive`, không được ghi unlock mới và không thể tạo battle.
- Phòng con active dùng prerequisite hiệu lực khi đánh giá. Nếu tổ tiên hiệu lực đã `Defeated`, phòng con có thể mở mà không yêu cầu hoàn thành node inactive.
- Gym map/detail hiển thị `UNAVAILABLE`, vô hiệu nút battle và ghi chú khi một dependency inactive đã được bypass.
- Phòng inactive đã từng hoàn thành vẫn giữ lịch sử/badge, nhưng rematch bị khóa trong thời gian inactive.

## 5. Regression gates và test cases

### Regression gates

- `GATE-M08-008-01`: validator từ chối cycle/self/missing prerequisite trước khi mutation quản trị được commit.
- `GATE-M08-008-02`: phòng active sau chuỗi inactive dùng đúng tổ tiên active gần nhất và không bị chặn hành trình; chính node inactive vẫn không thể battle.

### Test cases

1. `TC-M08-008-01`: graph `1 → 2 → 3 → 1` trả `DEPENDENCY_CYCLE` và admin service không lưu cạnh tạo vòng.
2. `TC-M08-008-02`: graph phân nhánh hợp lệ trả topo order xác định theo `(GymOrder, RoomId)`.
3. `TC-M08-008-03`: chuỗi active root → inactive → inactive → active child resolve child về root; evaluator mở child khi root đã bị đánh bại.
4. `TC-M08-008-04`: admin có thể deactivate phòng khi graph sau thay đổi vẫn hợp lệ.
5. `TC-M08-008-05`: policy phòng inactive trả `UNAVAILABLE`/`ROOM_INACTIVE` dù các điều kiện học tập đã đạt.

## 6. Giới hạn và đối chiếu quyết định

- Contract lịch sử minh họa một node có hai prerequisite nhưng đồng thời dùng DTO prerequisite số ít. Implementation khóa theo schema số ít hiện có; quan hệ nhiều prerequisite cần contract/schema version mới nếu sản phẩm yêu cầu.
- SQL Server không có constraint đơn giản để chứng minh toàn graph acyclic. Correctness của mutation runtime nằm ở service transaction + validator; thay đổi trực tiếp ngoài service phải chạy cùng validator trong pipeline seed/migration.
- Local policy/SQLite tests không thay thế tải đồng thời, quyền admin và staging/live evidence theo `C0-T002`.

| Quyết định | Nội dung |
|---|---|
| `D-422` | Giữ DAG, topological validation và bypass phòng ngừng dùng. |
| `D-487` | Hiện thực DAG một cha theo schema hiện tại, `IsActive` bền vững, prerequisite hiệu lực và mutation quản trị `Serializable` fail-closed. |
