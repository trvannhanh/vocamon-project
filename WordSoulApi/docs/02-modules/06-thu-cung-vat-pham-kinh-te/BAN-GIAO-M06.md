# Bàn giao module M06 — Thú cưng, vật phẩm và kinh tế

| Thuộc tính | Giá trị |
|---|---|
| Contract ID | `M06-HANDOFF-1.0` |
| Task | `M06-T047` |
| Baseline nghiệm thu | `M06-CROSS-FUNCTIONAL-ACCEPTANCE-1.0` |
| Phạm vi | Chỉ mục chuẩn cho 25 quyết định sản phẩm, contract liên module, implementation local và giới hạn phát hành M06 |
| Phiên bản | 1.0 — 2026-09-04 |

## 1. Thứ tự nguồn chuẩn và điểm đã hòa giải

Khi nguồn lịch sử dùng thuật ngữ hoặc hành vi khác nhau, áp dụng thứ tự: quyết định D-448 trở đi trong `docs/DECISIONS.md` và code/test hiện hành → contract chuyên biệt trong `TASKS.md` → 25 quyết định sản phẩm trong [QUYET-DINH-MO.md](QUYET-DINH-MO.md) → tài liệu phân tích/backlog cũ.

Ba khác biệt được khóa tại bàn giao:

1. `M06-D013` được hiện thực hóa thành một **active companion** cho học tập theo `M06-ACTIVE-PET-SELECTION-1.0`; đội hình tối đa ba pet là ngữ cảnh M08 riêng, không phải ba cờ `IsActive` trên collection.
2. Phần “lấy lớn nhất hoặc cộng giảm dần” của `M06-D017` được thay bằng phép ghép deterministic của `M06-PET-EFFECT-COMBINATION-1.0`: multiplier cộng phần bonus, đơn vị khác cộng trực tiếp, cùng source chỉ tính một lần rồi kẹp trần.
3. Phần “mỗi pet tối đa một kỹ năng chiến đấu” của `M06-D019` chưa có mô hình skill slot riêng. Runtime hiện chỉ chấp nhận ba mã effect chiến đấu trong `M06-BATTLE-PET-EFFECT-BOUNDARY-1.0`, snapshot theo pet và áp trần PvE/PvP. Không được quảng bá giới hạn một skill cho tới khi schema/guard tương ứng tồn tại.

## 2. Chỉ mục 25 quyết định

