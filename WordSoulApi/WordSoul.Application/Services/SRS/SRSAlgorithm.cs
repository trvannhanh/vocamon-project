using WordSoul.Application.DTOs.SRS;

namespace WordSoul.Application.Services.SRS
{
    /// <summary>
    /// SM-2 (SuperMemo 2) Algorithm Implementation with Stage 1 Soft Lapse and FSRS-compatible Retrievability estimation.
    /// Reference: https://www.supermemo.com/en/archives1990-2015/english/ol/sm2
    /// </summary>
    public class SRSAlgorithm
    {
        private const double ForgettingDecayFactor = 19.0 / 81.0;
        private const double ForgettingDecayExponent = -0.5;
        private const int SoftLapseMaxIntervalDays = 7;

        /// <summary>
        /// Calculate next review parameters based on SM-2.
        /// </summary>
        /// <param name="grade">Quality of recall (0-5)</param>
        /// <param name="currentEF">Current Easiness Factor</param>
        /// <param name="currentInterval">Current interval in days</param>
        /// <param name="currentRepetition">Current repetition count</param>
        /// <returns>Updated SRS parameters</returns>
        public SRSResult CalculateNext(
            int grade,
            double currentEF,
            int currentInterval,
            int currentRepetition,
            DateTime? referenceTime = null,
            SrsAlgorithmSettings? settings = null)
        {
            if (grade < 0 || grade > 5)
                throw new ArgumentException("Grade must be 0-5", nameof(grade));

            var policy = settings ?? SrsAlgorithmSettings.Default;
            policy.Validate();
            var result = new SRSResult();

            // Step 1: Calculate new Easiness Factor
            result.NewEaseFactor = CalculateNewEaseFactor(
                grade,
                currentEF,
                policy);

            // Step 2: Update Repetition count
            result.NewRepetition = grade >= 3
                ? currentRepetition + 1
                : 0;

            // Step 3: Calculate new Interval (with Soft Lapse for established words)
            result.NewInterval = CalculateNewInterval(
                result.NewRepetition,
                currentInterval,
                result.NewEaseFactor,
                policy,
                grade,
                currentRepetition);

            // Step 4: Calculate next review date
            result.NextReviewDate =
                (referenceTime ?? DateTime.UtcNow).AddDays(result.NewInterval);

            // Step 5: Determine memory state
            result.MemoryState = DetermineMemoryState(
                result.NewRepetition,
                result.NewInterval,
                policy);

            return result;
        }

        /// <summary>
        /// SM-2 Easiness Factor calculation:
        /// EF' = EF + (0.1 - (5-q) * (0.08 + (5-q) * 0.02))
        /// </summary>
        private static double CalculateNewEaseFactor(
            int grade,
            double currentEF,
            SrsAlgorithmSettings settings)
        {
            double change = 0.1 - (5 - grade) * (0.08 + (5 - grade) * 0.02);
            double newEF = currentEF + change;

            return Math.Max(
                settings.MinEaseFactor,
                Math.Min(settings.MaxEaseFactor, newEF));
        }

        /// <summary>
        /// SM-2 Interval calculation with Soft Lapse retention for mature/established words.
        /// </summary>
        private static int CalculateNewInterval(
            int repetition,
            int currentInterval,
            double easeFactor,
            SrsAlgorithmSettings settings,
            int grade,
            int currentRepetition)
        {
            switch (repetition)
            {
                case 0:
                    // Soft Lapse (New Theory of Disuse): words that have already passed initial acquisition
                    // retain partial scheduling stability (capped at 7 days) instead of resetting to 0.
                    if (currentRepetition >= 2 || currentInterval >= settings.SecondIntervalDays)
                    {
                        var retentionRatio = grade == 2 ? 0.3 : 0.2;
                        var retainedDays = (int)Math.Round(
                            currentInterval * retentionRatio,
                            MidpointRounding.AwayFromZero);
                        return Math.Clamp(retainedDays, 1, SoftLapseMaxIntervalDays);
                    }

                    return 0;

                case 1:
                    return settings.FirstIntervalDays;

                case 2:
                    return settings.SecondIntervalDays;

                default:
                    return (int)Math.Ceiling(currentInterval * easeFactor);
            }
        }

