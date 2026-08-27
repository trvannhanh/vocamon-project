using WordSoul.Application.DTOs.Pronunciation;
using WordSoul.Domain.Entities;
using WordSoul.Domain.Enums;

namespace WordSoul.Application.Services;

public static class PronunciationStarterCatalog
{
    public const string Version = "M05-NEWBIE-PRACTICE-LIST-1.4";
    public const string AccentVariantContractVersion = "M05-MULTI-ACCENT-VARIANTS-1.1";
    public const int TransitionAttemptCount = 5;
    public const int PackageSize = 20;

    public const string License = "CC BY-SA 4.0";
    public const string LicenseUrl = "https://creativecommons.org/licenses/by-sa/4.0/";
    private const string NaomiAccentEvidenceUrl = "https://en.wiktionary.org/wiki/User:NaomiAmethyst";

    public static readonly IReadOnlyList<PronunciationStarterAsset> Assets =
    [
        Asset("cat", "con mèo", "/kæt/", 627, [0,0,0,0,0,0,0,0,0,0,0,0,0,13,24,13,9,26,23,30,75,92,100,92,86,92,73,39,30,24,7,4,4,7,2,3,2,1,1,1,9,10,1,1,1,0,0,0,0,0], "8/82", "0269db663f8546b074ccdcb8c652f5c2b35cc261"),
        UsDictionaryAsset("dog", "con chó", "/dɔɡ/", 627, [0,2,2,2,3,3,2,2,3,3,39,15,71,78,90,91,100,88,86,61,29,29,33,53,46,40,34,33,24,15,12,7,6,5,17,8,12,7,5,5,3,4,3,3,3,3,3,3,2,2], "0/06", "ad93d2d7d3233abe4749dc196f10bb4a1d128927"),
        Asset("sun", "mặt trời", "/sʌn/", 848, [0,0,0,0,2,5,9,11,16,11,16,11,8,11,21,91,100,94,79,66,66,58,44,32,27,24,22,19,16,15,13,11,13,11,9,9,4,1,0,0,0,0,0,0,0,0,0,0,0,0], "3/36", "243069dbb5cf14f91f7fe7a7c880887a1e1f57d0"),
        Asset("book", "quyển sách", "/bʊk/", 752, [0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,3,75,100,95,92,80,72,44,15,7,4,1,1,1,1,0,0,9,9,2,2,1,3,1,2,2,1,0,0,0,0,0,0,0,0], "8/85", "954fcc7d4fc1eb591e7a3edf04ca8f7c84d78158"),
        Asset("pen", "bút", "/pɛn/", 797, [0,0,0,0,0,0,0,0,0,9,14,12,8,8,10,41,78,94,100,96,79,66,61,53,51,45,40,37,35,32,28,24,29,25,16,9,3,1,1,0,0,0,0,0,0,0,0,0,0,0], "c/c2", "319930134b40e2fd54d9e2167b6e54c91925838b"),
        Asset("cup", "cái cốc", "/kʌp/", 619, [0,0,0,0,0,0,0,0,0,0,0,0,0,0,10,7,8,9,18,18,22,45,62,85,100,98,77,51,42,26,6,2,1,1,1,1,1,0,0,0,0,1,1,0,1,1,0,0,0,0], "0/05", "9d86be249fe486582ce7aef6694c1bc84483daea"),
        Asset("fish", "con cá", "/fɪʃ/", 749, [0,0,0,0,0,1,2,3,3,5,4,2,2,2,2,7,56,100,94,86,77,60,49,29,13,13,16,10,14,15,14,13,16,17,12,11,9,9,6,4,1,1,0,0,0,0,0,0,0,0], "9/9c", "4b484813dca320222e7c34be114d393440a766b2"),
        Asset("bird", "con chim", "/bɝd/", 821, [0,0,0,0,0,0,0,0,0,0,0,0,0,0,6,77,100,98,92,82,70,60,52,41,36,35,29,27,28,27,27,23,6,2,12,4,4,4,2,1,1,0,0,0,0,0,0,0,0,0], "5/51", "258328d1d421e26ceac1c11d6ad50d57a1a281b5"),
        Asset("tree", "cái cây", "/tri/", 851, [0,0,0,0,0,0,0,0,0,0,0,0,6,20,53,55,40,30,25,26,29,99,98,100,94,87,78,64,59,52,44,42,35,32,27,21,17,14,8,2,0,0,0,0,0,0,0,0,0,0], "5/54", "3fcef3dffabb4e4c2601bea313c51d9ba68171e9"),
        Asset("milk", "sữa", "/mɪlk/", 683, [0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,7,44,52,60,71,98,97,97,100,94,72,59,50,33,14,2,2,1,1,1,0,0,0,7,4,3,2,2,1,3,2,1,0], "5/5a", "432f7cd0b630f4cd31413d0bd6c629d2d0c2b805"),
        Asset("hand", "bàn tay", "/hænd/", 931, [0,0,6,2,1,0,1,3,5,10,14,18,20,57,87,96,94,100,99,80,72,78,75,73,67,59,48,41,36,34,30,27,25,21,15,7,14,5,3,2,0,0,0,0,0,0,0,0,0,0], "7/7b", "e32fbbd0f984f4ee79ef41853907ed44688e59cf"),
        Asset("red", "màu đỏ", "/rɛd/", 752, [0,0,0,0,0,0,0,0,0,0,0,0,0,0,5,16,22,28,50,75,93,100,96,99,97,88,74,61,56,48,40,40,37,15,8,6,5,2,5,6,6,4,2,1,1,0,0,0,0,0], "6/61", "b442ca69ecc97c08e9face7fee5d6e13d0cfaa5c"),
        Asset("blue", "màu xanh dương", "/blu/", 891, [0,0,0,0,0,0,0,0,0,0,0,0,0,6,90,100,91,69,46,51,83,84,81,77,70,59,51,45,38,31,26,20,14,9,11,12,9,6,2,1,0,1,0,0,0,0,0,0,0,0], "8/8a", "4bb22c33d91abe61179a4e5652f0bf13a7e7e6df"),
        Asset("house", "ngôi nhà", "/haʊs/", 664, [0,0,0,0,0,0,0,1,1,0,0,2,6,8,11,16,18,18,48,85,94,100,93,74,66,61,54,43,36,22,19,17,11,6,9,9,13,14,13,11,10,11,11,11,11,12,7,6,7,4], "8/8a", "8f5ae4d007d60f368feb5f778f84b08fb00193dc"),
        Asset("school", "trường học", "/skul/", 800, [2,5,14,19,28,31,32,30,11,3,1,1,7,23,9,57,77,85,80,67,95,90,92,100,91,81,69,58,42,44,28,24,26,23,20,9,2,1,0,0,0,0,0,0,0,0,0,0,0,0], "4/48", "f547d8e0209c100a424a1e90060665857108c68d"),
        Asset("friend", "người bạn", "/frɛnd/", 816, [0,0,0,0,0,0,1,3,7,4,4,3,6,7,4,92,100,90,76,70,67,54,46,42,28,26,24,23,21,20,19,16,15,13,10,6,9,4,2,1,1,0,0,0,0,0,0,0,0,0], "c/c0", "30b32d8ade37923c182d1b30877ba52848505f9d"),
        Asset("happy", "vui vẻ", "/ˈhæpi/", 909, [0,0,2,1,0,0,0,2,4,10,12,15,16,28,72,95,100,81,71,70,7,2,1,1,1,2,59,52,46,37,31,33,31,26,22,16,13,6,1,0,0,0,0,0,0,0,0,0,0,0], "c/c8", "636d9e545a39256bb5350f4c8648b7aa2e933d66"),
        UsDictionaryAsset("water", "nước", "/ˈwɔtɚ/", 766, [0,2,2,1,2,2,1,1,2,2,16,25,30,43,64,93,82,89,97,100,75,42,26,20,29,22,17,15,4,8,5,4,3,2,2,2,2,2,1,2,2,2,1,1,2,2,1,1,2,1], "b/bd", "3b17ab12ed367a8bd8e639d89650e43238983e34"),
        Asset("mother", "mẹ", "/ˈmʌðɚ/", 883, [0,0,0,0,0,0,0,0,0,0,0,0,0,18,26,59,81,91,98,100,99,85,26,5,3,7,45,49,49,46,37,29,24,18,13,11,8,6,6,3,2,1,0,0,0,0,0,0,0,0], "2/21", "3e9cfd74053e4abf6eb4afaeb9004b55d5aa05e9"),
        Asset("father", "bố", "/ˈfɑðɚ/", 829, [0,0,0,0,0,0,1,1,2,3,8,4,6,3,3,88,93,99,100,99,85,72,71,62,7,2,5,5,32,30,26,22,16,12,9,7,5,5,3,2,1,1,1,0,0,0,0,0,0,0], "a/a1", "dffd1d612a23f7dcdeed16ac449527ba5b7ff9be")
    ];