| Quyết định | Nội dung khóa | Contract/task truy vết | Trạng thái bàn giao |
|---|---|---|---|
| M06-D001 | XP user, XP pet, hint và growth item; AP ngừng hoạt động, chưa có tiền mềm | `M06-VALUE-UNIT-CATALOG-1.0`, M06-T002 | Contract; migration AP cần kế hoạch riêng |
| M06-D002 | XP user và XP pet tách hoàn toàn | `M06-PET-LEVEL-1.0`, M06-T021 | Đã có code/test cho XP pet |
| M06-D003 | AP ngừng cấp/dùng, giữ lịch sử và cần truyền thông/phục hồi trước migration | `M06-LEGACY-ECONOMIC-DATA-MIGRATION-1.0`, M06-T005 | Contract; chưa chạy migration dữ liệu thật |
| M06-D004 | Không số dư âm; phần thiếu thành vụ việc, không trừ thưởng tương lai | `M06-REWARD-CLAWBACK-COMPENSATION-1.0`, M06-T017 | Contract |
| M06-D005 | Ledger bất biến là nguồn thật; balance là projection đối soát | `M06-ASSET-LEDGER-MODEL-1.0`, `M06-DERIVED-BALANCE-RECONCILIATION-1.0` | Contract |
| M06-D006 | Reward nhiều thành phần là all-or-nothing và dùng cùng operation khi retry | `M06-MULTI-COMPONENT-REWARD-1.0`, M06-T015 | Contract |
| M06-D007 | Tài khoản bị khóa giữ reward pending và đánh giá lại đúng một lần | `M06-ACCOUNT-SOURCE-VALIDATION-1.0`, `M06-PENDING-REWARD-RETRY-ENGINE-1.0` | Contract |
| M06-D008 | Thu hồi đến 0; phần đã tiêu thành case, không đảo lợi ích/trừ reward tương lai | `M06-REWARD-CLAWBACK-COMPENSATION-1.0`, `M06-ECONOMIC-MISMATCH-RESOLUTION-1.0` | Contract |
| M06-D009 | Pet trùng cho chọn star progress, variant hoặc growth material | `M06-PET-DUPLICATE-POLICY-1.0`, M06-T020 | Đã có code/test/ledger |
| M06-D010 | Tỷ lệ pet trùng theo rarity/star, có version và cap | `M06-PET-DUPLICATE-POLICY-1.0`, `M06-PET-EFFECT-BALANCE-CHANGE-1.0` | Đã có code/test |
| M06-D011 | Công bố tỷ lệ và giữ snapshot kết quả nhận pet để đối soát | `M06-PET-ACQUISITION-ELIGIBILITY-1.0`, M06-T018 | Đã có snapshot/version/digest local |
| M06-D012 | Pet đầu tiên tự active; pet sau không tự thay thế | `M06-PET-OWNERSHIP-1.0`, `M06-ACTIVE-PET-SELECTION-1.0` | Đã có code/test |
| M06-D013 | Một active companion khi học; formation M08 tối đa ba pet là boundary riêng | `M06-ACTIVE-PET-SELECTION-1.0`, `M06-PET-CONTEXT-SNAPSHOT-1.1` | Đã hòa giải và có constraint/test |
| M06-D014 | XP threshold tăng theo level/rarity, version hóa, cap và không giảm level | `M06-PET-LEVEL-1.0`, M06-T021 | Đã có code/test |
| M06-D015 | Evolution cần level và evolution item; không tiêu XP user/AP/hint | `M06-PET-EVOLUTION-ELIGIBILITY-1.0`, M06-T022 | Đã có preview/code/test |
| M06-D016 | Evolution giữ level, XP và history trước/sau | `M06-PET-EVOLUTION-COMMIT-1.0`, M06-T023 | Đã có transaction/code/test |
| M06-D017 | Ghép effect deterministic, dedupe source và kẹp trần theo catalog | `M06-PET-EFFECT-COMBINATION-1.0`, M06-T029 | Đã hòa giải và có code/test |
| M06-D018 | Effect học tập không đổi correctness/evidence/mastery/SRS | `M06-LEARNING-PET-EFFECT-BOUNDARY-1.0`, M06-T031 | Đã có code/test/trace |
| M06-D019 | Combat effect dùng allowlist/cap riêng; one-skill slot chưa được chứng minh | `M06-BATTLE-PET-EFFECT-BOUNDARY-1.0`, M06-T032 | Allowlist đã có; one-skill là gap |
| M06-D020 | Phiên/trận pin snapshot; chỉ emergency disable có thể triệt effect đang chạy | `M06-PET-EFFECT-RELEASE-1.0`, `M06-PET-CONTEXT-SNAPSHOT-1.1` | Đã có code/test |
| M06-D021 | Item phải khai báo purpose/context/source/sink/effective/refund trước khi bật | `M06-ITEM-CATALOG-MODEL-1.0`, `M06-ITEM-USE-REQUEST-1.0` | Contract; evolution item đã có một phần |
| M06-D022 | Core item không expiry; event/promotion item có thể expiry theo lô và FEFO | `M06-EXPIRED-DEPRECATED-ITEM-1.0`, M06-T037 | Contract |
| M06-D023 | Lỗi trước khi áp lợi ích tạo refund có trace; trạng thái mơ hồ đưa reconciliation | `M06-ITEM-CONSUMPTION-REFUND-1.0`, M06-T036 | Contract |
| M06-D024 | Không bắt buộc hai người; actor đủ quyền tự duyệt nhưng phải có lý do/audit | `M06-ECONOMIC-MUTATION-AUTHORIZATION-1.0`, `M06-PET-EFFECT-BALANCE-CHANGE-1.0` | Release effect đã có actor/note; adjustment còn contract |
| M06-D025 | Không tiền mềm, shop hoặc giao dịch user-user trong scope | `M06-VALUE-UNIT-CATALOG-1.0`, M06-T002/M06-T045 | Scope khóa; không có API commerce mới |

Đủ 25/25 mã `M06-D001`–`M06-D025`; ba điểm khác biệt đã có cách hiểu chuẩn, và gap one-skill được nêu công khai thay vì suy diễn là đã hoàn thành.

