using Qubell.Shared.Resources;
using Shouldly;
using Xunit;

namespace Qubell.UnitTests.Workers;

public sealed class PushTextLookupTests
{
    [Fact]
    public void Order_ready_body_uses_language_resources()
    {
        PushTextLookup.OrderReadyBody("en", 42).ShouldBe("Order #42 is ready");
        PushTextLookup.OrderReadyBody("ar", 42).ShouldBe("الطلب #42 جاهز");
    }
}
