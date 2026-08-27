using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WordSoul.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class NormalizePronunciationAudioModelData : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                UPDATE Vocabularies
                SET Pronunciation = CASE Word
                    WHEN N'cat' THEN N'/kæt/' WHEN N'dog' THEN N'/dɔɡ/'
                    WHEN N'sun' THEN N'/sʌn/' WHEN N'book' THEN N'/bʊk/'
                    WHEN N'pen' THEN N'/pɛn/' WHEN N'cup' THEN N'/kʌp/'
                    WHEN N'fish' THEN N'/fɪʃ/' WHEN N'bird' THEN N'/bɝd/'
                    WHEN N'tree' THEN N'/tri/' WHEN N'milk' THEN N'/mɪlk/'
                    WHEN N'hand' THEN N'/hænd/' WHEN N'red' THEN N'/rɛd/'
                    WHEN N'blue' THEN N'/blu/' WHEN N'house' THEN N'/haʊs/'
                    WHEN N'school' THEN N'/skul/' WHEN N'friend' THEN N'/frɛnd/'
                    WHEN N'happy' THEN N'/ˈhæpi/' WHEN N'water' THEN N'/ˈwɔtɚ/'
                    WHEN N'mother' THEN N'/ˈmʌðɚ/' WHEN N'father' THEN N'/ˈfɑðɚ/'
                    ELSE Pronunciation END
                WHERE IsCustom = 0 AND Word IN
                    (N'cat',N'dog',N'sun',N'book',N'pen',N'cup',N'fish',N'bird',N'tree',N'milk',
                     N'hand',N'red',N'blue',N'house',N'school',N'friend',N'happy',N'water',N'mother',N'father');

                UPDATE Vocabularies SET
                    PronunciationUrl = N'https://upload.wikimedia.org/wikipedia/commons/0/06/En-us-dog.ogg',
                    PronunciationAudioSourceUrl = N'https://commons.wikimedia.org/wiki/File:En-us-dog.ogg',
                    PronunciationAudioLicense = N'CC BY-SA 3.0',
                    PronunciationAudioLicenseUrl = N'https://creativecommons.org/licenses/by-sa/3.0/',
                    PronunciationAudioAttribution = N'Speaker/Recorder: Dvortygirl',
                    PronunciationAudioSourceSha1 = N'ad93d2d7d3233abe4749dc196f10bb4a1d128927'
                WHERE IsCustom = 0 AND Word = N'dog';

                UPDATE Vocabularies SET
                    PronunciationUrl = N'https://upload.wikimedia.org/wikipedia/commons/b/bd/En-us-water.ogg',
                    PronunciationAudioSourceUrl = N'https://commons.wikimedia.org/wiki/File:En-us-water.ogg',
                    PronunciationAudioLicense = N'CC BY-SA 3.0',
                    PronunciationAudioLicenseUrl = N'https://creativecommons.org/licenses/by-sa/3.0/',
                    PronunciationAudioAttribution = N'Speaker/Recorder: Dvortygirl',
                    PronunciationAudioSourceSha1 = N'3b17ab12ed367a8bd8e639d89650e43238983e34'
                WHERE IsCustom = 0 AND Word = N'water';
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                UPDATE Vocabularies
                SET Pronunciation = CASE Word
                    WHEN N'cat' THEN N'/kæt/' WHEN N'dog' THEN N'/dɒɡ/'
                    WHEN N'sun' THEN N'/sʌn/' WHEN N'book' THEN N'/bʊk/'
                    WHEN N'pen' THEN N'/pen/' WHEN N'cup' THEN N'/kʌp/'
                    WHEN N'fish' THEN N'/fɪʃ/' WHEN N'bird' THEN N'/bɜːd/'
                    WHEN N'tree' THEN N'/triː/' WHEN N'milk' THEN N'/mɪlk/'
                    WHEN N'hand' THEN N'/hænd/' WHEN N'red' THEN N'/red/'
                    WHEN N'blue' THEN N'/bluː/' WHEN N'house' THEN N'/haʊs/'
                    WHEN N'school' THEN N'/skuːl/' WHEN N'friend' THEN N'/frend/'
                    WHEN N'happy' THEN N'/ˈhæpi/' WHEN N'water' THEN N'/ˈwɔːtə/'
                    WHEN N'mother' THEN N'/ˈmʌðə/' WHEN N'father' THEN N'/ˈfɑːðə/'
                    ELSE Pronunciation END
                WHERE IsCustom = 0 AND Word IN
                    (N'cat',N'dog',N'sun',N'book',N'pen',N'cup',N'fish',N'bird',N'tree',N'milk',
                     N'hand',N'red',N'blue',N'house',N'school',N'friend',N'happy',N'water',N'mother',N'father');

                UPDATE Vocabularies SET
                    PronunciationUrl = N'https://upload.wikimedia.org/wikipedia/commons/b/bd/LL-Q1860_%28eng%29-Greenman-dog.wav',
                    PronunciationAudioSourceUrl = N'https://commons.wikimedia.org/wiki/File:LL-Q1860_%28eng%29-Greenman-dog.wav',
                    PronunciationAudioLicense = N'CC BY-SA 4.0',
                    PronunciationAudioLicenseUrl = N'https://creativecommons.org/licenses/by-sa/4.0/',
                    PronunciationAudioAttribution = N'Speaker: Greenman; Recorder: Greenman',
                    PronunciationAudioSourceSha1 = N'f3867c4e1d87c4f7613c96d19bb19828957bb5ca'
                WHERE IsCustom = 0 AND Word = N'dog';

                UPDATE Vocabularies SET
                    PronunciationUrl = N'https://upload.wikimedia.org/wikipedia/commons/5/5b/LL-Q1860_%28eng%29-Lirazelf-water.wav',
                    PronunciationAudioSourceUrl = N'https://commons.wikimedia.org/wiki/File:LL-Q1860_%28eng%29-Lirazelf-water.wav',
                    PronunciationAudioLicense = N'CC BY-SA 4.0',
                    PronunciationAudioLicenseUrl = N'https://creativecommons.org/licenses/by-sa/4.0/',
                    PronunciationAudioAttribution = N'Speaker: Lirazelf; Recorder: Lirazelf',
                    PronunciationAudioSourceSha1 = N'fcee007cc6011aaa9aff4e155ef6953e37b4ea5f'
                WHERE IsCustom = 0 AND Word = N'water';
                """);
        }
    }
}
