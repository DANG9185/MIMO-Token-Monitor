using System.Threading;
using System.Threading.Tasks;
using TokenMonitor.Models;

namespace TokenMonitor.Services;

public interface IUsageProvider
{
    Task<UsageRecord?> GetUsageAsync(CancellationToken cancellationToken = default);
}