        /// <summary>
        /// Determine memory state based on repetitions and interval.
        /// </summary>
        private static string DetermineMemoryState(
            int repetition,
            int interval,
            SrsAlgorithmSettings settings)
        {
            if (repetition == 0)
                return "Relearning";

            if (repetition <= 2)
                return "Learning";

            if (interval >= settings.MasteredIntervalDays)
                return "Mastered";

            return "Review";
        }

        /// <summary>
        /// Calculate static retention score (0-100%) from initial-recall accuracy and repetition strength.
        /// </summary>
        public decimal CalculateRetentionScore(
            int correctCount,
            int wrongCount,
            int repetition,
            SrsAlgorithmSettings? settings = null)
        {
            if (correctCount + wrongCount == 0)
                return 0;

            var policy = settings ?? SrsAlgorithmSettings.Default;
            policy.Validate();

            decimal accuracy = (decimal)correctCount / (correctCount + wrongCount) * 100;
            decimal repetitionBonus = Math.Min(
                repetition * policy.RetentionBonusPerRepetition,
                policy.RetentionBonusMaximum);

            return Math.Min(accuracy + repetitionBonus, 100);
        }

        /// <summary>
        /// Estimates current recall probability in [0, 1] using FSRS-4.5/5 power-law forgetting curve:
        /// R(t) = (1 + (19/81) * t / S)^(-0.5), where stability S is approximated from current interval.
        /// At t == Interval, R equals 0.90.
        /// </summary>
        public double CalculateEstimatedRetrievability(
            int currentIntervalDays,
            DateTime lastReviewedAtUtc,
            DateTime asOfUtc)
        {
            var stabilityDays = Math.Max(1.0, currentIntervalDays);
            var elapsedDays = Math.Max(0.0, (asOfUtc - lastReviewedAtUtc).TotalDays);
            if (elapsedDays <= 0.0)
                return 1.0;

            var retrievability = Math.Pow(
                1.0 + (ForgettingDecayFactor * elapsedDays / stabilityDays),
                ForgettingDecayExponent);

            return Math.Round(Math.Clamp(retrievability, 0.0, 1.0), 4);
        }

        /// <summary>
        /// Resolves the most accurate anchor timestamp for elapsed-time forgetting calculations.
        /// Prefers explicit LastReviewedAt when available, then falls back to review history or schedule metadata.
        /// </summary>
        public static DateTime ResolveEffectiveLastReviewUtc(
            DateTime nextReviewTimeUtc,
            int intervalDays,
            DateTime? firstLearnedAtUtc,
            DateTime lastUpdatedUtc,
            DateTime? latestHistoryReviewTimeUtc,
            DateTime asOfUtc,
            DateTime? explicitLastReviewedAtUtc = null)
        {
            if (explicitLastReviewedAtUtc.HasValue && explicitLastReviewedAtUtc.Value <= asOfUtc)
                return explicitLastReviewedAtUtc.Value;

            if (latestHistoryReviewTimeUtc.HasValue && latestHistoryReviewTimeUtc.Value <= asOfUtc)
                return latestHistoryReviewTimeUtc.Value;

            if (nextReviewTimeUtc != default)
            {
                var derivedFromSchedule = nextReviewTimeUtc.AddDays(-Math.Max(1, intervalDays));
                if (derivedFromSchedule <= asOfUtc)
                    return derivedFromSchedule;
            }

            if (firstLearnedAtUtc.HasValue && firstLearnedAtUtc.Value <= asOfUtc)
                return firstLearnedAtUtc.Value;

            if (lastUpdatedUtc != default && lastUpdatedUtc <= asOfUtc)
                return lastUpdatedUtc;

            return asOfUtc;
        }

        public string GetMemoryState(
            int repetition,
            int interval,
            SrsAlgorithmSettings? settings = null)
        {
            var policy = settings ?? SrsAlgorithmSettings.Default;
            policy.Validate();
            return DetermineMemoryState(repetition, interval, policy);
        }
    }
}
