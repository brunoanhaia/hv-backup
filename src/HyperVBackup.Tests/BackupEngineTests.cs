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
    }
}