    private static readonly IReadOnlyList<PronunciationStarterAsset> AdditionalAccentAssets =
    [
        new(
            "water",
            "nước",
            "/ˈwɔː.tə/",
            "https://upload.wikimedia.org/wikipedia/commons/1/1a/En-uk-water.ogg",
            "https://commons.wikimedia.org/wiki/File:En-uk-water.ogg",
            "Speaker: Judith Franck; Source: Association Shtooka",
            "CC BY 3.0 US",
            "https://creativecommons.org/licenses/by/3.0/us/",
            "138388c677dc2f838e9935cfbda64c6cb457bd32",
            "en-GB",
            "https://commons.wikimedia.org/wiki/File:En-uk-water.ogg",
            "application/ogg",
            1,
            1250,
            [0,1,1,1,0,1,1,1,1,1,1,2,28,30,51,67,77,79,100,88,5,60,63,27,62,53,47,45,26,7,3,2,2,2,2,3,1,2,1,1,1,1,0,1,1,1,1,1,1,1])
    ];

    private static readonly IReadOnlyList<PronunciationStarterAsset> AllAccentAssets =
        Assets.Concat(AdditionalAccentAssets).ToList();

    public static readonly IReadOnlyList<string> CanonicalWords = Assets.Select(asset => asset.Word).ToList();

