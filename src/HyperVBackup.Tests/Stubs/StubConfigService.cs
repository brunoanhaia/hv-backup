using HyperVBackup.Models;
using HyperVBackup.Services;

namespace HyperVBackup.Tests
{
    internal sealed class StubConfigService : IConfigService
    {
        private readonly BackupConfig _config;

        public StubConfigService(BackupConfig config)
        {
            _config = config;
        }

        public bool LoadConfigCalled { get; private set; }

        public string ConfigFolderPath => "stub-config-folder";

        public string ConfigFilePath => "stub-config.json";

        public string LogsFolderPath => "stub-logs";

        public string DefaultBackupFolderPath => "stub-backups";

        public BackupConfig LoadConfig()
        {
            LoadConfigCalled = true;
            return _config;
        }

        public void SaveConfig(BackupConfig config)
        {
        }
    }
}
