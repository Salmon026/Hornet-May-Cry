using CrestsEvolve.Core.Infrastructure;
using Xunit;

namespace CrestsEvolve.Core.Tests;

public sealed class ServiceContainerTests
{
    private interface IFakeService
    {
        string Name { get; }
    }

    private sealed class FakeService : IFakeService
    {
        public string Name { get; } = "fake";
    }

    [Fact]
    public void Register_Get_RoundTrip()
    {
        var container = new ServiceContainer();
        var service = new FakeService();

        container.Register<IFakeService>(service);

        Assert.Same(service, container.Get<IFakeService>());
    }

    [Fact]
    public void Register_DuplicateType_Throws()
    {
        var container = new ServiceContainer();
        container.Register<IFakeService>(new FakeService());

        Assert.Throws<InvalidOperationException>(() => container.Register<IFakeService>(new FakeService()));
    }

    [Fact]
    public void Register_Null_Throws()
    {
        var container = new ServiceContainer();

        Assert.Throws<ArgumentNullException>(() => container.Register<IFakeService>(null!));
    }

    [Fact]
    public void Get_MissingService_Throws()
    {
        var container = new ServiceContainer();

        var exception = Assert.Throws<InvalidOperationException>(() => container.Get<IFakeService>());
        Assert.Contains("IFakeService", exception.Message);
    }

    [Fact]
    public void TryGet_MissingService_ReturnsNull()
    {
        var container = new ServiceContainer();

        Assert.Null(container.TryGet<IFakeService>());
    }
}
