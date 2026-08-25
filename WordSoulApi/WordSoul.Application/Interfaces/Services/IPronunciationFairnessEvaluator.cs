using WordSoul.Application.DTOs.Pronunciation;

namespace WordSoul.Application.Interfaces.Services;

public interface IPronunciationFairnessEvaluator
{
    PronunciationFairnessReport Evaluate(IReadOnlyCollection<PronunciationFairnessSample> samples);
}
