// Every test gets its own object, so the constructor prepares its data and Dispose cleans up after it.
[assembly: FixtureLifeCycle(LifeCycle.InstancePerTestCase)]

// Classes run at the same time, tests of one class run one after another.
[assembly: Parallelizable(ParallelScope.Fixtures)]
