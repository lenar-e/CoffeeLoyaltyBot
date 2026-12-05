using CoffeeLoyaltyBot.IntegrationTests.Infrastructure;
using Xunit.Sdk;
using Xunit.v3;

// One PostgreSQL container shared by all tests of this assembly.
[assembly: AssemblyFixture(typeof(PostgresFixture))]

// The tests share one database and clean it before each test, so they must not run in parallel.
[assembly: Parallelization(Mode = ParallelMode.None)]
