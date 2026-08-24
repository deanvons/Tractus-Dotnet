using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Tractus.Persistence;

namespace Tractus.Tests.Integration;

/* The one thing Tractus.Tests/Controllers/ExerciseControllerTests.cs structurally cannot
 * prove: that [Authorize(Roles = "ADMIN")] actually rejects a real request through the
 * real ASP.NET Core pipeline. A mocked IExerciseService never touches authorization
 * middleware at all — a controller unit test passing proves nothing about whether RBAC
 * is actually wired into Program.cs correctly. This test goes through the genuine
 * pipeline (WebApplicationFactory<Program> boots the real app, real middleware order,
 * real [Authorize] attributes) with two swaps: TestAuthHandler stands in for real
 * Keycloak validation (see its own comment), and TractusDbContext points at a throwaway
 * SQLite in-memory database instead of requiring a running Postgres instance — this
 * suite runs with no external dependency at all, the same "Postgres-independent,
 * Keycloak-independent" property every other test file in this repo already has.
 *
 * Direct analog of the Java branch's phase-12 SecurityPolicyTest, which needs the real
 * Spring Security filter chain for the identical reason. */
public class ExerciseAuthorizationTests : IClassFixture<WebApplicationFactory<Program>>, IDisposable
{
    private readonly SqliteConnection connection;
    private readonly HttpClient client;

    public ExerciseAuthorizationTests(WebApplicationFactory<Program> factory)
    {
        connection = new SqliteConnection("Filename=:memory:");
        connection.Open();

        var customizedFactory = factory.WithWebHostBuilder(builder =>
        {
            // NOTE: matches the "Testing" check Program.cs's Migrate() call skips —
            // without it, this host would try to run Npgsql-generated migrations
            // against a SQLite connection at startup.
            builder.UseEnvironment("Testing");

            builder.ConfigureServices(services =>
            {
                /* NOTE: a real bug, caught by actually running this test, not assumed —
                 * two rounds of it. Removing DbContextOptions<TractusDbContext> and
                 * TractusDbContext itself wasn't enough; EF Core 8+ also registers each
                 * AddDbContext(...) configuration action as its own
                 * IDbContextOptionsConfiguration<TractusDbContext> service, so it can
                 * compose configuration from multiple AddDbContext/ConfigureDbContext
                 * calls. Program.cs's original UseNpgsql(...) action survived as one of
                 * those even after the two removals above, and EF Core applies EVERY
                 * registered configuration action to the same options builder — so the
                 * new UseSqlite(...) call below wasn't replacing the Npgsql
                 * configuration, it was being layered on top of it, and EF Core refused
                 * to pick between the two resulting providers. Confirmed by actually
                 * printing what survived the first two removals (see git history for
                 * this file) rather than guessing at a second fix. */
                var descriptorsToRemove = services
                    .Where(d => d.ServiceType == typeof(DbContextOptions<TractusDbContext>)
                        || d.ServiceType == typeof(TractusDbContext)
                        || d.ServiceType == typeof(IDbContextOptionsConfiguration<TractusDbContext>))
                    .ToList();
                foreach (var descriptor in descriptorsToRemove)
                {
                    services.Remove(descriptor);
                }

                services.AddDbContext<TractusDbContext>(options => options.UseSqlite(connection));

                /* NOTE: AddAuthentication(TestAuthHandler.SchemeName) here changes the
                 * DEFAULT authentication scheme for this test host only — it doesn't
                 * remove the real AddJwtBearer() registration from Program.cs, it just
                 * means [Authorize] (with no scheme specified, exactly how every action
                 * in this repo uses it) resolves to TestAuthHandler instead. */
                services.AddAuthentication(TestAuthHandler.SchemeName)
                    .AddScheme<AuthenticationSchemeOptions, TestAuthHandler>(TestAuthHandler.SchemeName, _ => { });
            });
        });

        using (var scope = customizedFactory.Services.CreateScope())
        {
            scope.ServiceProvider.GetRequiredService<TractusDbContext>().Database.EnsureCreated();
        }

        client = customizedFactory.CreateClient();
    }

    public void Dispose() => connection.Dispose();

    [Fact]
    public async Task PostExercise_AsAuthenticatedNonAdmin_Returns403()
    {
        var request = new
        {
            name = "Should Never Be Created",
            category = "Test",
            movementPattern = "Test",
            primaryMuscle = "Test",
            movementPredictability = "Controlled",
        };

        var response = await client.PostAsJsonAsync("/Exercise", request);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }
}
