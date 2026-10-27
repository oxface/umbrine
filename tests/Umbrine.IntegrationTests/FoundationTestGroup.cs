namespace Umbrine.IntegrationTests;

// Both test classes share one PostgreSQL runtime-role credential and lifecycle.
[CollectionDefinition("Foundation")]
public sealed class FoundationTestGroup : ICollectionFixture<FoundationFixture>;
