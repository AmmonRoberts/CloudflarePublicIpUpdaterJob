using CloudflarePublicIpUpdaterJob.Configuration;
using CloudflarePublicIpUpdaterJob.Models.Cloudflare;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace CloudflarePublicIpUpdaterJob.Tests;

public partial class ScheduledTaskTests
{
	[Fact]
	public async Task InitialCheck_UpdatesOnlyOutdatedIpv4Records()
	{
		var cloudflare = new FakeCloudflareClient
		{
			Records =
			[
				new() { Id = "outdated-1", Content = "192.0.2.1" },
				new() { Id = "current", Content = "198.51.100.2" },
				new() { Id = "not-an-ip", Content = "example.com" },
				new() { Id = "outdated-2", Content = "192.0.2.2" },
			],
		};
		var publicIp = new FakePublicIpClient { Address = "198.51.100.2" };
		using var cancellation = new CancellationTokenSource();
		cancellation.Cancel();
		var service = CreateService(cloudflare, publicIp);

		await service.RunAsync(cancellation.Token);

		Assert.Equal(1, cloudflare.GetCalls);
		Assert.Equal(1, publicIp.GetCalls);
		Assert.Equal(new[] { "outdated-1", "outdated-2" }, cloudflare.Updates.Select(update => update.RecordId));
		Assert.All(cloudflare.Updates, update =>
		{
			Assert.Equal(cloudflare.ZoneId, update.ZoneId);
			Assert.Equal("198.51.100.2", update.Request.Content);
		});
	}

	[Theory]
	[InlineData(false)]
	[InlineData(true)]
	public async Task InitialCheck_DoesNotUpdateWhenRecordsAreCurrentOrEmpty(bool includeCurrentRecord)
	{
		var cloudflare = new FakeCloudflareClient();
		if (includeCurrentRecord)
		{
			cloudflare.Records.Add(new DnsRecordResult { Id = "current", Content = "198.51.100.2" });
		}

		var publicIp = new FakePublicIpClient { Address = "198.51.100.2" };
		using var cancellation = new CancellationTokenSource();
		cancellation.Cancel();
		var service = CreateService(cloudflare, publicIp);

		await service.RunAsync(cancellation.Token);

		Assert.Equal(1, publicIp.GetCalls);
		Assert.Empty(cloudflare.Updates);
	}

	[Fact]
	public async Task FailedPublicIpLookup_IsLoggedWithoutUpdatingRecords()
	{
		var cloudflare = new FakeCloudflareClient
		{
			Records = [new() { Id = "outdated", Content = "192.0.2.1" }],
		};
		var publicIp = new FakePublicIpClient { Fail = true };
		var logger = new RecordingLogger();
		using var cancellation = new CancellationTokenSource();
		cancellation.Cancel();
		var service = CreateService(cloudflare, publicIp, logger);

		await service.RunAsync(cancellation.Token);

		Assert.Equal(1, publicIp.GetCalls);
		Assert.Empty(cloudflare.Updates);
		Assert.Contains(logger.Entries, entry =>
			entry.Level == LogLevel.Error && entry.Exception is HttpRequestException);
	}

	[Fact]
	public async Task FailedCheck_IsLoggedAndRetriedOnNextTick()
	{
		using var cancellation = new CancellationTokenSource(TimeSpan.FromSeconds(15));
		var cloudflare = new FakeCloudflareClient { FailFirstGet = true };
		var publicIp = new FakePublicIpClient
		{
			Address = "198.51.100.2",
			OnGet = cancellation.Cancel,
		};
		var logger = new RecordingLogger();
		var service = CreateService(cloudflare, publicIp, logger, intervalSeconds: 1);

		await service.RunAsync(cancellation.Token);

		Assert.Equal(2, cloudflare.GetCalls);
		Assert.Equal(1, publicIp.GetCalls);
		Assert.Contains(logger.Entries, entry =>
			entry.Level == LogLevel.Error && entry.Exception is HttpRequestException);
	}

	private static TestScheduledTask CreateService(
		FakeCloudflareClient cloudflare,
		FakePublicIpClient publicIp,
		ILogger<ScheduledTask>? logger = null,
		long intervalSeconds = 3600)
	{
		return new TestScheduledTask(
			logger ?? NullLogger<ScheduledTask>.Instance,
			Options.Create(new JobSettings { TimerScheduleSeconds = intervalSeconds }),
			cloudflare,
			publicIp);
	}
}