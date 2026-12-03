using System.IO;
using HyperVBackup.Services;

namespace HyperVBackup.Tests
{
    public class ConfigServiceTests
    {
        [Fact]
        public void Constructor_BuildsExpectedPathsUnderProgramData()
        {
            var service = new ConfigService();
            string programData = Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData);
            string expectedFolder = Path.Join(programData, "Orih Tech", "HyperVBackup");

            Assert.Equal(expectedFolder, service.ConfigFolderPath);
            Assert.Equal(Path.Join(expectedFolder, "config.json"), service.ConfigFilePath);
            Assert.Equal(Path.Join(expectedFolder, "logs"), service.LogsFolderPath);
            Assert.Equal(Path.Join(expectedFolder, "backups"), service.DefaultBackupFolderPath);
        }
    }
}
