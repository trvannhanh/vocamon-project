using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WordSoul.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class SeedLicensedPronunciationStarterAssets : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "PronunciationAudioAttribution",
                table: "Vocabularies",
                type: "nvarchar(300)",
                maxLength: 300,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PronunciationAudioLicense",
                table: "Vocabularies",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PronunciationAudioLicenseUrl",
                table: "Vocabularies",
                type: "nvarchar(300)",
                maxLength: 300,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PronunciationAudioSourceSha1",
                table: "Vocabularies",
                type: "nvarchar(40)",
                maxLength: 40,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PronunciationAudioSourceUrl",
                table: "Vocabularies",
                type: "nvarchar(600)",
                maxLength: 600,
                nullable: true);

            migrationBuilder.Sql("""
                DECLARE @Starter TABLE
                (
                    Word nvarchar(450) NOT NULL,
                    Meaning nvarchar(100) NOT NULL,
                    Ipa nvarchar(50) NOT NULL,
                    MediaUrl nvarchar(600) NOT NULL,
                    SourceUrl nvarchar(600) NOT NULL,
                    Attribution nvarchar(300) NOT NULL,
                    SourceSha1 nvarchar(40) NOT NULL
                );

                INSERT INTO @Starter (Word, Meaning, Ipa, MediaUrl, SourceUrl, Attribution, SourceSha1) VALUES
                (N'cat', N'con mèo', N'/kæt/', N'https://upload.wikimedia.org/wikipedia/commons/8/82/LL-Q1860_%28eng%29-Naomi_Persephone_Amethyst_%28NaomiAmethyst%29-cat.wav', N'https://commons.wikimedia.org/wiki/File:LL-Q1860_%28eng%29-Naomi_Persephone_Amethyst_%28NaomiAmethyst%29-cat.wav', N'Speaker: Naomi Persephone Amethyst; Recorder: NaomiAmethyst', N'0269db663f8546b074ccdcb8c652f5c2b35cc261'),
                (N'dog', N'con chó', N'/dɒɡ/', N'https://upload.wikimedia.org/wikipedia/commons/b/bd/LL-Q1860_%28eng%29-Greenman-dog.wav', N'https://commons.wikimedia.org/wiki/File:LL-Q1860_%28eng%29-Greenman-dog.wav', N'Speaker: Greenman; Recorder: Greenman', N'f3867c4e1d87c4f7613c96d19bb19828957bb5ca'),
                (N'sun', N'mặt trời', N'/sʌn/', N'https://upload.wikimedia.org/wikipedia/commons/3/36/LL-Q1860_%28eng%29-Naomi_Persephone_Amethyst_%28NaomiAmethyst%29-sun.wav', N'https://commons.wikimedia.org/wiki/File:LL-Q1860_%28eng%29-Naomi_Persephone_Amethyst_%28NaomiAmethyst%29-sun.wav', N'Speaker: Naomi Persephone Amethyst; Recorder: NaomiAmethyst', N'243069dbb5cf14f91f7fe7a7c880887a1e1f57d0'),
                (N'book', N'quyển sách', N'/bʊk/', N'https://upload.wikimedia.org/wikipedia/commons/8/85/LL-Q1860_%28eng%29-Naomi_Persephone_Amethyst_%28NaomiAmethyst%29-book.wav', N'https://commons.wikimedia.org/wiki/File:LL-Q1860_%28eng%29-Naomi_Persephone_Amethyst_%28NaomiAmethyst%29-book.wav', N'Speaker: Naomi Persephone Amethyst; Recorder: NaomiAmethyst', N'954fcc7d4fc1eb591e7a3edf04ca8f7c84d78158'),
                (N'pen', N'bút', N'/pen/', N'https://upload.wikimedia.org/wikipedia/commons/c/c2/LL-Q1860_%28eng%29-Naomi_Persephone_Amethyst_%28NaomiAmethyst%29-pen.wav', N'https://commons.wikimedia.org/wiki/File:LL-Q1860_%28eng%29-Naomi_Persephone_Amethyst_%28NaomiAmethyst%29-pen.wav', N'Speaker: Naomi Persephone Amethyst; Recorder: NaomiAmethyst', N'319930134b40e2fd54d9e2167b6e54c91925838b'),
                (N'cup', N'cái cốc', N'/kʌp/', N'https://upload.wikimedia.org/wikipedia/commons/0/05/LL-Q1860_%28eng%29-Naomi_Persephone_Amethyst_%28NaomiAmethyst%29-cup.wav', N'https://commons.wikimedia.org/wiki/File:LL-Q1860_%28eng%29-Naomi_Persephone_Amethyst_%28NaomiAmethyst%29-cup.wav', N'Speaker: Naomi Persephone Amethyst; Recorder: NaomiAmethyst', N'9d86be249fe486582ce7aef6694c1bc84483daea'),
                (N'fish', N'con cá', N'/fɪʃ/', N'https://upload.wikimedia.org/wikipedia/commons/9/9c/LL-Q1860_%28eng%29-Naomi_Persephone_Amethyst_%28NaomiAmethyst%29-fish.wav', N'https://commons.wikimedia.org/wiki/File:LL-Q1860_%28eng%29-Naomi_Persephone_Amethyst_%28NaomiAmethyst%29-fish.wav', N'Speaker: Naomi Persephone Amethyst; Recorder: NaomiAmethyst', N'4b484813dca320222e7c34be114d393440a766b2'),
                (N'bird', N'con chim', N'/bɜːd/', N'https://upload.wikimedia.org/wikipedia/commons/5/51/LL-Q1860_%28eng%29-Naomi_Persephone_Amethyst_%28NaomiAmethyst%29-bird.wav', N'https://commons.wikimedia.org/wiki/File:LL-Q1860_%28eng%29-Naomi_Persephone_Amethyst_%28NaomiAmethyst%29-bird.wav', N'Speaker: Naomi Persephone Amethyst; Recorder: NaomiAmethyst', N'258328d1d421e26ceac1c11d6ad50d57a1a281b5'),
                (N'tree', N'cái cây', N'/triː/', N'https://upload.wikimedia.org/wikipedia/commons/5/54/LL-Q1860_%28eng%29-Naomi_Persephone_Amethyst_%28NaomiAmethyst%29-tree.wav', N'https://commons.wikimedia.org/wiki/File:LL-Q1860_%28eng%29-Naomi_Persephone_Amethyst_%28NaomiAmethyst%29-tree.wav', N'Speaker: Naomi Persephone Amethyst; Recorder: NaomiAmethyst', N'3fcef3dffabb4e4c2601bea313c51d9ba68171e9'),
                (N'milk', N'sữa', N'/mɪlk/', N'https://upload.wikimedia.org/wikipedia/commons/5/5a/LL-Q1860_%28eng%29-Naomi_Persephone_Amethyst_%28NaomiAmethyst%29-milk.wav', N'https://commons.wikimedia.org/wiki/File:LL-Q1860_%28eng%29-Naomi_Persephone_Amethyst_%28NaomiAmethyst%29-milk.wav', N'Speaker: Naomi Persephone Amethyst; Recorder: NaomiAmethyst', N'432f7cd0b630f4cd31413d0bd6c629d2d0c2b805'),
                (N'hand', N'bàn tay', N'/hænd/', N'https://upload.wikimedia.org/wikipedia/commons/7/7b/LL-Q1860_%28eng%29-Naomi_Persephone_Amethyst_%28NaomiAmethyst%29-hand.wav', N'https://commons.wikimedia.org/wiki/File:LL-Q1860_%28eng%29-Naomi_Persephone_Amethyst_%28NaomiAmethyst%29-hand.wav', N'Speaker: Naomi Persephone Amethyst; Recorder: NaomiAmethyst', N'e32fbbd0f984f4ee79ef41853907ed44688e59cf'),
                (N'red', N'màu đỏ', N'/red/', N'https://upload.wikimedia.org/wikipedia/commons/6/61/LL-Q1860_%28eng%29-Naomi_Persephone_Amethyst_%28NaomiAmethyst%29-red.wav', N'https://commons.wikimedia.org/wiki/File:LL-Q1860_%28eng%29-Naomi_Persephone_Amethyst_%28NaomiAmethyst%29-red.wav', N'Speaker: Naomi Persephone Amethyst; Recorder: NaomiAmethyst', N'b442ca69ecc97c08e9face7fee5d6e13d0cfaa5c'),
                (N'blue', N'màu xanh dương', N'/bluː/', N'https://upload.wikimedia.org/wikipedia/commons/8/8a/LL-Q1860_%28eng%29-Naomi_Persephone_Amethyst_%28NaomiAmethyst%29-blue.wav', N'https://commons.wikimedia.org/wiki/File:LL-Q1860_%28eng%29-Naomi_Persephone_Amethyst_%28NaomiAmethyst%29-blue.wav', N'Speaker: Naomi Persephone Amethyst; Recorder: NaomiAmethyst', N'4bb22c33d91abe61179a4e5652f0bf13a7e7e6df'),
                (N'house', N'ngôi nhà', N'/haʊs/', N'https://upload.wikimedia.org/wikipedia/commons/8/8a/LL-Q1860_%28eng%29-Naomi_Persephone_Amethyst_%28NaomiAmethyst%29-house.wav', N'https://commons.wikimedia.org/wiki/File:LL-Q1860_%28eng%29-Naomi_Persephone_Amethyst_%28NaomiAmethyst%29-house.wav', N'Speaker: Naomi Persephone Amethyst; Recorder: NaomiAmethyst', N'8f5ae4d007d60f368feb5f778f84b08fb00193dc'),
                (N'school', N'trường học', N'/skuːl/', N'https://upload.wikimedia.org/wikipedia/commons/4/48/LL-Q1860_%28eng%29-Naomi_Persephone_Amethyst_%28NaomiAmethyst%29-school.wav', N'https://commons.wikimedia.org/wiki/File:LL-Q1860_%28eng%29-Naomi_Persephone_Amethyst_%28NaomiAmethyst%29-school.wav', N'Speaker: Naomi Persephone Amethyst; Recorder: NaomiAmethyst', N'f547d8e0209c100a424a1e90060665857108c68d'),
                (N'friend', N'người bạn', N'/frend/', N'https://upload.wikimedia.org/wikipedia/commons/c/c0/LL-Q1860_%28eng%29-Naomi_Persephone_Amethyst_%28NaomiAmethyst%29-friend.wav', N'https://commons.wikimedia.org/wiki/File:LL-Q1860_%28eng%29-Naomi_Persephone_Amethyst_%28NaomiAmethyst%29-friend.wav', N'Speaker: Naomi Persephone Amethyst; Recorder: NaomiAmethyst', N'30b32d8ade37923c182d1b30877ba52848505f9d'),
                (N'happy', N'vui vẻ', N'/ˈhæpi/', N'https://upload.wikimedia.org/wikipedia/commons/c/c8/LL-Q1860_%28eng%29-Naomi_Persephone_Amethyst_%28NaomiAmethyst%29-happy.wav', N'https://commons.wikimedia.org/wiki/File:LL-Q1860_%28eng%29-Naomi_Persephone_Amethyst_%28NaomiAmethyst%29-happy.wav', N'Speaker: Naomi Persephone Amethyst; Recorder: NaomiAmethyst', N'636d9e545a39256bb5350f4c8648b7aa2e933d66'),
                (N'water', N'nước', N'/ˈwɔːtə/', N'https://upload.wikimedia.org/wikipedia/commons/5/5b/LL-Q1860_%28eng%29-Lirazelf-water.wav', N'https://commons.wikimedia.org/wiki/File:LL-Q1860_%28eng%29-Lirazelf-water.wav', N'Speaker: Lirazelf; Recorder: Lirazelf', N'fcee007cc6011aaa9aff4e155ef6953e37b4ea5f'),
                (N'mother', N'mẹ', N'/ˈmʌðə/', N'https://upload.wikimedia.org/wikipedia/commons/2/21/LL-Q1860_%28eng%29-Naomi_Persephone_Amethyst_%28NaomiAmethyst%29-mother.wav', N'https://commons.wikimedia.org/wiki/File:LL-Q1860_%28eng%29-Naomi_Persephone_Amethyst_%28NaomiAmethyst%29-mother.wav', N'Speaker: Naomi Persephone Amethyst; Recorder: NaomiAmethyst', N'3e9cfd74053e4abf6eb4afaeb9004b55d5aa05e9'),
                (N'father', N'bố', N'/ˈfɑːðə/', N'https://upload.wikimedia.org/wikipedia/commons/a/a1/LL-Q1860_%28eng%29-Naomi_Persephone_Amethyst_%28NaomiAmethyst%29-father.wav', N'https://commons.wikimedia.org/wiki/File:LL-Q1860_%28eng%29-Naomi_Persephone_Amethyst_%28NaomiAmethyst%29-father.wav', N'Speaker: Naomi Persephone Amethyst; Recorder: NaomiAmethyst', N'dffd1d612a23f7dcdeed16ac449527ba5b7ff9be');

                UPDATE vocabulary
                SET Meaning = COALESCE(NULLIF(vocabulary.Meaning, N''), starter.Meaning),
                    Pronunciation = starter.Ipa,
                    CEFRLevel = 0,
                    PronunciationUrl = starter.MediaUrl,
                    PublicationStatus = 1,
                    PronunciationAudioRightsCleared = 1,
                    PronunciationAudioSourceUrl = starter.SourceUrl,
                    PronunciationAudioLicense = N'CC BY-SA 4.0',
                    PronunciationAudioLicenseUrl = N'https://creativecommons.org/licenses/by-sa/4.0/',
                    PronunciationAudioAttribution = starter.Attribution,
                    PronunciationAudioSourceSha1 = starter.SourceSha1
                FROM Vocabularies vocabulary
                INNER JOIN @Starter starter ON LOWER(LTRIM(RTRIM(vocabulary.Word))) = starter.Word
                WHERE vocabulary.IsCustom = 0;

                INSERT INTO Vocabularies
                    (Word, Meaning, Pronunciation, CEFRLevel, PronunciationUrl, PublicationStatus,
                     PronunciationAudioRightsCleared, PronunciationAudioSourceUrl, PronunciationAudioLicense,
                     PronunciationAudioLicenseUrl, PronunciationAudioAttribution, PronunciationAudioSourceSha1, IsCustom)
                SELECT starter.Word, starter.Meaning, starter.Ipa, 0, starter.MediaUrl, 1,
                       1, starter.SourceUrl, N'CC BY-SA 4.0', N'https://creativecommons.org/licenses/by-sa/4.0/',
                       starter.Attribution, starter.SourceSha1, 0
                FROM @Starter starter
                WHERE NOT EXISTS
                (
                    SELECT 1 FROM Vocabularies vocabulary
                    WHERE vocabulary.IsCustom = 0 AND LOWER(LTRIM(RTRIM(vocabulary.Word))) = starter.Word
                );
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                UPDATE Vocabularies
                SET PronunciationAudioRightsCleared = 0,
                    PublicationStatus = 0,
                    PronunciationUrl = NULL
                WHERE PronunciationAudioSourceSha1 IN
                (
                    N'0269db663f8546b074ccdcb8c652f5c2b35cc261', N'f3867c4e1d87c4f7613c96d19bb19828957bb5ca',
                    N'243069dbb5cf14f91f7fe7a7c880887a1e1f57d0', N'954fcc7d4fc1eb591e7a3edf04ca8f7c84d78158',
                    N'319930134b40e2fd54d9e2167b6e54c91925838b', N'9d86be249fe486582ce7aef6694c1bc84483daea',
                    N'4b484813dca320222e7c34be114d393440a766b2', N'258328d1d421e26ceac1c11d6ad50d57a1a281b5',
                    N'3fcef3dffabb4e4c2601bea313c51d9ba68171e9', N'432f7cd0b630f4cd31413d0bd6c629d2d0c2b805',
                    N'e32fbbd0f984f4ee79ef41853907ed44688e59cf', N'b442ca69ecc97c08e9face7fee5d6e13d0cfaa5c',
                    N'4bb22c33d91abe61179a4e5652f0bf13a7e7e6df', N'8f5ae4d007d60f368feb5f778f84b08fb00193dc',
                    N'f547d8e0209c100a424a1e90060665857108c68d', N'30b32d8ade37923c182d1b30877ba52848505f9d',
                    N'636d9e545a39256bb5350f4c8648b7aa2e933d66', N'fcee007cc6011aaa9aff4e155ef6953e37b4ea5f',
                    N'3e9cfd74053e4abf6eb4afaeb9004b55d5aa05e9', N'dffd1d612a23f7dcdeed16ac449527ba5b7ff9be'
                );
                """);

            migrationBuilder.DropColumn(
                name: "PronunciationAudioAttribution",
                table: "Vocabularies");

            migrationBuilder.DropColumn(
                name: "PronunciationAudioLicense",
                table: "Vocabularies");

            migrationBuilder.DropColumn(
                name: "PronunciationAudioLicenseUrl",
                table: "Vocabularies");

            migrationBuilder.DropColumn(
                name: "PronunciationAudioSourceSha1",
                table: "Vocabularies");

            migrationBuilder.DropColumn(
                name: "PronunciationAudioSourceUrl",
                table: "Vocabularies");
        }
    }
}
