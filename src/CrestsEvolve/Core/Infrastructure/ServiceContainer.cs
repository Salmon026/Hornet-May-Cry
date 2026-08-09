using System;
using System.Collections.Generic;

namespace CrestsEvolve.Core.Infrastructure;

/// <summary>
/// 轻量服务容器：零件登记后按类型自取，新增服务不需要改总装线。
/// 只允许注册一次同一类型；测试可用 fake 实例替换真实实现。
/// </summary>
public sealed class ServiceContainer
{
    private readonly Dictionary<Type, object> _services = new();

    public void Register<T>(T instance) where T : class
    {
        if (instance is null) throw new ArgumentNullException(nameof(instance));
        if (!_services.TryAdd(typeof(T), instance))
            throw new InvalidOperationException($"Service already registered: {typeof(T).FullName}");
    }

    public T Get<T>() where T : class
    {
        if (_services.TryGetValue(typeof(T), out var service)) return (T)service;
        throw new InvalidOperationException($"Service not registered: {typeof(T).FullName}");
    }

    public T? TryGet<T>() where T : class =>
        _services.TryGetValue(typeof(T), out var service) ? (T)service : null;
}
