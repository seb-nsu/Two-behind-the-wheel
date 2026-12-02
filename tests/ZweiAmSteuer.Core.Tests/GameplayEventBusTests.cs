using ZweiAmSteuer.Core.Events;
using Xunit;

namespace ZweiAmSteuer.Core.Tests;

public class GameplayEventBusTests
{
    [Fact]
    public void Role_swap_reaches_subscribers_with_new_assignment()
    {
        var bus = new GameplayEventBus();
        (int driver, int gunner) received = default;
        bus.RoleSwapped += (d, g) => received = (d, g);

        bus.RaiseRoleSwapped(2, 1);

        Assert.Equal((2, 1), received);
    }

    [Fact]
    public void Raising_without_subscribers_does_not_throw()
    {
        var bus = new GameplayEventBus();
        bus.RaiseDriftStarted();
        bus.RaiseDeliveryCompleted(1);
    }
}