    public static IReadOnlyList<Vocabulary> SelectEligible(
        IEnumerable<Vocabulary> curated,
        IEnumerable<Vocabulary> fallback)
    {
        var rank = CanonicalWords.Select((word, index) => (word, index))
            .ToDictionary(x => x.word, x => x.index, StringComparer.OrdinalIgnoreCase);
        return curated.Concat(fallback)
            .Where(v => !v.IsCustom && v.CEFRLevel is CEFRLevel.A1 or CEFRLevel.A2)
            .Select(v => (Vocabulary: v, Eligibility: PronunciationWordEligibilityPolicy.Evaluate(v)))
            .Where(x => x.Eligibility.IsEligible)
            .GroupBy(x => x.Vocabulary.Id)
            .Select(group => group.First().Vocabulary)
            .OrderBy(v => rank.GetValueOrDefault(v.Word?.Trim() ?? string.Empty, int.MaxValue))
            .ThenBy(v => v.CEFRLevel)
            .ThenBy(v => v.Id)
            .Take(PackageSize)
            .ToList();
    }

    public static AudioModelSampleDto? TryCreateAudioModelSample(Vocabulary vocabulary)
    {
        var asset = Assets.SingleOrDefault(candidate =>
            string.Equals(candidate.SourceSha1, vocabulary.PronunciationAudioSourceSha1,
                StringComparison.Ordinal));
        if (asset is null ||
            !string.Equals(asset.Word, vocabulary.Word?.Trim(), StringComparison.OrdinalIgnoreCase) ||
            !string.Equals(asset.Meaning, vocabulary.Meaning?.Trim(), StringComparison.Ordinal) ||
            !string.Equals(asset.Ipa, vocabulary.Pronunciation?.Trim(), StringComparison.Ordinal) ||
            !string.Equals(asset.MediaUrl, vocabulary.PronunciationUrl?.Trim(), StringComparison.Ordinal) ||
            !string.Equals(asset.SourceUrl, vocabulary.PronunciationAudioSourceUrl?.Trim(), StringComparison.Ordinal) ||
            !string.Equals(asset.License, vocabulary.PronunciationAudioLicense?.Trim(), StringComparison.Ordinal) ||
            !string.Equals(asset.LicenseUrl, vocabulary.PronunciationAudioLicenseUrl?.Trim(), StringComparison.Ordinal) ||
            !string.Equals(asset.Attribution, vocabulary.PronunciationAudioAttribution?.Trim(), StringComparison.Ordinal) ||
            !vocabulary.PronunciationAudioRightsCleared)
            return null;

        return MapAudioModelSample(vocabulary.Id, vocabulary.Meaning ?? asset.Meaning, asset);
    }

