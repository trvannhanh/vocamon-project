using WordSoul.Application.DTOs.Pronunciation;
using WordSoul.Application.Exceptions;
using WordSoul.Application.Interfaces.Services;

namespace WordSoul.Application.Services;

public sealed class PronunciationMemoryImpactPolicy : IPronunciationMemoryImpactPolicy
{
    public const string PolicyVersion = "m04-pronunciation-memory-impact-v1";
    public const string Disposition = "PROFILE_ONLY";
    public const string EvidenceReason = "PRONUNCIATION_EVIDENCE_RECORDED";
    public const string MemoryReason = "PRONUNCIATION_SEPARATE_SKILL";

    private static readonly HashSet<string> SupportedClassifications =
        ["MASTERED", "GOOD", "NEEDS_PRACTICE", "SUBSTANDARD"];

    public PronunciationMemoryImpactDecision Evaluate(string classification)
    {
        if (!SupportedClassifications.Contains(classification))
            throw new BadRequestException("Pronunciation classification is not eligible for impact policy.");

        return new PronunciationMemoryImpactDecision
        {
            PolicyVersion = PolicyVersion,
            ImpactDisposition = Disposition,
            ImpactReasonCode = EvidenceReason,
            MemoryImpactReasonCode = MemoryReason,
            MemoryMutationAllowed = false,
            MaxIntervalDeltaDays = 0,
            MaxEasinessFactorDelta = 0
        };
    }
}
