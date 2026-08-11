# MonoDetour BepInEx 5

This plugin provides:

- BepInEx logger integration for MonoDetour
- HarmonyX interop for MonoDetour
- Initializes MonoDetour early as a side effect

MonoDetour initializing early means that everyone after will get the following:

- `ILHook`s (includes HarmonyX transpilers) will get MonoDetour's CIL analysis on target method compilation when an `InvalidProgramException` is thrown
- If an `ILHook` manipulator method throws on legacy MonoMod.RuntimeDetour, it will be disabled so the target method can be ILHooked successfully later
- MonoMod's `ILLabel`s won't cause InvalidCastExceptions in some `Mono.Cecil.Cil.Instruction` methods, such as `ToString`.

MonoDetour BepInEx 5 插件
这个插件提供以下功能：

主要特性
1. BepInEx 日志集成
让 MonoDetour 的日志输出到 BepInEx 的控制台

方便调试和查看运行状态

2. HarmonyX 互操作性
让 MonoDetour 能与 HarmonyX（另一个流行的Mod工具）协同工作

类似于让两个不同品牌的工具能互相配合

3. 早期初始化
插件会尽早启动 MonoDetour

确保其他Mod能享受到它的好处