using System.Reflection;
using System.Security.Claims;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Tractus;
using Tractus.Persistence;
using Tractus.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

/* NOTE (phase-08): without JsonStringEnumConverter, System.Text.Json serializes every
 * enum (Mode, Laterality, MovementPredictability, SiRiskLevel) as its underlying int —
 * "movementPredictability": 0 instead of "Controlled". Every request/response DTO in
 * this branch carries at least one enum, so this isn't optional: without it, a client
 * can't send "Controlled" as a string at all — the default binder rejects it. */
builder.Services.AddControllers()
    .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

// NOTE (phase-08): registers GlobalExceptionHandler as the handler app.UseExceptionHandler()
// invokes below. AddProblemDetails() is what lets ASP.NET Core's own default error
// responses (for exceptions this handler doesn't recognize) share the same JSON shape.
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();

// NOTE (phase-09): AddEndpointsApiExplorer() is what lets Swashbuckle discover the
// controllers' routes at all; AddSwaggerGen() generates the OpenAPI document from them.
// IncludeXmlComments() is what turns the /// summaries on controllers and DTOs into the
// text Swagger UI actually renders — see Tractus.csproj for GenerateDocumentationFile.
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    var xmlFile = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
    options.IncludeXmlComments(Path.Combine(AppContext.BaseDirectory, xmlFile));
});

/* NOTE (phase-09): the singleton DbConnection/SqliteConnection registration that lived
 * here since phase-04 is gone. That workaround existed only because SQLite's ":memory:"
 * database dies when its one connection closes — Postgres has no such constraint.
 * AddDbContext now takes a connection string, and EF Core/Npgsql manage their own
 * connection pooling underneath, the idiomatic way. See the phase-09 README's "Why we
 * made this decision" for the full story of why this simplification only became
 * possible now. */
builder.Services.AddDbContext<TractusDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("Default")));

// NOTE: AddScoped is the idiomatic repository lifetime — one instance per scope, now
// genuinely one instance per HTTP request, the lifetime this was always building toward.
builder.Services.AddScoped<IExerciseRepository, ExerciseRepository>();
builder.Services.AddScoped<ISessionRepository, SessionRepository>();

// NOTE (phase-11): TrainingWeek, User, and UserProfile follow the exact same
// registration pattern — nothing here changed shape to make room for them.
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<IUserProfileRepository, UserProfileRepository>();
builder.Services.AddScoped<ITrainingWeekRepository, TrainingWeekRepository>();

// NOTE (phase-07): the service layer sits between the repositories above and the
// controllers below — no [Service]-equivalent attribute needed, same
// explicit-registration pattern used for repositories since phase-04.
builder.Services.AddScoped<IExerciseService, ExerciseService>();
builder.Services.AddScoped<ISessionService, SessionService>();
builder.Services.AddScoped<IUserService, UserService>();
builder.Services.AddScoped<IUserProfileService, UserProfileService>();
builder.Services.AddScoped<ITrainingWeekService, TrainingWeekService>();

