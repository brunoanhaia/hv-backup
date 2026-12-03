using HyperVBackup.Services;

namespace HyperVBackup.Tests
{
    public class RcloneUploadServiceTests
    {
        [Fact]
        public void ParseRemotes_SplitsAndTrimsLines()
        {
            var remotes = RcloneUploadService.ParseRemotes("onedrive:\r\n\r\n gdrive: ");

            Assert.Equal(new[] { "onedrive:", "gdrive:" }, remotes);
        }

        [Fact]
        public void ParseRemotes_ReturnsEmptyList_ForEmptyOutput()
        {
            Assert.Empty(RcloneUploadService.ParseRemotes(string.Empty));
        }
    }
}
