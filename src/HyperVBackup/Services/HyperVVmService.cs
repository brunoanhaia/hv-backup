using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace HyperVBackup.Services
{
    public interface IVmService
    {
        Task<List<string>> GetAllVirtualMachinesAsync(CancellationToken cancellationToken = default);
        Task<bool> ExportVmAsync(string vmName, string destinationPath, Action<string>? logCallback = null, Action<string>? errorCallback = null, CancellationToken cancellationToken = default);
    }

    public class HyperVVmService : IVmService
    {
        private static readonly string[] LineSeparators = { "\r\n", "\r", "\n" };

        public async Task<List<string>> GetAllVirtualMachinesAsync(CancellationToken cancellationToken = default)
        {
            // Run powershell to fetch VM names
            string script = "Get-VM | Select-Object -ExpandProperty Name";
            var result = await ProcessRunner.RunAsync(
                "powershell.exe",
                $"-NoProfile -NonInteractive -ExecutionPolicy Bypass -Command \"{script}\"",
                cancellationToken: cancellationToken
            );

            if (!result.Success && !string.IsNullOrWhiteSpace(result.StandardError))
            {
                throw new InvalidOperationException($"Error retrieving Hyper-V virtual machines: {result.StandardError}");
            }

            return ParseVmNames(result.StandardOutput);
        }

        internal static List<string> ParseVmNames(string output)
        {
            return output
                .Split(LineSeparators, StringSplitOptions.RemoveEmptyEntries)
                .Select(s => s.Trim())
                .Where(s => !string.IsNullOrWhiteSpace(s))
                .ToList();
        }

        public async Task<bool> ExportVmAsync(
            string vmName,
            string destinationPath,
            Action<string>? logCallback = null,
            Action<string>? errorCallback = null,
            CancellationToken cancellationToken = default)
        {
            // Escape single quotes for PowerShell
            string safeVmName = vmName.Replace("'", "''");
            string safePath = destinationPath.Replace("'", "''");

            string script = $"Export-VM -Name '{safeVmName}' -Path '{safePath}' -ErrorAction Stop";
            var result = await ProcessRunner.RunAsync(
                "powershell.exe",
                $"-NoProfile -NonInteractive -ExecutionPolicy Bypass -Command \"{script}\"",
                onOutputLine: logCallback,
                onErrorLine: errorCallback,
                cancellationToken: cancellationToken
            );

            return result.Success;
        }
    }
}
