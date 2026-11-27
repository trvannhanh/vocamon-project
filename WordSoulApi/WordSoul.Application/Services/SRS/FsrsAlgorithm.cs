using WordSoul.Application.DTOs.SRS;

namespace WordSoul.Application.Services.SRS;

/// <summary>
/// FSRS-5 (Free Spaced Repetition Scheduler v5) Shadow Calculator.
/// Uses the official 19 pre-trained default parameters (w0..w18) with same-day stability handling
/// and New Theory of Disuse post-lapse recovery.
/// </summary>
public sealed class FsrsAlgorithm
{
    public const string DefaultParameterVersion = "fsrs-5-default-19";
    public const double DefaultDesiredRetention = 0.90;
    public const double ForgettingDecayFactor = 19.0 / 81.0;
    public const double ForgettingDecayExponent = -0.5;
    private const double MinDifficulty = 1.0;
    private const double MaxDifficulty = 10.0;
    private const double MinStabilityDays = 0.01;

    /// <summary>
    /// Official pre-trained FSRS-5 default weights w[0..18].
    /// </summary>
    public static readonly double[] DefaultWeights =
    [
        0.40255, // w0: initial stability (Again)
        1.18385, // w1: initial stability (Hard)
        3.173,   // w2: initial stability (Good)
        15.69105,// w3: initial stability (Easy)
        7.1949,  // w4: initial difficulty anchor
        0.5345,  // w5: initial difficulty grade slope
        1.4604,  // w6: difficulty delta weight
        0.0046,  // w7: mean reversion weight
        1.54575, // w8: stability recall log-multiplier
        0.1192,  // w9: stability saturation exponent S^-w9
        1.01925, // w10: retrievability recall exponent
        1.9395,  // w11: lapse stability multiplier
        0.11,    // w12: lapse difficulty exponent
        0.29605, // w13: lapse stability exponent
        2.2698,  // w14: lapse retrievability exponent
        0.2315,  // w15: Hard penalty
        2.9898,  // w16: Easy bonus
        0.51655, // w17: same-day short-term slope
        0.6621   // w18: same-day short-term offset
    ];

    /// <summary>
    /// Maps SM-2 InitialRecall grade (0..5) to FSRS rating (1=Again, 2=Hard, 3=Good, 4=Easy).
    /// Grades &lt; 3 (including NearMiss grade 2) map to Again (1) so binary pass/fail logs stay clean.
    /// </summary>
    public static int MapGradeToRating(int sm2Grade)
    {
        if (sm2Grade is < 0 or > 5)
            throw new ArgumentOutOfRangeException(nameof(sm2Grade), "Grade must be between 0 and 5.");

        return sm2Grade switch
        {
            <= 2 => 1, // Again
            3 => 2,    // Hard
            4 => 3,    // Good
            _ => 4     // Easy
        };
    }

    public double CalculateRetrievability(double elapsedDays, double stabilityDays)
    {
        if (stabilityDays <= 0)
            return 0.0;
        if (elapsedDays <= 0)
            return 1.0;

        var retrievability = Math.Pow(
            1.0 + (ForgettingDecayFactor * (elapsedDays / stabilityDays)),
            ForgettingDecayExponent);

        return Math.Round(Math.Clamp(retrievability, 0.0, 1.0), 6);
    }

    public double CalculateOptimalIntervalDays(double stabilityDays, double desiredRetention = DefaultDesiredRetention)
    {
        if (desiredRetention is <= 0.5 or >= 1.0 || double.IsNaN(desiredRetention))
            throw new ArgumentOutOfRangeException(nameof(desiredRetention), "Desired retention must be in (0.5, 1.0).");

        var safeStability = Math.Max(MinStabilityDays, stabilityDays);
        return (safeStability / ForgettingDecayFactor) * (Math.Pow(desiredRetention, -2.0) - 1.0);
    }

    public int CalculateScheduledIntervalDays(double stabilityDays, double desiredRetention = DefaultDesiredRetention)
    {
        var optimalDays = CalculateOptimalIntervalDays(stabilityDays, desiredRetention);
        return Math.Max(1, (int)Math.Round(optimalDays, MidpointRounding.AwayFromZero));
    }

