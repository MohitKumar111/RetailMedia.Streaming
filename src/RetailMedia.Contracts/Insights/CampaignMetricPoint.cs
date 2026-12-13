namespace RetailMedia.Contracts.Insights;

/// <summary>A single (time-bucket, count) pair returned on every insights series.</summary>
/// <param name="BucketStart">Start of the bucket in UTC — currently 1 hour wide.</param>
/// <param name="Count">Event count within the bucket.</param>
public sealed record CampaignMetricPoint(DateTimeOffset BucketStart, long Count);
