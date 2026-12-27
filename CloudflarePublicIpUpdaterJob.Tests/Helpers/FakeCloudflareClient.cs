using CloudflarePublicIpUpdaterJob.Clients;
using CloudflarePublicIpUpdaterJob.Models.Cloudflare;

namespace CloudflarePublicIpUpdaterJob.Tests;

public partial class ScheduledTaskTests
{
	private sealed class FakeCloudflareClient : ICloudflareClient
	{
		public List<DnsRecordResult> Records { get; set; } = [];
		public List<(string ZoneId, string RecordId, UpdateDnsRecordRequest Request)> Updates { get; } = [];
		public bool FailFirstGet { get; set; }
		public int GetCalls { get; private set; }
		public string? ZoneId { get; private set; }

		public Task<DnsRecordListResponse> GetADnsRecordsAsync(string zoneId)
		{
			ZoneId = zoneId;
			GetCalls++;
			if (FailFirstGet && GetCalls == 1)
			{
				return Task.FromException<DnsRecordListResponse>(new HttpRequestException("Request failed."));
			}

			return Task.FromResult(new DnsRecordListResponse { Result = Records });
		}

		public Task<DnsRecordPatchResponse> UpdateADnsRecordsAsync(
			string zoneId, string dnsRecordId, UpdateDnsRecordRequest updateDnsRecordRequest)
		{
			Updates.Add((zoneId, dnsRecordId, updateDnsRecordRequest));
			return Task.FromResult(new DnsRecordPatchResponse());
		}
	}
}