    public FsrsShadowResult CalculateShadow(
        int sm2Grade,
        double? currentDifficulty,
        double? currentStability,
        DateTime? lastAnchorUtc,
        DateTime reviewTimeUtc,
        double desiredRetention = DefaultDesiredRetention,
        double[]? weights = null,
        string parameterVersion = DefaultParameterVersion)
    {
        var w = weights ?? DefaultWeights;
        if (w.Length != 19)
            throw new ArgumentException("FSRS-5 requires exactly 19 weights (w0..w18).", nameof(weights));
        if (desiredRetention is <= 0.5 or >= 1.0 || double.IsNaN(desiredRetention))
            throw new ArgumentOutOfRangeException(nameof(desiredRetention), "Desired retention must be in (0.5, 1.0).");

        var rating = MapGradeToRating(sm2Grade);
        var elapsedDays = lastAnchorUtc.HasValue
            ? Math.Max(0.0, (reviewTimeUtc - lastAnchorUtc.Value).TotalDays)
            : 0.0;

        double newDifficulty;
        double newStability;
        double predictedRetrievability;

        if (!currentDifficulty.HasValue || !currentStability.HasValue)
        {
            predictedRetrievability = lastAnchorUtc.HasValue
                ? CalculateRetrievability(elapsedDays, 1.0)
                : 1.0;
            newStability = Math.Max(MinStabilityDays, w[rating - 1]);
            newDifficulty = ClampDifficulty(w[4] - Math.Exp(w[5] * (rating - 1)) + 1.0);
        }
        else
        {
            var prevD = ClampDifficulty(currentDifficulty.Value);
            var prevS = Math.Max(MinStabilityDays, currentStability.Value);
            predictedRetrievability = CalculateRetrievability(elapsedDays, prevS);

            newDifficulty = UpdateDifficulty(prevD, rating, w);

            if (elapsedDays < 1.0)
            {
                // FSRS-5 same-day / short-term update
                newStability = Math.Max(
                    MinStabilityDays,
                    prevS * Math.Exp(w[17] * (rating - 3 + w[18])));
            }
            else if (rating == 1)
            {
                // Post-Lapse stability (New Theory of Disuse): partial retention instead of zeroing out
                var postLapse = w[11]
                    * Math.Pow(newDifficulty, -w[12])
                    * (Math.Pow(prevS + 1.0, w[13]) - 1.0)
                    * Math.Exp(w[14] * (1.0 - predictedRetrievability));
                newStability = Math.Min(prevS, Math.Max(MinStabilityDays, postLapse));
            }
            else
            {
                var hardPenalty = rating == 2 ? w[15] : 1.0;
                var easyBonus = rating == 4 ? w[16] : 1.0;
                var growthFactor = Math.Exp(w[8])
                    * (11.0 - newDifficulty)
                    * Math.Pow(prevS, -w[9])
                    * (Math.Exp(w[10] * (1.0 - predictedRetrievability)) - 1.0)
                    * hardPenalty
                    * easyBonus
                    + 1.0;
                newStability = Math.Max(MinStabilityDays, prevS * growthFactor);
            }
        }

        var scheduledDays = rating == 1
            ? Math.Max(0, (int)Math.Round(CalculateOptimalIntervalDays(newStability, desiredRetention), MidpointRounding.AwayFromZero))
            : CalculateScheduledIntervalDays(newStability, desiredRetention);

        return new FsrsShadowResult(
            Rating: rating,
            ParameterVersion: parameterVersion,
            DifficultyBefore: currentDifficulty,
            DifficultyAfter: Math.Round(newDifficulty, 6),
            StabilityBefore: currentStability,
            StabilityAfter: Math.Round(newStability, 6),
            PredictedRetrievability: predictedRetrievability,
            ScheduledIntervalDays: scheduledDays,
            DesiredRetention: desiredRetention,
            ElapsedDays: Math.Round(elapsedDays, 6));
    }

    private static double UpdateDifficulty(double currentDifficulty, int rating, double[] w)
    {
        var d0Easy = ClampDifficulty(w[4] - Math.Exp(w[5] * 3.0) + 1.0);
        var delta = -w[6] * (rating - 3.0);
        var damped = currentDifficulty + delta * ((10.0 - currentDifficulty) / 9.0);
        var reverted = w[7] * d0Easy + (1.0 - w[7]) * damped;
        return ClampDifficulty(reverted);
    }

    private static double ClampDifficulty(double difficulty) =>
        Math.Clamp(difficulty, MinDifficulty, MaxDifficulty);
}
