using CloudflarePublicIpUpdaterJob.Clients;
using CloudflarePublicIpUpdaterJob.Models;

namespace CloudflarePublicIpUpdaterJob.Tests;

public partial class ScheduledTaskTests
{
	private sealed class FakePublicIpClient : IPublicIpClient
	{
		public string? Address { get; set; }
		public Action? OnGet { get; set; }
		public bool Fail { get; set; }
		public int GetCalls { get; private set; }

		public Task<PublicIpInfo> GetPublicIpJson()
		{
			GetCalls++;
			OnGet?.Invoke();
			if (Fail)
			{
				return Task.FromException<PublicIpInfo>(new HttpRequestException("Request failed."));
			}

			return Task.FromResult(new PublicIpInfo { YourFuckingIPAddress = Address });
		}
	}
}