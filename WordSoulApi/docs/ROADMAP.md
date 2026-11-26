# WordSoul Product Roadmap

Lộ trình phát triển sản phẩm **WordSoul (Vocamon)** chia theo các Milestone tính năng rõ ràng, phục vụ mục tiêu biến việc học từ vựng thành trải nghiệm hào hứng lâu dài.

---

```mermaid
flowchart LR
    M1["Milestone 1:<br/>Học tập & SRS"] --> M2["Milestone 2:<br/>Thú cưng & Kinh tế"]
    M2 --> M3["Milestone 3:<br/>Đấu trường PvE & PvP"]
    M3 --> M4["Milestone 4:<br/>Gamification & Xã hội"]
    M4 --> M5["Milestone 5:<br/>AI & Đa nền tảng"]
```

---

## 🎯 Milestone 1: Học tập Cốt lõi & Thuật toán SM-2 (Core Learning & SRS)

Trọng tâm: Đảm bảo trải nghiệm học từ mới và ôn tập từ vựng mượt mà, khoa học và đáng tin cậy.

- [x] **Nâng cấp nền tảng**: Nâng cấp toàn bộ Backend lên .NET 10 LTS, kiểm thử 1,119 tests tự động vượt qua.
- [ ] **Luồng Học từ vựng (Learning Session Flow)**:
  - Đã triển khai tiến hóa qua v1 (`Legacy`) ➔ v2 (`Current`) ➔ v3 (`Adaptive`) ➔ v4 (`AdaptiveWithSpeaking` kèm `Speaking` & media mute cooldown). Chi tiết tại [LEARNING_QUESTION_FLOW.md](./LEARNING_QUESTION_FLOW.md).
  - **Định hướng `FlowVersion = 5` & `v5+`**:
    - Ngắn hạn (`v5`): Siết điều kiện fast-track Stage 0 (`PreTest` nhảy Stage 4 `Listening` hoặc Stage 3 `FillInContext` thay vì hoàn thành ngay), sắp xếp lại `Scaffolding` (`Recognition` ➔ `FillInContext` ➔ `Listening` ➔ `Speaking`), ẩn đáp án `Meaning` trong DTO khi `MeaningFromWord`, `Dynamic Expanding Retry` trong `QuestionInterleaver` và tự động sinh `BonusChallenge` tương phản khi gặp `WrongWord`.
    - Trung hạn (`v5+`): Đa dạng hóa Stage 0 luồng `Review` theo độ thành thạo SRS (pin `InitialVariant` trên `SessionVocabulary`, hiệu chỉnh `InitialRecallGradingPolicy` cho `Speaking`/`Listening`) và bổ sung đa câu ví dụ luân phiên (*Variable Context*).
    - Dài hạn: Đánh giá chuyển SM-2 sang **FSRS** dựa trên tập `VocabularyReviewHistory` sạch của v2 và chế độ luyện đặt câu AI cho từ `Mastered` (*Generative Learning*).
- [ ] **Hệ thống Lặp lại Ngắt quãng (SuperMemo-2 SRS)**:
  - Tự động lên lịch ôn tập dựa trên điểm tự đánh giá chất lượng phản xạ ($q \in [0, 5]$).
  - Thuật toán cập nhật Ease Factor ($EF$), Khoảng cách ôn tập ($I$), và Số lần lặp lại ($n$).
  - Bảng thông báo "Từ cần ôn tập hôm nay" (Due for Review).
- [ ] **Luyện Phát âm (Pronunciation Scoring)**:
  - Tích hợp Azure Speech SDK chấm điểm phát âm 4 tiêu chí: Độ chính xác (Accuracy), Độ lưu loát (Fluency), Độ trôi chảy (Completeness), Ngữ điệu (Prosody).

---

## 🐾 Milestone 2: Thú cưng & Hệ thống Kinh tế (Pets & Progression)

Trọng tâm: Biến sự tiến bộ trong học tập thành phần thưởng hữu hình và phát triển đội hình thú cưng.

- [ ] **Sở hữu & Thu phục Thú cưng (Pet Acquisition)**:
  - Nhận Pet khởi đầu (Starter Pet: Lửa, Nước, Cỏ).
  - Nhận trứng hoặc Pet hiếm khi hoàn thành xuất sắc 100% một bộ từ vựng.
- [ ] **Nuôi dưỡng & Tăng cấp (Leveling & Experience)**:
  - Hoàn thành bài học và ôn tập tích lũy điểm kinh nghiệm (EXP) cho Pet đang kích hoạt.
  - Tăng cấp độ (Level 1–100) và mở khóa các chỉ số cơ bản (Max HP, Attack Power, Critical Chance).
