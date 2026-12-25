namespace Library.Api.IntegrationTests.Database;

// Day 12 Step 6: a COLLECTION FIXTURE = one SqlServerApiFactory (one container) SHARED by
// every test class marked [Collection(DatabaseCollection.Name)].
//
//   IClassFixture       → one per test CLASS    (Step 5: cheap, ~1 s)
//   ICollectionFixture  → one per COLLECTION    (here: SQL Server takes ~10 s to start, so ONCE)
//
// Bonus: tests in the same collection run ONE AT A TIME, so they never fight over the same rows.
[CollectionDefinition(Name)]
public class DatabaseCollection : ICollectionFixture<SqlServerApiFactory>
{
    public const string Name = "Database";
}
