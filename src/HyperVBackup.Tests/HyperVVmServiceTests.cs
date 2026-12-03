using HyperVBackup.Services;

namespace HyperVBackup.Tests
{
    public class HyperVVmServiceTests
    {
        private static readonly string[] ExpectedNames = { "VM01", "VM02", "VM03" };

        [Fact]
        public void ParseVmNames_SplitsTrimsAndDropsEmptyLines()
        {
            var names = HyperVVmService.ParseVmNames("VM01\r\nVM02\n\n  VM03  \r");

            Assert.Equal(ExpectedNames, names);
        }

        [Fact]
        public void ParseVmNames_ReturnsEmptyList_ForEmptyOutput()
        {
            Assert.Empty(HyperVVmService.ParseVmNames(string.Empty));
        }
    }
}
