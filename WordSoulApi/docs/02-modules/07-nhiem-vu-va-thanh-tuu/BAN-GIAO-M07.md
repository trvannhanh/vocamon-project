# Bàn giao module M07 — Nhiệm vụ và thành tựu

| Thuộc tính | Giá trị |
|---|---|
| Contract ID | `M07-HANDOFF-1.0` |
| Task | `M07-T046` |
| Baseline nghiệm thu | `M07-CROSS-FUNCTIONAL-ACCEPTANCE-1.0` |
| Phạm vi | Chỉ mục 25 quyết định sản phẩm, contract liên module, implementation local và giới hạn phát hành M07 |
| Phiên bản | 1.0 — 2026-09-04 |

## Thứ tự nguồn chuẩn và điểm đã hòa giải

Khi tài liệu lịch sử khác với runtime hiện hành, áp dụng thứ tự: D-471 trở đi trong `docs/DECISIONS.md` và code/test hiện hành → kết quả task trong `docs/TASKS.md` → 25 quyết định M07-D001–M07-D025 trong [QUYET-DINH-MO.md](QUYET-DINH-MO.md) → tài liệu phân tích/backlog cũ.

Ba điểm cần hiểu thống nhất:

1. M07-D005/D006 từng chọn ngày theo múi giờ hồ sơ; contract hiện hành `M07-TIMEZONE-DAY-BOUNDARY-1.0`/D-214 dùng ranh giới tuyệt đối 00:00 UTC và `BusinessDayKey`. Không được triển khai song song hai cách tính ngày.
2. “Hoàn thành” contract Giai đoạn A không đồng nghĩa toàn bộ event inbox/outbox, Redis lock, reward worker và reconciliation đã chạy production. Achievement slice D-471–D-477 có code/test local; các phần quest còn lại phải được xác nhận theo implementation thực tế.
3. M07-D020/D021 bảo toàn quyền thưởng sau grace/deadline. Khi M06 reward ledger chưa xác nhận, M07 phải giữ pending; không được tự đánh dấu claimed hoặc tự cấp amount legacy để lấp khoảng trống.

## Chỉ mục 25 quyết định

| ID | Nội dung khóa | Truy vết chính | Trạng thái bàn giao |
|---|---|---|---|
| M07-D001 | Quest ngắn hạn theo chu kỳ; achievement dài hạn/nhiều bậc | M07-T001–T003, T035 | Contract; achievement model có code/test |
| M07-D002 | Mỗi ngày ba quest, có mục tiêu học/ôn cốt lõi | M07-T008, T010, T038 | Contract/list spec |
| M07-D003 | Phân nhóm theo trình độ, feature và nội dung đến hạn | M07-T007–T010, T044 | Contract; chưa tuyên bố personalization runtime đầy đủ |
| M07-D004 | Không đổi quest bản đầu; không giao mục tiêu bất khả thi | M07-T008, T010 | Contract |
| M07-D005 | Ranh giới ngày chuẩn hiện hành là UTC | M07-T022, D-214 | Đã hòa giải với mô tả hồ sơ cũ |
| M07-D006 | Đổi múi giờ không tạo hai bundle cùng ngày nghiệp vụ | M07-T023 | Contract |
| M07-D007 | Event muộn dùng occurred time đã xác thực và grace giới hạn | M07-T012, T024–T025 | Contract |
| M07-D008 | Event trước assignment chỉ tính khi cùng cycle và giao muộn do hệ thống | M07-T010, T024 | Contract |
| M07-D009 | Một event có thể tăng mục tiêu độc lập, không tăng hai mục tiêu trùng nghĩa | M07-T014, T021 | Contract |
| M07-D010 | Học mới chỉ tính hoạt động M03 đã hoàn thành hợp lệ | M07-T017 | Contract M03→M07 |
| M07-D011 | Ôn tập mặc định theo nghĩa với kết quả cuối hợp lệ từ M04 | M07-T018 | Contract M04→M07 |
| M07-D012 | Quality theo phiên đủ mẫu, không làm tròn có lợi | M07-T019 | Contract M03→M07 |
| M07-D013 | Phát âm chỉ tính kết quả M05 đạt chuẩn; technical failure không tính | M07-T020 | Contract M05→M07 |
| M07-D014 | Thi đấu chỉ tính trận M08 kết thúc hợp lệ/kết quả chính thức | M07-T020 | Contract M08→M07 |
| M07-D015 | Assignment pin definition/reward snapshot đến hết cycle | M07-T005–T006, T031 | Contract |
| M07-D016 | Definition dừng dùng không xóa assignment/quyền đã có | M07-T006, T025, T030 | Contract |
| M07-D017 | Hồi tố achievement chỉ từ nguồn versioned phủ đủ cửa sổ | M07-T028, T036, D-472/D-475 | Có policy, audit state, batch và test local |
| M07-D018 | Achievement ẩn chỉ lộ placeholder/hint được duyệt trước unlock | M07-T037, T039, D-476/D-477 | Có code/test learner projection |
| M07-D019 | Mỗi mùa là definition/progress riêng; lịch sử mùa cũ được giữ | M07-T035–T037 | Có schema/policy/test local |
| M07-D020 | Claim chủ động; hết hạn vẫn auto/pending, không mất quyền | M07-T030, T037–T039 | Contract; reward package giữ pending chờ M06 |
| M07-D021 | Quest grace 7 ngày; permanent reward không hết; seasonal deadline công bố | M07-T025, T030, T037 | Contract + seasonal validation local |
| M07-D022 | Reward dùng snapshot lúc giao | M07-T005, T031–T032 | Contract M07→M06 |
| M07-D023 | Mất phản hồi M06 phải retry cùng operation và reconcile | M07-T032–T034 | Contract; transport/worker cần runtime evidence |
| M07-D024 | Correction giữ bản gốc, bàn giao compensation cho M06 | M07-T016, T029 | Có policy local; asset recovery thuộc M06 |
| M07-D025 | KPI kết hợp hoàn thành, quay lại, chất lượng, ghi nhớ và fatigue | M07-T021, T043–T044 | Contract/monitoring spec |

