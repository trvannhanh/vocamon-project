using WordSoul.Application.DTOs.Pronunciation;

namespace WordSoul.Application.Interfaces.Services;

public interface IPronunciationMemoryImpactPolicy
{
    PronunciationMemoryImpactDecision Evaluate(string classification);
}
