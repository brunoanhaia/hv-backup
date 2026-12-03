using HyperVBackup.Services;

namespace HyperVBackup.Tests
{
    public class HyperVVmServiceTests
    {
        [Fact]
        public void ParseVmNames_SplitsTrimsAndDropsEmptyLines()
        {
            var names = HyperVVmService.ParseVmNames("VM01\r\nVM02\n\n  VM03  \r");

            Assert.Equal(new[] { "VM01", "VM02", "VM03" }, names);
        }

        [Fact]
        public void ParseVmNames_ReturnsEmptyList_ForEmptyOutput()
        {
            Assert.Empty(HyperVVmService.ParseVmNames(string.Empty));
        }
    }
}
