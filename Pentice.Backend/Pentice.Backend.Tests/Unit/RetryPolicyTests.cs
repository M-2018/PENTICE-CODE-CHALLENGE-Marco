using FluentAssertions;
using Pentice.Backend.Infrastructure;

namespace Pentice.Backend.Tests.Unit;

public class RetryPolicyTests
{
    [Fact]
    public void GetDelay_ShouldGrowExponentially()
    {
        var policy = new ExponentialRetryPolicy();
        var d1 = policy.GetDelay(1).TotalMilliseconds;
        var d3 = policy.GetDelay(3).TotalMilliseconds;

        d3.Should().BeGreaterThan(d1);
    }

    [Fact]
    public void GetDelay_ShouldCapAt60Seconds()
    {
        var policy = new ExponentialRetryPolicy();
        for (int i = 1; i <= 20; i++)
        {
            // 60s techo base + 20% de jitter máximo = 72s
            policy.GetDelay(i).TotalSeconds.Should().BeLessThanOrEqualTo(72.001);
        }
    }
}