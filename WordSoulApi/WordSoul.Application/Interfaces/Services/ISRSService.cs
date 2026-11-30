using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using WordSoul.Application.DTOs.SRS;
using WordSoul.Domain.Enums;

namespace WordSoul.Application.Interfaces.Services
{
    public interface ISRSService
    {
        /// <summary>
        /// Update progress after review session
        /// </summary>
        Task<SRSUpdateResult> UpdateAfterReviewAsync(
            int userId,
            int vocabularyId,
            int grade,
            CancellationToken ct = default);

        /// <summary>
        /// Channel-aware overload for review flows where InitialRecall modality matters (e.g. ReviewV6 Speaking guard).
        /// </summary>
        Task<SRSUpdateResult> UpdateAfterReviewAsync(
            int userId,
            int vocabularyId,
            int grade,
            QuestionType? recallQuestionType,
            CancellationToken ct = default) =>
            UpdateAfterReviewAsync(userId, vocabularyId, grade, ct);

        /// <summary>
        /// Get vocabularies due for review
        /// </summary>
        Task<List<VocabularyDueDto>> GetDueVocabulariesAsync(
            int userId,
            int limit = 20,
            CancellationToken ct = default);

        /// <summary>
        /// Calculate overall retention score for user
        /// </summary>
        Task<decimal> GetOverallRetentionScoreAsync(
            int userId,
            CancellationToken ct = default);
    }
}
