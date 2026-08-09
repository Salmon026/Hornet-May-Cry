using BepInEx.Logging;
using CrestsEvolve.Core.Balance;
using CrestsEvolve.Core.Events;
using CrestsEvolve.Core.Infrastructure;
using CrestsEvolve.Core.Time;
using CrestsEvolve.Features.Crests;
using CrestsEvolve.GameInterop;

namespace CrestsEvolve.Features;

public static class CrestModuleFactory
{
    public static CrestModuleRegistry CreateDefaultRegistry(ServiceContainer container)
    {
        var log = container.Get<ManualLogSource>();
        var events = container.Get<GameEventHub>();
        var clock = container.Get<IClock>();
        var game = container.Get<IGameApi>();
        var balance = container.Get<BalanceOptions>();

        var registry = new CrestModuleRegistry();
        registry.Register(new HunterCrestModule(log, events, clock, game, balance.Hunter));
        registry.Register(new PlaceholderCrestModule("reaper", log));
        registry.Register(new PlaceholderCrestModule("wanderer", log));
        registry.Register(new PlaceholderCrestModule("beast", log));
        registry.Register(new PlaceholderCrestModule("witch", log));
        registry.Register(new PlaceholderCrestModule("architect", log));
        registry.Register(new PlaceholderCrestModule("shaman", log));
        registry.Register(new SilkMotherCrestModule(log, events, game));
        registry.Register(new PlaceholderCrestModule("curse", log));
        registry.Register(new PlaceholderCrestModule("useless", log));
        return registry;
    }
}
