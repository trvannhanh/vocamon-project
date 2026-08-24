# Kế hoạch triển khai Giai đoạn C

| Thuộc tính | Giá trị |
|---|---|
| Artifact ID | `PHASE-C-BACKLOG-BASELINE-1.0` |
| Task | C0-T003 |
| Baseline A/B | `d36c33b` — local/origin `feat/feature2` đồng bộ |
| Quyết định | D-370–D-372 |
| Phạm vi | 117 task C; 97 task giữ cho D–E |
| Execution gate | C0-T002 / B-G01–B-G06 |
| Phiên bản | 1.0 — 2026-08-24 |

## 1. Mục tiêu

Giai đoạn C mở rộng baseline A/B sang phát âm, nội dung hỗ trợ AI có kiểm soát, kinh tế thú cưng và hiệu ứng, thành tựu dài hạn và thử thách cá nhân. Việc lập danh sách được mở ngay để giảm thời gian chờ, nhưng không task C nào được triển khai hoặc phát hành trước khi C0-T002 có bằng chứng runtime truy vết.

## 2. Work package

| Work package | Phạm vi | Module/task nguồn | Số task | Điều kiện kết thúc |
|---|---|---|---:|---|
| C-WP01 | Phát âm xuyên hành trình học | M02: 2; M03: 4; M04: 3; M05: 43 | 52 | Thu âm, đánh giá, phản hồi, lịch sử và tác động tiến độ có privacy/fairness/runtime evidence |
| C-WP02 | Nội dung AI có kiểm duyệt | M02: 5; M12: 8 | 13 | Preview, reuse, biên tập, provenance, quality, cache và degradation không tự xuất bản nội dung |
| C-WP03 | Thú cưng, hiệu ứng và kinh tế | M06: 23; M03: 1; M04: 2; M12: 1 | 27 | Ownership, evolution, snapshot, stacking, balance và speech asset nhất quán |
| C-WP04 | Thành tựu dài hạn | M07: 9 | 9 | Multi-tier, hồi tố, mùa vụ, lịch sử và nghiệm thu xuyên chức năng rõ |
| C-WP05 | Thử thách cá nhân | M08: 16 | 16 | PvE lifecycle, unlock, ruleset, formation và question set có snapshot/version |
| **Tổng** | **5 work package** | **M02/M03/M04/M05/M06/M07/M08/M12** | **117** | **Đạt C-G01–C-G06** |

## 3. Cổng Giai đoạn C

| Cổng | Phạm vi chứng minh | Task/work package chính |
|---|---|---|
| C-G01 | Quyền riêng tư và đồng ý xử lý giọng nói | C-WP01; M05-T009–M05-T016, M05-T038–M05-T039 |
| C-G02 | Chất lượng, công bằng và suy giảm phát âm | C-WP01; M05-T017–M05-T025, M05-T040–M05-T043 |
| C-G03 | AI có provenance, kiểm duyệt và giới hạn chi phí | C-WP02; M02-T024–M02-T028, M12-T011–M12-T016 |
| C-G04 | Tài sản, hiệu ứng và cân bằng không phá durable truth | C-WP03; M06-T018–M06-T033, M06-T043–M06-T047 |
| C-G05 | Thành tựu và thử thách idempotent, versioned | C-WP04–C-WP05 |
| C-G06 | Nghiệm thu xuyên module và vận hành | M02/M03/M04/M05/M06/M07 handoff; runtime trace liên quan |

## 4. Thứ tự thực hiện

1. Đóng C0-T002 bằng execution ID, test log, environment/deployment reference và metric/runtime evidence cho B-G01–B-G06.
2. Thực hiện C-WP01 và C-WP02 theo dependency nguồn; giữ provider traffic và thu giọng nói tắt cho đến khi privacy/quality gate đạt.
3. Thực hiện C-WP03, sau đó C-WP04 và C-WP05; mọi reward/effect phải đi qua durable owner và idempotency contract.
4. Chạy nghiệm thu xuyên module, đóng C-G01–C-G06 và lập baseline chuyển pha kế tiếp.

## 5. Phạm vi giữ cho D–E

97 task chưa chọn gồm M08: 32, M09: 47, M10: 13, M11: 2 và M12: 3. Các task này không được đổi ID, dependency hay Definition of Done trong lần chuyển pha này.

## 6. Tự kiểm C0-T003

- 117 Task ID C duy nhất; phân bổ 52/13/27/9/16 và tổng khớp.
- Tên, dependency nguồn và Definition of Done được lấy nguyên từ backlog module; chỉ thêm C0-T002 làm execution gate.
- 117 task ở trạng thái `Chưa bắt đầu`; C0-T003 hoàn thành nhưng C0-T002 tiếp tục `Bị chặn`.
- 97/214 task C–E còn lại được giữ nguyên cho D–E.
- Không sửa hoặc stage file ngoài batch chuyển pha.
