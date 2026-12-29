namespace AutoMapper.IntegrationTests;

public class LocalDbContextTests
{
    [Fact]
    public void Database_name_includes_context_and_target_framework()
    {
        using var context = new ExplicitExpansion.ProjectionWithExplicitExpansion.Context();
#if NET9_0
        const string targetFramework = "net9.0";
#elif NET10_0
        const string targetFramework = "net10.0";
#elif NET11_0
        const string targetFramework = "net11.0";
#else
#error Add the target framework to this test.
#endif
        context.Database.GetDbConnection().Database.ShouldBe(LocalDbContext.GetDatabaseName(context.GetType()));
        LocalDbContext.TargetFramework.ShouldBe(targetFramework);
    }

    [Fact]
    public void Database_names_fit_sql_server_limit()
    {
        var contextTypes = typeof(LocalDbContext).Assembly.GetTypes()
            .Where(type => !type.IsAbstract && typeof(LocalDbContext).IsAssignableFrom(type));

        foreach (var contextType in contextTypes)
        {
            LocalDbContext.GetDatabaseName(contextType).Length.ShouldBeLessThanOrEqualTo(128);
        }

        contextTypes.Select(LocalDbContext.GetDatabaseName).Distinct().Count().ShouldBe(contextTypes.Count());
    }
}
