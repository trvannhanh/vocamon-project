using WordSoul.Domain.Entities;
using WordSoul.Domain.Enums;

namespace WordSoul.Application.Services;

public static class PronunciationStarterCatalog
{
    public const string Version = "M05-NEWBIE-PRACTICE-LIST-1.2";
    public const int TransitionAttemptCount = 5;
    public const int PackageSize = 20;

    public const string License = "CC BY-SA 4.0";
    public const string LicenseUrl = "https://creativecommons.org/licenses/by-sa/4.0/";

    public static readonly IReadOnlyList<PronunciationStarterAsset> Assets =
    [
        Asset("cat", "con mèo", "/kæt/", "8/82", "Naomi_Persephone_Amethyst_%28NaomiAmethyst%29", "Speaker: Naomi Persephone Amethyst; Recorder: NaomiAmethyst", "0269db663f8546b074ccdcb8c652f5c2b35cc261"),
        Asset("dog", "con chó", "/dɒɡ/", "b/bd", "Greenman", "Speaker: Greenman; Recorder: Greenman", "f3867c4e1d87c4f7613c96d19bb19828957bb5ca"),
        Asset("sun", "mặt trời", "/sʌn/", "3/36", "Naomi_Persephone_Amethyst_%28NaomiAmethyst%29", "Speaker: Naomi Persephone Amethyst; Recorder: NaomiAmethyst", "243069dbb5cf14f91f7fe7a7c880887a1e1f57d0"),
        Asset("book", "quyển sách", "/bʊk/", "8/85", "Naomi_Persephone_Amethyst_%28NaomiAmethyst%29", "Speaker: Naomi Persephone Amethyst; Recorder: NaomiAmethyst", "954fcc7d4fc1eb591e7a3edf04ca8f7c84d78158"),
        Asset("pen", "bút", "/pen/", "c/c2", "Naomi_Persephone_Amethyst_%28NaomiAmethyst%29", "Speaker: Naomi Persephone Amethyst; Recorder: NaomiAmethyst", "319930134b40e2fd54d9e2167b6e54c91925838b"),
        Asset("cup", "cái cốc", "/kʌp/", "0/05", "Naomi_Persephone_Amethyst_%28NaomiAmethyst%29", "Speaker: Naomi Persephone Amethyst; Recorder: NaomiAmethyst", "9d86be249fe486582ce7aef6694c1bc84483daea"),
        Asset("fish", "con cá", "/fɪʃ/", "9/9c", "Naomi_Persephone_Amethyst_%28NaomiAmethyst%29", "Speaker: Naomi Persephone Amethyst; Recorder: NaomiAmethyst", "4b484813dca320222e7c34be114d393440a766b2"),
        Asset("bird", "con chim", "/bɜːd/", "5/51", "Naomi_Persephone_Amethyst_%28NaomiAmethyst%29", "Speaker: Naomi Persephone Amethyst; Recorder: NaomiAmethyst", "258328d1d421e26ceac1c11d6ad50d57a1a281b5"),
        Asset("tree", "cái cây", "/triː/", "5/54", "Naomi_Persephone_Amethyst_%28NaomiAmethyst%29", "Speaker: Naomi Persephone Amethyst; Recorder: NaomiAmethyst", "3fcef3dffabb4e4c2601bea313c51d9ba68171e9"),
        Asset("milk", "sữa", "/mɪlk/", "5/5a", "Naomi_Persephone_Amethyst_%28NaomiAmethyst%29", "Speaker: Naomi Persephone Amethyst; Recorder: NaomiAmethyst", "432f7cd0b630f4cd31413d0bd6c629d2d0c2b805"),
        Asset("hand", "bàn tay", "/hænd/", "7/7b", "Naomi_Persephone_Amethyst_%28NaomiAmethyst%29", "Speaker: Naomi Persephone Amethyst; Recorder: NaomiAmethyst", "e32fbbd0f984f4ee79ef41853907ed44688e59cf"),
        Asset("red", "màu đỏ", "/red/", "6/61", "Naomi_Persephone_Amethyst_%28NaomiAmethyst%29", "Speaker: Naomi Persephone Amethyst; Recorder: NaomiAmethyst", "b442ca69ecc97c08e9face7fee5d6e13d0cfaa5c"),
        Asset("blue", "màu xanh dương", "/bluː/", "8/8a", "Naomi_Persephone_Amethyst_%28NaomiAmethyst%29", "Speaker: Naomi Persephone Amethyst; Recorder: NaomiAmethyst", "4bb22c33d91abe61179a4e5652f0bf13a7e7e6df"),
        Asset("house", "ngôi nhà", "/haʊs/", "8/8a", "Naomi_Persephone_Amethyst_%28NaomiAmethyst%29", "Speaker: Naomi Persephone Amethyst; Recorder: NaomiAmethyst", "8f5ae4d007d60f368feb5f778f84b08fb00193dc"),
        Asset("school", "trường học", "/skuːl/", "4/48", "Naomi_Persephone_Amethyst_%28NaomiAmethyst%29", "Speaker: Naomi Persephone Amethyst; Recorder: NaomiAmethyst", "f547d8e0209c100a424a1e90060665857108c68d"),
        Asset("friend", "người bạn", "/frend/", "c/c0", "Naomi_Persephone_Amethyst_%28NaomiAmethyst%29", "Speaker: Naomi Persephone Amethyst; Recorder: NaomiAmethyst", "30b32d8ade37923c182d1b30877ba52848505f9d"),
        Asset("happy", "vui vẻ", "/ˈhæpi/", "c/c8", "Naomi_Persephone_Amethyst_%28NaomiAmethyst%29", "Speaker: Naomi Persephone Amethyst; Recorder: NaomiAmethyst", "636d9e545a39256bb5350f4c8648b7aa2e933d66"),
        Asset("water", "nước", "/ˈwɔːtə/", "5/5b", "Lirazelf", "Speaker: Lirazelf; Recorder: Lirazelf", "fcee007cc6011aaa9aff4e155ef6953e37b4ea5f"),
        Asset("mother", "mẹ", "/ˈmʌðə/", "2/21", "Naomi_Persephone_Amethyst_%28NaomiAmethyst%29", "Speaker: Naomi Persephone Amethyst; Recorder: NaomiAmethyst", "3e9cfd74053e4abf6eb4afaeb9004b55d5aa05e9"),
        Asset("father", "bố", "/ˈfɑːðə/", "a/a1", "Naomi_Persephone_Amethyst_%28NaomiAmethyst%29", "Speaker: Naomi Persephone Amethyst; Recorder: NaomiAmethyst", "dffd1d612a23f7dcdeed16ac449527ba5b7ff9be")
    ];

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

    private static PronunciationStarterAsset Asset(
        string word,
        string meaning,
        string ipa,
        string uploadPath,
        string speakerSlug,
        string attribution,
        string sourceSha1)
    {
        var fileName = $"LL-Q1860_%28eng%29-{speakerSlug}-{word}.wav";
        return new PronunciationStarterAsset(
            word,
            meaning,
            ipa,
            $"https://upload.wikimedia.org/wikipedia/commons/{uploadPath}/{fileName}",
            $"https://commons.wikimedia.org/wiki/File:{fileName}",
            attribution,
            License,
            LicenseUrl,
            sourceSha1);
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
    string SourceSha1);
