# Thiết kế chính sách ưu tiên từ luyện M05

| Thuộc tính | Giá trị |
|---|---|
| Contract ID | `M05-PRACTICE-PRIORITY-POLICY-1.0` |
| Task | M05-T003 |
| Đầu vào | M05-ELIGIBLE-WORD-CRITERIA-1.0 (M05-T002), M04-USER-PROGRESS-METRICS-1.0 (M04-T032) |
| Phạm vi | Thiết kế thuật toán tính điểm ưu tiên (`PracticePriorityScore`) để lựa chọn thông minh danh sách từ cần luyện phát âm hàng ngày cho từng người học |
| Tự kiểm | C-G02 |
| Phiên bản | 1.0 — 2026-08-24 |

## 1. Mục tiêu và invariant

Tài liệu này chuẩn hóa thuật toán gợi ý danh sách từ vựng luyện phát âm cá nhân hóa.

- **Công Thức Tính Điểm Ưu Tiên Chuẩn (`Priority Score Formula`)**:
  - Điểm ưu tiên $P \in [0, 100]$ được tính theo trọng số:
    $$P = 0.45 \times S_{\text{error}} + 0.30 \times S_{\text{srs\_recency}} + 0.15 \times S_{\text{hard\_phonemes}} + 0.10 \times S_{\text{cefr\_level}}$$
  - Trong đó:
    - $S_{\text{error}}$: Mức độ sai phát âm trong quá khứ (càng sai nhiều điểm càng cao).
    - $S_{\text{srs\_recency}}$: Mức độ mới học trong M03/M04 (từ mới học được ưu tiên củng cố).
    - $S_{\text{hard\_phonemes}}$: Độ khó âm vị đối với người Việt (ví dụ các âm `/θ/`, `/ð/`, `/ʃ/`, `/dʒ/`, âm đuôi `/-ts/`, `/-kst/`).
- **Tránh Lặp Vô Hạn Một Nhóm Từ (`Anti-Stagnation Rule`)**:
  - Từ vừa luyện trong vòng 12 giờ qua có $P$ bị trừ 50 điểm để người học tiếp cận đa dạng từ vựng.

## 2. Luồng Lựa Chọn Danh Sách Luyện Phát Âm (Practice Selection Flow)

```mermaid
graph TD
    User[Learner Practice Request] --> Fetch[Fetch User Learned Words in M04 & M05 History]
    Fetch --> Filter[Filter PRONUNCIATION_READY Items]
    Filter --> Calculate[Calculate PracticePriorityScore for Each Word]
    Calculate --> Sort[Sort Descending by P]
    Sort --> Cooldown[Apply 12h Cooldown Penalty]
    Cooldown --> Select[Select Top N Words (Default N = 10)]
    Select --> Queue[Return Personalized Practice Queue]
```

## 3. Regression Gates và Test Cases

### 3.1. Regression Gates
- `PPP-G01`: Từ có điểm phát âm thấp nhất trong lịch sử luôn xuất hiện trong top 3 gợi ý.
- `PPP-G02`: Thuật toán luôn trả về kết quả ổn định và có tính giải thích được (Explainability).

### 3.2. Test Cases tự kiểm
| Case ID | Tình huống | Kết quả bắt buộc |
|---|---|---|
| `PPP03-01` | Người dùng thường xuyên phát âm sai từ "specifically" (điểm TB: 45) | Từ "specifically" được xếp ưu tiên số 1 trong hàng đợi luyện. |
| `PPP03-02` | Người dùng vừa hoàn thành bài luyện 10 từ | Yêu cầu tạo phiên mới trong vòng 12h ưu tiên các từ khác chưa luyện. |
| `PPP03-03` | Người học chưa có lịch sử phát âm | Hệ thống chuyển sang danh sách Onboarding (`M05-T004`). |

## 4. Đối chiếu Hiện trạng và Finding

| Finding ID | Quan sát | Sai lệch | Task tiếp nhận |
|---|---|---|---|
| `M05-PPP-F01` | Tạo service `PronunciationPriorityCalculator` trong Application Core | Đóng gói thuật toán tính điểm | M05-T003 |

## 5. Tự kiểm M05-T003
- Đã hoàn thành đặc tả `M05-PRACTICE-PRIORITY-POLICY-1.0`.
- Chốt công thức tính điểm $P$, trọng số âm khó và cơ chế 12h cooldown.
- Ghi nhận 2 Regression Gates (`PPP-G01`–`PPP-G02`) và 3 Test Cases (`PPP03-01`–`PPP03-03`).

## 6. Lịch sử
| Ngày | Phiên bản | Thay đổi | Người tự kiểm |
|---|---|---|---|
| 2026-08-24 | 1.0 | Tạo mới thiết kế chính sách ưu tiên từ luyện M05-T003 | WSA-7K2 |
