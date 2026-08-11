using Xunit;

// PassiveEffects.PassivesActive 是共享静态状态，测试类并行会互相干扰；
// 测试总量很小，串行执行保证确定性。
[assembly: CollectionBehavior(DisableTestParallelization = true)]
