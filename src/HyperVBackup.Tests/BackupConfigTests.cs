using HyperVBackup.Models;

namespace HyperVBackup.Tests
{
    public class BackupConfigTests
    {
        [Fact]
        public void BackupDrive_Setter_PopulatesDestination_WhenDestinationIsEmpty()
        {
            var config = new BackupConfig();

            config.BackupDrive = "D:";

            Assert.Equal("D:", config.BackupDestination);
        }

        [Fact]
        public void BackupDrive_Setter_DoesNotOverwriteExistingDestination()
        {
            var config = new BackupConfig { BackupDestination = "E:\\Backups" };

            config.BackupDrive = "D:";

            Assert.Equal("E:\\Backups", config.BackupDestination);
        }

        [Fact]
        public void BackupDrive_Setter_IgnoresNullOrWhitespaceValue()
        {
            var config = new BackupConfig();

            config.BackupDrive = " ";

            Assert.Equal(string.Empty, config.BackupDestination);
        }

        [Fact]
        public void BackupDrive_Getter_AlwaysReturnsNull()
        {
            var config = new BackupConfig { BackupDestination = "E:\\Backups" };

            Assert.Null(config.BackupDrive);
        }

        [Fact]
        public void ToolDownloadUrls_HaveNonEmptyDefaults()
        {
            var config = new BackupConfig();

            Assert.False(string.IsNullOrWhiteSpace(config.RcloneZipUrl));
            Assert.False(string.IsNullOrWhiteSpace(config.RcloneSha256SumsUrl));
            Assert.False(string.IsNullOrWhiteSpace(config.SevenZipInstallerUrl));
        }

        [Fact]
        public void Defaults_AreSafeForFirstLaunch()
        {
            var config = new BackupConfig();

            Assert.Equal(string.Empty, config.BackupDestination);
            Assert.Empty(config.PredefinedVms);
            Assert.True(config.BackupAllIfEmpty);
        }
    }
}
