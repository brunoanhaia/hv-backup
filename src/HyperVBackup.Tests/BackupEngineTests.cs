using HyperVBackup.Services;

namespace HyperVBackup.Tests
{
    public class BackupEngineTests
    {
        [Fact]
        public void ResolveTargetVms_PrefersSelectedVmsOverPredefinedVms()
        {
            var selected = new List<string> { "VM-Selected" };
            var predefined = new List<string> { "VM-Predefined" };

            List<string> result = BackupEngine.ResolveTargetVms(selected, predefined);

            Assert.Same(selected, result);
        }

        [Fact]
        public void ResolveTargetVms_UsesPredefinedVms_WhenSelectedVmsIsEmpty()
        {
            var predefined = new List<string> { "VM-Predefined" };

            List<string> result = BackupEngine.ResolveTargetVms(new List<string>(), predefined);

            Assert.Same(predefined, result);
        }

        [Fact]
        public void ResolveTargetVms_UsesPredefinedVms_WhenSelectedVmsIsNull()
        {
            var predefined = new List<string> { "VM-Predefined" };

            List<string> result = BackupEngine.ResolveTargetVms(null, predefined);

            Assert.Same(predefined, result);
        }

        [Fact]
        public void ResolveTargetVms_ReturnsEmptyList_WhenBothAreNull()
        {
            List<string> result = BackupEngine.ResolveTargetVms(null, null);

            Assert.Empty(result);
        }

        [Fact]
        public void ResolveTargetVms_ReturnsEmptyList_WhenBothAreEmpty()
        {
            List<string> result = BackupEngine.ResolveTargetVms(new List<string>(), new List<string>());

            Assert.Empty(result);
        }

        [Theory]
        [InlineData("VM01")]
        [InlineData("Minha VM (1)")]
        [InlineData("vm-with_underscore.dots")]
        public void IsSafeVmName_ReturnsTrue_ForValidNames(string name)
        {
            Assert.True(BackupEngine.IsSafeVmName(name));
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData(".")]
        [InlineData("..")]
        [InlineData("C:\\Windows")]
        [InlineData("..\\evil")]
        [InlineData("vm/sub")]
        [InlineData("a:b")]
        [InlineData("vm*name")]
        public void IsSafeVmName_ReturnsFalse_ForUnsafeNames(string name)
        {
            Assert.False(BackupEngine.IsSafeVmName(name));
        }

        [Fact]
        public void IsContainedInDirectory_ReturnsTrue_ForNestedPath()
        {
            Assert.True(BackupEngine.IsContainedInDirectory(
                Path.Join("C:\\backup", "temp", "VM01"),
                Path.Join("C:\\backup", "temp")));
        }

        [Fact]
        public void IsContainedInDirectory_ReturnsFalse_ForTraversal()
        {
            Assert.False(BackupEngine.IsContainedInDirectory(
                "C:\\backup\\temp\\..\\evil",
                "C:\\backup\\temp"));
        }

        [Fact]
        public void IsContainedInDirectory_ReturnsFalse_ForSiblingRoot()
        {
            Assert.False(BackupEngine.IsContainedInDirectory(
                "C:\\backup\\other",
                "C:\\backup\\temp"));
        }

        [Fact]
        public void IsContainedInDirectory_IsCaseInsensitive()
        {
            Assert.True(BackupEngine.IsContainedInDirectory(
                "c:\\BACKUP\\temp\\vm",
                "C:\\backup\\temp"));
        }

        [Theory]
        [InlineData("F:", "F:\\backup")]
        [InlineData("F:\\", "F:\\backup")]
        [InlineData("E:\\Backups", "E:\\Backups")]
        public void NormalizeBackupRoot_AppendsBackupFolderForDriveRoots(string destination, string expected)
        {
            Assert.Equal(expected, BackupEngine.NormalizeBackupRoot(destination));
        }

        [Fact]
        public void GetBackupRoots_BuildsDateScopedPaths()
        {
            var (tempRoot, compressedRoot) = BackupEngine.GetBackupRoots("C:\\backup", "2026-12-03");

            Assert.Equal(Path.Join("C:\\backup", "temp", "2026-12-03"), tempRoot);
            Assert.Equal(Path.Join("C:\\backup", "compressed"), compressedRoot);
        }

        [Fact]
        public void GetLogFilePath_AppendsDateBasedFileName()
        {
            Assert.Equal(
                Path.Join("C:\\logs", "2026-12-03.log"),
                BackupEngine.GetLogFilePath("C:\\logs", "2026-12-03"));
        }

        [Fact]
        public void TryGetVmPaths_ReturnsTrue_AndContainedPaths_ForValidVm()
        {
            bool ok = BackupEngine.TryGetVmPaths(
                "C:\\backup\\temp\\2026-12-03",
                "C:\\backup\\compressed",
                "VM01",
                "2026-12-03",
                out string exportPath,
                out string outputFile);

            Assert.True(ok);
            Assert.Equal(Path.Join("C:\\backup\\temp\\2026-12-03", "VM01"), exportPath);
            Assert.Equal(Path.Join("C:\\backup\\compressed", "VM01", "VM01-2026-12-03"), outputFile);
        }

        [Theory]
        [InlineData("C:\\Windows")]
        [InlineData("..\\evil")]
        [InlineData("vm/sub")]
        [InlineData("a:b")]
        [InlineData("vm*name")]
        public void TryGetVmPaths_ReturnsFalse_AndEmptyPaths_ForUnsafeVm(string vmName)
        {
            bool ok = BackupEngine.TryGetVmPaths(
                "C:\\backup\\temp",
                "C:\\backup\\compressed",
                vmName,
                "2026-12-03",
                out string exportPath,
                out string outputFile);

            Assert.False(ok);
            Assert.Equal(string.Empty, exportPath);
            Assert.Equal(string.Empty, outputFile);
        }
    }
}