/* NOTE (phase-12): AddJwtBearer() fetches Keycloak's JWKS (its public signing keys) from
 * {Authority}/.well-known/openid-configuration at startup, and uses them to verify the
 * signature on every incoming token — no key management here, Keycloak owns key
 * rotation. This is Microsoft.AspNetCore.Authentication.JwtBearer's direct analog of
 * Spring Security's .oauth2ResourceServer(oauth2 -> oauth2.jwt(...)) call: same IdP, same
 * validation model, different framework's config surface.
 *
 * ValidateAudience = false is a deliberate divergence from ASP.NET Core's own default
 * (true) — see review-flags.md's phase-12 entry for the full reasoning. Briefly: Spring
 * Security's resource-server default does not check the token's audience at all unless
 * told to; tractus-app is a public client with no audience mapper configured for a
 * second (.NET-specific) audience, so a token it issues has no guarantee of carrying
 * "tractus-app" in its `aud` claim. Matching Spring's more permissive default here is the
 * simpler of the two documented options — the other being adding a Keycloak audience
 * mapper, which this repo didn't do. */
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.Authority = builder.Configuration["Keycloak:Authority"];
        options.TokenValidationParameters.ValidateAudience = false;

        /* NOTE (phase-12): caught by actually calling a protected endpoint, not by
         * reading the docs first. RequireHttpsMetadata defaults to true — every request
         * to any [Authorize] action failed with a 404 whose body read "The
         * MetadataAddress or Authority must use HTTPS unless disabled for development by
         * setting RequireHttpsMetadata=false." This dev-mode Keycloak container serves
         * plain HTTP on localhost:8081, no TLS in front of it, so the default is simply
         * wrong for this environment. False here is a development-only setting — a real
         * deployment would run Keycloak behind HTTPS and leave this at its default. */
        options.RequireHttpsMetadata = false;

        /* NOTE (phase-13): another one caught empirically, not from documentation —
         * ClaimsPrincipalExtensions.GetSub() (Tractus/Security/) threw "Token has no sub
         * claim" against a real, valid token that plainly had one. Cause: ASP.NET Core's
         * JwtBearer handler remaps several standard claim types to legacy XML/SOAP-style
         * URIs by default (JwtSecurityTokenHandler.DefaultInboundClaimTypeMap) — "sub"
         * becomes "http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier",
         * "email" becomes ".../emailaddress", and so on. principal.FindFirst("sub")
         * legitimately finds nothing, because the claim is really stored under that much
         * longer type by the time it reaches ClaimsPrincipal. MapInboundClaims = false
         * turns this remapping off, so every claim keeps its literal Keycloak name —
         * "sub", "preferred_username", "email" — matching this repo's own code (and the
         * Java branch's identical-looking jwt.getClaimAsString("email") calls) exactly. */
        options.MapInboundClaims = false;

        /* NOTE (phase-14): Keycloak puts realm roles inside a nested claim —
         * realm_access: { "roles": [...] } — not a flat "role"/"roles" claim ASP.NET
         * Core's JwtBearer handler already knows how to read. Every claim from the token
         * lands on HttpContext.User exactly as issued, but none of them are typed as a
         * role [Authorize(Roles = "Admin")] can evaluate — that attribute checks
         * ClaimTypes.Role claims specifically, and nothing populates those on its own.
         *
         * OnTokenValidated runs once, right after the token's signature is verified,
         * before the request reaches authorization — the direct analog of the Java
         * branch's JwtAuthenticationConverter bean. It reads the raw "realm_access"
         * claim (a JSON object, present as a raw JSON string on the validated
         * principal), pulls out the "roles" array, and adds one ClaimTypes.Role claim
         * per role onto the same ClaimsIdentity. Unlike Spring's hasRole(), which
         * implicitly expects a "ROLE_" prefix on the stored authority,
         * [Authorize(Roles = "Admin")] matches the raw role name directly — one fewer
         * naming convention to get wrong. */
        options.Events = new JwtBearerEvents
        {
            OnTokenValidated = context =>
            {
                var identity = context.Principal?.Identity as ClaimsIdentity;
                var realmAccessJson = context.Principal?.FindFirst("realm_access")?.Value;
                if (identity is null || realmAccessJson is null)
                {
                    return Task.CompletedTask;
                }

                using var realmAccess = JsonDocument.Parse(realmAccessJson);
                if (realmAccess.RootElement.TryGetProperty("roles", out var roles))
                {
                    foreach (var role in roles.EnumerateArray())
                    {
                        identity.AddClaim(new Claim(ClaimTypes.Role, role.GetString()!));
                    }
                }

                return Task.CompletedTask;
            }
        };
    });

builder.Services.AddAuthorization();

/* NOTE (phase-12b): a named CORS policy scoped to the frontend's dev origin only —
 * http://localhost:5173, the same origin the phase-12b CORS-fix branch's Java equivalent
 * targets and the same one this repo's own tractus-app Keycloak client already lists as
 * a valid redirect URI. AllowAnyHeader()/AllowAnyMethod() keep this permissive enough for
 * every verb this API exposes (GET/POST/PATCH/DELETE) without hand-listing them one by
 * one — the origin restriction is what actually matters here, not the verb list. */
