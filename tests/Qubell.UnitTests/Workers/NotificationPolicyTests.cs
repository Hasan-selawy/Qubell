using Qubell.Application.Options;
using Shouldly;
using Xunit;

namespace Qubell.UnitTests.Workers;

public sealed class NotificationPolicyTests
{
    [Fact]
    public void Retry_backoff_matches_phase_4_plan()
    {
        NotificationPolicy.RetryDelay(1).ShouldBe(TimeSpan.FromSeconds(5));
        NotificationPolicy.RetryDelay(2).ShouldBe(TimeSpan.FromSeconds(15));
        NotificationPolicy.RetryDelay(3).ShouldBe(TimeSpan.FromSeconds(45));
        NotificationPolicy.RetryDelay(5).ShouldBe(TimeSpan.FromSeconds(45));
        NotificationPolicy.MaxAttempts.ShouldBe(5);
        NotificationPolicy.StaleAfter.ShouldBe(TimeSpan.FromMinutes(10));
    }
}