- [ ] **Tiến hóa Thú cưng (Pet Evolution)**:
  - Cơ chế tiến hóa khi đạt cấp độ yêu cầu (Stage 1 ➔ Stage 2 ➔ Stage 3).
  - Thay đổi hình ảnh đại diện (Sprites) và tăng đột biến chỉ số chiến đấu.
- [ ] **Túi đồ & Vật phẩm (Inventory & Items)**:
  - Bình thể lực (Stamina Potions), Đá tiến hóa (Evolution Stones), Kẹo kinh nghiệm (EXP Candies).

---

## ⚔️ Milestone 3: Đấu trường & Thi đấu Realtime (Arena & Combat)

Trọng tâm: Tận dụng từ vựng đã học để chiến đấu PvE với Boss và PvP với người chơi khác.

- [ ] **Đấu PvE Thủ lĩnh Phòng Gym (Gym Leader Battles)**:
  - Hệ thống 8 Gym Leaders theo độ khó từ vựng (A1 ➔ C2).
  - Cơ chế chiến đấu theo lượt: Trả lời đúng từ vựng để tung chiêu tấn công, trả lời nhanh nhận thêm combo bonus.
  - Nhận Huy hiệu Gym (Gym Badges) và mở khóa phòng Gym kế tiếp.
- [ ] **Đấu PvP Thời gian thực (Realtime 1v1 PvP via SignalR)**:
  - Ghép cặp tự động (Matchmaking Queue) hoặc tạo phòng thách đấu riêng bằng mã `RoomCode`.
  - Đồng bộ hóa 2 người chơi qua SignalR `BattleHub`.
  - Câu hỏi xuất hiện đồng thời; người trả lời nhanh và chính xác hơn sẽ ra đòn trước.
- [ ] **Chống gian lận (Anti-Cheat Invariant)**:
  - Khóa đội hình trước trận bằng SHA-256 Digest (`BattleFormationSnapshot`).
  - Toàn bộ tính toán sát thương thực hiện độc quyền tại Backend.

---

## 🏆 Milestone 4: Gamification & Cộng đồng (Quests, Achievements & Social)

Trọng tâm: Xây dựng thói quen học tập hàng ngày và tính gắn kết xã hội.

- [ ] **Nhiệm vụ Hàng ngày (Daily Quests)**:
  - Bộ 3 nhiệm vụ ngẫu nhiên mỗi ngày (Học 10 từ mới, Ôn tập 15 từ, Thắng 1 trận Gym).
  - Reset định kỳ theo giờ UTC+7 và nhận thưởng thể lực/vàng.
- [ ] **Thành tựu Tích lũy (Lifetime Achievements)**:
  - Hệ thống huy hiệu theo từng mốc (Học 100 từ, Giữ streak 30 ngày, Chiến thắng 50 trận PvP).
- [ ] **Chuỗi Ngày Liên tục (Streak System)**:
  - Đếm chuỗi ngày học liên tiếp; cơ chế đóng băng streak (Streak Freeze) khi bận.
- [ ] **Hội nhóm & Bảng xếp hạng (Groups & Leaderboards)**:
  - Bảng xếp hạng ELO Đấu trường và Bảng xếp hạng Điểm học tập tuần.
  - Tạo nhóm học tập (Study Groups) cùng thi đua và chia sẻ bộ từ vựng tự tạo.

---

## 🤖 Milestone 5: Tích hợp AI & Hoàn thiện Đa nền tảng (AI & Multi-platform Polish)

Trọng tâm: Đòn bẩy trí tuệ nhân tạo và tối ưu hóa trải nghiệm trên Web, Mobile, Admin.

- [ ] **Tích hợp Gemini AI**:
  - Tự động sinh định nghĩa, ví dụ thực tế theo chủ đề yêu cầu.
  - Phân tích lỗi sai của người học và đưa ra giải thích ngữ cảnh thông minh.
  - Cache phản hồi qua Redis để giảm thiểu chi phí API.
- [ ] **Cổng Quản trị Admin (`wordsoul-admin`)**:
  - Dashboard thống kê người dùng hoạt động (DAU/MAU), tỷ lệ hoàn thành bộ từ.
  - Kiểm duyệt bộ từ vựng do người dùng đóng góp trước khi phát hành công khai.
- [ ] **Trải nghiệm Di động (`wordsoul-mobile`)**:
  - Hoàn thiện UI/UX Expo React Native, thông báo đẩy (Push Notifications qua Firebase FCM) nhắc học bài đúng khung giờ yêu thích.