Đủ 25/25 mã M07-D001–M07-D025; không có mã thiếu hoặc trùng.

## Bàn giao liên module

| Consumer | Đầu vào nhận từ M07 | Contract chính | Điều consumer phải giữ |
|---|---|---|---|
| M01 | Business day/cycle key và quy tắc đổi timezone chống cấp hai bundle | M07-T022–T025 | Profile change không được viết lại cycle đang chạy |
| M03 | Quest assignment snapshot; event học mới/chất lượng có identity và occurred time | M07-T012, T017, T019 | Chỉ phát event sau completion hợp lệ; retry giữ event ID; không tự tăng quest |
| M04 | Mục tiêu ôn và tín hiệu outcome theo nghĩa | M07-T018, T041 | Chỉ final valid review; không tính preview/aborted attempt |
| M05 | Ngưỡng pronunciation đủ điều kiện và event contract | M07-T020 | Technical/low-confidence không phát event; retry giữ result/event ID |
| M06 | Reward entitlement/operation, snapshot và correction/compensation | M07-T016, T030–T034 | M06 là nguồn thật tài sản; idempotent grant/reconcile, không tin amount client |
| M08 | Loại quest trận đấu và điều kiện kết quả chính thức | M07-T020 | Chỉ completed official match; canceled/invalid/fraud không phát progress |
| M10 | Signal assignment/completion/expiry/pending có dedupe/time/priority | M07-T041 | M10 chọn kênh; không sửa progress hoặc reward state |
| M11 | Definition/version, maker-checker audit, KPI/alert/experiment guard | M07-T042–T044 | Actor server-side, least privilege; monitoring không tự mutate quyền lợi |

## Implementation local và khoảng trống phát hành

Achievement slice hiện có tier unlock append-only, retrospective fail-closed, initialization batch idempotent, long-term/seasonal definition, hidden projection, soft-retire và list status versioned. Suite `M07CrossFunctional` đạt 42 unit + 5 integration; full solution đạt 655 unit + 64 integration.

Các contract quest về durable event inbox/DLQ, distributed lock, reward outbox/inbox, M06 grant/reconciliation worker, signal delivery M10 và monitoring/experiment runtime chưa được coi là hoàn tất chỉ từ tài liệu. Load đồng thời phân tán, Redis/message transport, LocalDB, staging/live và migration execution trace vẫn cần bằng chứng riêng. `C0-T002` tiếp tục chặn release provider/runtime.

## Checklist tiếp nhận

- Consumer pin contract/policy version và giữ event/operation ID qua mọi retry.
- Không tin user ID, amount, eligibility, occurred time hoặc result do client tự khai.
- Event lỗi/replay/out-of-order không được làm tăng progress hoặc cấp thưởng lần hai.
- Definition/assignment/unlock/completion/correction đã có không bị sửa/xóa để che lịch sử.
- Payload liên module không chứa secret, PII thừa hoặc raw provider payload.
- Trước release, mỗi transport/worker có test success, conflict, concurrency, time boundary, permission và recovery trên môi trường mục tiêu.
