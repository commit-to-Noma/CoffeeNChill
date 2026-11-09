using CoffeeNChill.Gateway.Models;
using Xunit;

namespace CoffeeNChill.Tests;

public class OrderStatusesTests
{
    [Theory]
    [InlineData("Received", "Received")]
    [InlineData("preparing", "Preparing")]
    [InlineData(" READY ", "Ready")]
    [InlineData("Collected", "Collected")]
    public void TryNormalize_accepts_supported_statuses(
        string input,
        string expected)
    {
        var result = OrderStatuses.TryNormalize(input, out var normalized);

        Assert.True(result);
        Assert.Equal(expected, normalized);
    }

    [Fact]
    public void TryNormalize_rejects_unknown_status()
    {
        var result = OrderStatuses.TryNormalize("Flying", out var normalized);

        Assert.False(result);
        Assert.Equal(string.Empty, normalized);
    }
}
