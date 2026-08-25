using WordSoul.Application.DTOs.Pronunciation;
using WordSoul.Application.Interfaces.Services;
using WordSoul.Domain.Enums;

namespace WordSoul.Application.Services;

public static class PronunciationFeedbackPolicy
{
    public const string Mastered = "MASTERED";
    public const string Good = "GOOD";
    public const string NeedsPractice = "NEEDS_PRACTICE";
    public const string Substandard = "SUBSTANDARD";

    public static PronunciationScoreDecision Evaluate(double accuracy, double fluency,
        double completeness, double rawOverall)
    {
        var overall = rawOverall;
        string? capReason = null;

        if (accuracy < 50 && fluency >= 85)
        {
            overall = Math.Min(overall, 55);
            capReason = "ACCURACY_GUARD_TRIGGERED";
        }
        else if (completeness < 60)
        {
            overall = Math.Min(overall, 60);
            capReason = "COMPLETENESS_GUARD_TRIGGERED";
        }
        else if (accuracy >= 85 && fluency < 45)
        {
            overall = Math.Min(overall, 72);
            capReason = "FLUENCY_PENALTY_SOFTENED";
        }

        var classification = capReason == "FLUENCY_PENALTY_SOFTENED"
            ? Good
            : Classify(overall, accuracy, fluency, completeness);
        var legacyResult = classification switch
        {
            Mastered => PronunciationResult.Perfect,
            Good or NeedsPractice => PronunciationResult.NearMiss,
            _ => PronunciationResult.Wrong
        };
        return new PronunciationScoreDecision(overall, classification, legacyResult, capReason);
    }

    public static string Classify(double overall, double accuracy, double fluency, double completeness)
    {
        if (overall >= 85 && accuracy >= 80 && fluency >= 80 && completeness >= 85) return Mastered;
        if (overall >= 70 && accuracy >= 65 && fluency >= 60 && completeness >= 75) return Good;
        if (overall >= 50 && accuracy >= 45 && fluency >= 40 && completeness >= 60) return NeedsPractice;
        return Substandard;
    }

    public static FriendlyFeedbackDto BuildFriendlyFeedback(string classification)
    {
        var feedback = classification switch
        {
            Mastered => new FriendlyFeedbackDto
            {
                Headline = "Xuất sắc!",
                EncouragementMessage = "Phát âm của bạn rất rõ ràng. Hãy giữ nhịp luyện tập này nhé!",
                AccentHighlightColor = "#10B981",
                SuggestedActions = [
                    Action("NEXT_WORD", "Tiếp tục", true),
                    Action("LISTEN_MODEL", "Nghe lại mẫu", false)]
            },
            Good => new FriendlyFeedbackDto
            {
                Headline = "Rất tốt!",
                EncouragementMessage = "Bạn đã phát âm rõ ràng. Luyện thêm một chút sẽ giúp âm tự nhiên hơn.",
                AccentHighlightColor = "#10B981",
                SuggestedActions = [
                    Action("NEXT_WORD", "Tiếp tục", true),
                    Action("RETRY", "Thử lại", false),
                    Action("LISTEN_MODEL", "Nghe lại mẫu", false)]
            },
            NeedsPractice => new FriendlyFeedbackDto
            {
                Headline = "Khá lắm!",
                EncouragementMessage = "Hãy chú ý các âm được gợi ý rồi thử lại nhé.",
                AccentHighlightColor = "#F59E0B",
                SuggestedActions = [
                    Action("RETRY", "Thử lại ngay", true),
                    Action("LISTEN_MODEL", "Nghe lại mẫu", false)]
            },
            _ => new FriendlyFeedbackDto
            {
                Headline = "Tiếp tục cố gắng nhé!",
                EncouragementMessage = "Hãy nghe mẫu ở tốc độ chậm, tập từng âm rồi thử lại.",
                AccentHighlightColor = "#EF4444",
                SuggestedActions = [
                    Action("SLOW_PLAYBACK", "Nghe mẫu 0.75x", true),
                    Action("RETRY", "Thử lại", false)]
            }
        };
        return feedback;
    }

    public static PriorityPhonemeFeedbackDto BuildPriorityFeedback(string canonicalWord,
        IReadOnlyList<PhonemeAssessmentDetail> phonemes)
    {
        var tips = phonemes
            .Where(p => p.AccuracyScore < 70 && HasValidSpan(p, canonicalWord))
            .OrderBy(p => p.AccuracyScore)
            .ThenBy(p => p.CharStartIndex)
            .Take(2)
            .Select(p => new TargetPhonemeTipDto
            {
                PhonemeIpa = p.Phoneme,
                Score = p.AccuracyScore,
                CharStartIndex = p.CharStartIndex!.Value,
                CharLength = p.CharLength!.Value,
                ArticulationTipVi = ArticulationTip(p.Phoneme)
            }).ToList();
        return new PriorityPhonemeFeedbackDto { CanonicalWord = canonicalWord, PriorityWeakPhonemes = tips };
    }

    public static string HighlightColor(double score) => score >= 80 ? "#10B981" : score >= 50 ? "#F59E0B" : "#EF4444";

    private static bool HasValidSpan(PhonemeAssessmentDetail phoneme, string word) =>
        phoneme.CharStartIndex is >= 0 && phoneme.CharLength is > 0 &&
        phoneme.CharStartIndex.Value + phoneme.CharLength.Value <= word.Length;

    private static ActionPromptDto Action(string type, string label, bool primary) =>
        new() { ActionType = type, ButtonLabel = label, IsPrimary = primary };

    private static string ArticulationTip(string phoneme) => phoneme.Trim('/').ToLowerInvariant() switch
    {
        "θ" => "Đặt nhẹ đầu lưỡi giữa hai hàm răng và đẩy luồng hơi ra.",
        "ð" => "Đặt nhẹ đầu lưỡi giữa hai hàm răng và rung giọng.",
        "r" or "ɹ" => "Cong nhẹ đầu lưỡi, không chạm vòm miệng và giữ môi hơi tròn.",
        "ŋ" => "Nâng phần sau của lưỡi, giữ đầu lưỡi thấp và đưa hơi qua mũi.",
        "s" => "Giữ răng gần nhau và đẩy luồng hơi đều qua giữa lưỡi.",
        _ => "Nghe lại âm mẫu chậm và luyện riêng âm này trước khi đọc cả từ."
    };
}

public sealed record PronunciationScoreDecision(double OverallScore, string Classification,
    PronunciationResult LegacyResult, string? CapReason);
