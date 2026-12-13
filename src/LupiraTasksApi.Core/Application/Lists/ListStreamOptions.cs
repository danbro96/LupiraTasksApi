namespace LupiraTasksApi.Core.Application.Lists;

/// <summary>Configuration for live list streams (bound from the <c>ListStream</c> section).</summary>
public sealed class ListStreamOptions
{
    public const string SectionName = "ListStream";

    /// <summary>Under the 100 s idle cut of the BFF proxy and Cloudflare.</summary>
    public TimeSpan HeartbeatInterval { get; set; } = TimeSpan.FromSeconds(25);

    /// <summary>The client reconnects after this, presenting a fresh token.</summary>
    public TimeSpan MaxLifetime { get; set; } = TimeSpan.FromMinutes(15);
}
