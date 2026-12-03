using HyperVBackup.Services;

namespace HyperVBackup.Tests
{
    public class PinnedToolChecksumsTests
    {
        [Fact]
        public void RcloneSha256_MatchesPinnedOfficialValue()
        {
            Assert.Equal(
                "203581f0a7baeae873f2347483a798c79e2eaf5c384a4e9d866aa374f1c89ac0",
                PinnedToolChecksums.RcloneSha256);
        }

        [Fact]
        public void SevenZipSha256_MatchesPinnedOfficialValue()
        {
            Assert.Equal(
                "6745fa76dc2ea031596d8678f6f6b99c3c1b435b4164a63485adbbc7b8d82ef0",
                PinnedToolChecksums.SevenZipSha256);
        }

        [Theory]
        [InlineData(PinnedToolChecksums.RcloneSha256)]
        [InlineData(PinnedToolChecksums.SevenZipSha256)]
        public void Checksums_AreValidSha256HexStrings(string checksum)
        {
            Assert.Equal(64, checksum.Length);
            Assert.Matches("^[0-9a-f]{64}$", checksum);
        }

        [Fact]
        public void RcloneSha256SumsUrl_IsPinnedToTheOfficialRcloneDownloadsHost()
        {
            Assert.StartsWith("https://downloads.rclone.org/", PinnedToolChecksums.RcloneSha256SumsUrl);
            Assert.EndsWith("/SHA256SUMS", PinnedToolChecksums.RcloneSha256SumsUrl);
        }
    }
}