    public static IReadOnlyList<AudioModelSampleDto> GetAccentVariants(Vocabulary vocabulary)
    {
        var primary = TryCreateAudioModelSample(vocabulary);
        if (primary is null) return [];

        return AllAccentAssets
            .Where(asset => string.Equals(asset.Word, primary.Headword, StringComparison.OrdinalIgnoreCase) &&
                string.Equals(asset.Meaning, primary.Meaning, StringComparison.Ordinal))
            .Select(asset => MapAudioModelSample(vocabulary.Id, primary.Meaning, asset))
            .Where(sample => sample is not null)
            .Cast<AudioModelSampleDto>()
            .OrderBy(sample => sample.AccentCode == primary.AccentCode ? 0 : 1)
            .ThenBy(sample => sample.AccentCode, StringComparer.Ordinal)
            .ToList();
    }

    public static AudioModelSampleDto? ResolveAccentVariant(Vocabulary vocabulary, string targetAccent) =>
        GetAccentVariants(vocabulary).SingleOrDefault(sample =>
            string.Equals(sample.AccentCode, targetAccent, StringComparison.Ordinal));

    private static AudioModelSampleDto? MapAudioModelSample(
        int vocabularyId, string meaning, PronunciationStarterAsset asset)
    {
        var sample = new AudioModelSampleDto
        {
            VocabularyId = vocabularyId,
            Headword = asset.Word,
            Meaning = meaning,
            AccentCode = asset.AccentCode,
            IpaTranscript = asset.Ipa,
            PrimaryStressIndex = asset.PrimaryStressIndex,
            DurationMs = asset.DurationMs,
            AudioUrl = asset.MediaUrl,
            MimeType = asset.MimeType,
            WaveformPeaks = asset.WaveformPeaks.ToList(),
            Phonemes = [],
            Provenance = new AudioModelProvenanceDto
            {
                DataVersion = PronunciationAudioModelValidator.Version,
                SourceUrl = asset.SourceUrl,
                SourceSha1 = asset.SourceSha1,
                AccentEvidenceUrl = asset.AccentEvidenceUrl,
                DerivedDataAlgorithmVersion = PronunciationWaveformPeaks.AlgorithmVersion,
                Creator = asset.Attribution,
                License = asset.License,
                LicenseUrl = asset.LicenseUrl
            }
        };
        return PronunciationAudioModelValidator.Validate(sample).Count == 0 ? sample : null;
    }

    private static PronunciationStarterAsset Asset(
        string word,
        string meaning,
        string ipa,
        int durationMs,
        IReadOnlyList<int> waveformPeaks,
        string uploadPath,
        string sourceSha1)
    {
        const string speakerSlug = "Naomi_Persephone_Amethyst_%28NaomiAmethyst%29";
        var fileName = $"LL-Q1860_%28eng%29-{speakerSlug}-{word}.wav";
        return new PronunciationStarterAsset(
            word,
            meaning,
            ipa,
            $"https://upload.wikimedia.org/wikipedia/commons/{uploadPath}/{fileName}",
            $"https://commons.wikimedia.org/wiki/File:{fileName}",
            "Speaker: Naomi Persephone Amethyst; Recorder: NaomiAmethyst",
            License,
            LicenseUrl,
            sourceSha1,
            "en-US",
            NaomiAccentEvidenceUrl,
            "audio/wav",
            1,
            durationMs,
            waveformPeaks);
    }

    private static PronunciationStarterAsset UsDictionaryAsset(
        string word,
        string meaning,
        string ipa,
        int durationMs,
        IReadOnlyList<int> waveformPeaks,
        string uploadPath,
        string sourceSha1)
    {
        var fileName = $"En-us-{word}.ogg";
        var sourceUrl = $"https://commons.wikimedia.org/wiki/File:{fileName}";
        return new PronunciationStarterAsset(
            word,
            meaning,
            ipa,
            $"https://upload.wikimedia.org/wikipedia/commons/{uploadPath}/{fileName}",
            sourceUrl,
            "Speaker/Recorder: Dvortygirl",
            "CC BY-SA 3.0",
            "https://creativecommons.org/licenses/by-sa/3.0/",
            sourceSha1,
            "en-US",
            sourceUrl,
            "application/ogg",
            1,
            durationMs,
            waveformPeaks);
    }
}

public sealed record PronunciationStarterAsset(
    string Word,
    string Meaning,
    string Ipa,
    string MediaUrl,
    string SourceUrl,
    string Attribution,
    string License,
    string LicenseUrl,
    string SourceSha1,
    string AccentCode,
    string AccentEvidenceUrl,
    string MimeType,
    int PrimaryStressIndex,
    int DurationMs,
    IReadOnlyList<int> WaveformPeaks);
