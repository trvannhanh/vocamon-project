# Chốt cân bằng hiệu ứng trận đấu

| Thuộc tính | Giá trị |
|---|---|
| Contract ID | `M08-BATTLE-EFFECT-BALANCE-1.0` |
| Task | `M08-T014` |
| Đầu vào local | `C0-T003`, `M08-T004`, `M08-T012` |
| Release gate | `C0-T002` cho staging/live |
| Phạm vi | Giới hạn hiệu ứng pet tại thời điểm xác minh, tính toán combat và response giải thích |
| Phiên bản | 1.0 — 2026-09-07 |

## 1. Invariant công bằng

- Đúng/sai, điểm câu hỏi, thời hạn và quyền trả lời được chốt trước combat effect. Effect không được sửa đáp án, nội dung, thời gian hoặc lượt của đối thủ.
- M08 chỉ cho phép ba effect: tăng HP tối đa, nhân sát thương gây ra và giảm sát thương nhận vào. Thiếu effect mang giá trị trung hòa `1`, `1`, `0`.
- Runtime kiểm tra cả giới hạn từng effect và sức mạnh tổng hợp. Tổ hợp vượt trần bị fail-closed bằng `BATTLE_EFFECT_POWER_INDEX_EXCEEDED`; không hạ ngầm giá trị và không bắt đầu/tiếp tục với lợi thế ngoài policy.
- Emergency disable thắng snapshot release: effect áp dụng trở về trung hòa, nhưng snapshot nguồn vẫn giữ để truy vết.

## 2. Giới hạn theo chế độ

| Effect | Thứ tự | PvE tối đa | PvP tối đa |
|---|---:|---:|---:|
| `BATTLE_MAX_HP_MULTIPLIER` | 100 | 1.25 | 1.10 |
| `BATTLE_DAMAGE_MULTIPLIER` | 200 | 1.20 | 1.10 |
| `BATTLE_DAMAGE_REDUCTION` | 300 | 0.20 | 0.10 |

Chỉ số sức mạnh được tính xác định và làm tròn bốn chữ số:

```text
POWER_INDEX = HP_MULTIPLIER × DAMAGE_MULTIPLIER ÷ (1 − DAMAGE_REDUCTION)
```

Trần tổng hợp là `1.60` cho PvE và `1.30` cho PvP. PvP do đó có bộ giới hạn riêng ở cả từng effect lẫn tổ hợp, không chỉ tái sử dụng trần PvE.

## 3. Điểm chặn runtime

1. `IPetCombatAssetVerifier` compose effect release hiện hành và chặn đội hình trước khi tạo trận nếu từng effect hoặc power index không hợp lệ.
2. Khi tiêu thụ snapshot, Arena compose lại đúng policy version đã ghim để emergency disable có hiệu lực, rồi kiểm tra lại giới hạn.
3. `ApplyMaxHp` và `ApplyDamage` tự kiểm tra giới hạn trước khi tính, nên caller mới không thể bỏ qua policy.
4. `baseDamage <= 0` luôn trả `0`; effect không thể biến câu sai/hòa không sát thương thành một đòn tối thiểu.

Preview phát hành `M06-PET-EFFECT-BALANCE-SIMULATION-1.0` dùng cùng hàm power index và cùng hai hằng số trần. Preview vẫn trả `BLOCK_RELEASE` để quản trị viên thấy metric, còn runtime fail-closed nếu một release không hợp lệ lọt tới consumption.

## 4. Hợp đồng giải thích

Mỗi `PetStateDto` trả `EffectBalance` gồm:

- `PolicyVersion`, `MatchMode` và `PowerIndexFormula`;
- `PowerIndex`, `MaximumPowerIndex`, `IsWithinLimit`;
- danh sách effect theo thứ tự áp dụng, gồm code, unit, giá trị áp dụng và trần của mode.

Payload không chứa ownership ID, source key hoặc dữ liệu nội bộ dùng để compose. Client có thể giải thích “hiệu ứng nào, giá trị nào, theo thứ tự nào và còn trong trần nào” mà không suy diễn công thức.

## 5. Regression gates

- `GATE-M08-014-01`: code effect có thể đổi HP/sát thương sau khi kết quả học thuật được chốt, nhưng không đổi đúng/sai hoặc biến base damage 0 thành damage dương.
- `GATE-M08-014-02`: tổ hợp vượt power index của mode bị chặn tại verification, snapshot consumption và calculator.
- `GATE-M08-014-03`: response giải thích đúng policy, công thức, mode, trần và thứ tự; không lộ source/ownership.
- `GATE-M08-014-04`: simulator và runtime dùng chung power-index implementation và threshold constants để tránh drift.

## 6. Giới hạn nghiệm thu

Đây là bằng chứng implementation local. Việc bật provider/runtime hoặc phát hành staging/live vẫn phụ thuộc `C0-T002`; task này không tự chứng minh tải phân tán, telemetry vận hành hoặc cấu hình production.
