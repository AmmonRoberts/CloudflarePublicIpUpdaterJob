using CloudflarePublicIpUpdaterJob.Clients;
using CloudflarePublicIpUpdaterJob.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CloudflarePublicIpUpdaterJob.Tests;

public partial class ScheduledTaskTests
{
	private sealed class TestScheduledTask(
		ILogger<ScheduledTask> logger,
		IOptions<JobSettings> settings,
		ICloudflareClient cloudflare,
		IPublicIpClient publicIp) : ScheduledTask(logger, settings, cloudflare, publicIp)
	{
		public Task RunAsync(CancellationToken cancellationToken) => ExecuteAsync(cancellationToken);
	}
}