## 3. Bàn giao liên module

| Consumer | Đầu vào nhận từ M06 | Contract chính | Điều consumer phải giữ |
|---|---|---|---|
| M02 | Catalog pet active, reward-pet config/version, weight snapshot/digest và tỷ lệ hiển thị | `M06-PET-CATALOG-INTEGRITY-1.0`, `M06-PET-ACQUISITION-ELIGIBILITY-1.0` | Không gửi pet/weight ngoài catalog đã duyệt; không tự cấp ownership hoặc xử lý duplicate |
| M03 | Active companion snapshot, learning effect đã compose và reward event có source/reference | `M06-PET-CONTEXT-SNAPSHOT-1.1`, `M06-LEARNING-PET-EFFECT-BOUNDARY-1.0`, `M06-REWARD-EVENT-CONTRACT-1.0` | Correctness/flow chốt trước effect; retry giữ operation ID; M03 không tự sửa ownership, ledger hoặc SRS từ effect |
| M05 | Pronunciation result đủ điều kiện để M06 tự resolve reward package/outcome | `M05-PRONUNCIATION-REWARD-HANDOFF-1.0` | Không gửi amount từ client/M05; technical/low-confidence không phát reward; runtime chờ durable outbox/inbox |
| M07 | Quest reward command và idempotency key để M06 cấp tài sản | `M07-REWARD-HANDOFF-M06-1.0`, `M06-REWARD-IDEMPOTENCY-1.0` | M07 sở hữu progress/claim state; M06 sở hữu entitlement, cap, ledger và outcome; pending phải reconcile |
| M08 | Ownership verification, formation snapshot và battle effect allowlist/caps | `M06-PET-CONTEXT-SNAPSHOT-1.1`, `M06-BATTLE-PET-EFFECT-BOUNDARY-1.0` | Formation khóa ba slot mỗi phía; không đọc pet sống sau start; correctness/score không bị effect ghi đè |
| M11 | Catalog/release admin, approval trace, metrics/alerts và emergency action | `M06-PET-EFFECT-BALANCE-CHANGE-1.0`, `M06-PET-COLLECTION-METRICS-1.0`, `M06-PET-ECONOMY-ALERTS-1.0` | Least privilege; actor server-side; alert chỉ đề xuất pause/investigate, không tự mutation tài sản; không coi dashboard là runtime evidence |

## 4. Implementation local và khoảng trống phát hành

Đã có code/test local cho catalog/ảnh pet, chọn reward, ownership/duplicate, XP/evolution, active/favorite/order, snapshot học và trận, effect catalog/composition/release, boundary học/PvE/PvP, balance gate, collection metrics và economy alerts. Suite `M06CrossFunctional` đạt 129 unit + 9 integration; full solution đạt 623 unit + 59 integration.

Các contract kinh tế tổng quát về ledger user, multi-component reward, pending retry/DLQ, clawback, item reserve-settle-refund, expiry worker, admin adjustment, reconciliation và inflow/outflow chưa có đủ runtime implementation/evidence trong lát M06 hiện tại. Outbox/inbox liên module, alert delivery, concurrent load phân tán và one-combat-skill slot cũng còn mở. Không được dùng trạng thái tài liệu `Hoàn thành` của các contract Giai đoạn A để tuyên bố các runtime này đã chạy.

Migration đã sinh chỉ được áp dụng từ PowerShell của tài khoản Windows sở hữu LocalDB. `C0-T002` tiếp tục chặn staging/live release; local test không thay thế execution trace.

## 5. Checklist tiếp nhận

- Consumer pin đúng contract/policy version và giữ idempotency key qua retry.
- Không consumer nào tin amount, ownership, reward eligibility hoặc effect do client tự khai.
- Mutation lỗi phải rollback hoặc tạo compensation append-only; không sửa/xóa ledger/history gốc.
- Payload liên module chỉ chứa dữ liệu tối thiểu, không secret, PII thừa, source key nội bộ hoặc raw provider payload.
- Trước khi bật transport, mỗi consumer có contract test cho success, conflict/replay, out-of-order, permission và failure recovery.
- Mọi tuyên bố LocalDB/staging/live phải kèm execution trace đúng môi trường và không được suy từ test SQLite/fake/local.