/* SOLUTION (phase-12b Challenge 3): narrowed from AllowAnyHeader()/AllowAnyMethod() to
 * exactly what this API uses — Content-Type/Authorization as headers, the four verbs
 * every controller in this repo actually exposes. Verified with curl: a preflight
 * requesting PUT (a verb no action here maps) still gets a 204 back — the server doesn't
 * reject the preflight itself — but PUT no longer appears inside
 * Access-Control-Allow-Methods, which is what actually matters: a browser checks the
 * requested method against that list itself and blocks the real PUT client-side if it's
 * missing. The enforcement is the browser's, same as everywhere else CORS shows up in
 * this repo — the server only ever declares what it permits. */
builder.Services.AddCors(options => options.AddPolicy("frontend", policy =>
    policy.WithOrigins("http://localhost:5173")
        .WithHeaders("Content-Type", "Authorization")
        .WithMethods("GET", "POST", "PATCH", "DELETE")));

var app = builder.Build();

// NOTE (phase-08): must come before UseHttpsRedirection()/MapControllers() to actually
// catch exceptions those stages might throw.
app.UseExceptionHandler();

// NOTE (phase-09): Swagger UI only in Development — an OpenAPI spec exposing every
// endpoint isn't something a production deployment necessarily wants public by default.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

/* NOTE (phase-12b): UseCors() must run before UseAuthentication()/UseAuthorization().
 * Verified empirically, and the actual failure mode is narrower than the "preflight gets
 * rejected" framing this branch's own problem statement borrows from Spring: ASP.NET
 * Core's CorsMiddleware detects a preflight OPTIONS request and short-circuits it
 * directly, and AuthorizationMiddleware only enforces a policy once routing has matched
 * a real endpoint — no controller action here maps OPTIONS explicitly, so the preflight
 * request never gets challenged by auth regardless of ordering. The real bug shows up on
 * *actual* requests: an unauthenticated `GET /Session` gets short-circuited by
 * AuthorizationMiddleware with a `401` before the pipeline ever reaches UseCors() with
 * the broken order — and that `401` carries no `Access-Control-Allow-Origin` header at
 * all. A browser sees a response with no CORS header and reports it to JavaScript as an
 * opaque CORS failure, hiding the real, perfectly readable `401` from the frontend
 * developer entirely. See the README's "What this phase revealed" for the full curl
 * comparison. */
app.UseCors("frontend");
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

/* NOTE (phase-09): EnsureCreated() is gone — Migrate() applies whatever migrations exist
 * in Tractus/Migrations/ (scaffolded via `dotnet ef migrations add`) that haven't been
 * applied to this database yet, tracked in the __EFMigrationsHistory table. This scope
 * still only exists to run that once at startup, same job EnsureCreated() did before it. */
/* NOTE (phase-15): skipped under the "Testing" environment — Tractus.Tests/Integration's
 * WebApplicationFactory<Program> boots this entire file, migrations included, and
 * Migrate() applies Npgsql-generated migrations that assume a Postgres connection. The
 * integration test swaps TractusDbContext to a throwaway SQLite in-memory database via
 * ConfigureTestServices() specifically so the test suite never needs a real Postgres
 * instance running — EnsureCreated() (called by the test setup itself, not here) builds
 * that database's schema straight from the model instead. */
if (!app.Environment.IsEnvironment("Testing"))
{
    using var scope = app.Services.CreateScope();
    var dbContext = scope.ServiceProvider.GetRequiredService<TractusDbContext>();
    dbContext.Database.Migrate();
}

app.Run();

// NOTE (phase-15): top-level statements generate an internal Program class by default —
// invisible to Tractus.Tests, a separate assembly. This partial declaration is the
// standard, minimal fix that lets WebApplicationFactory<Program> reference it at all.
public partial class Program
{
}
