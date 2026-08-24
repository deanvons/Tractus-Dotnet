using System.Reflection;
using System.Text.Json.Serialization;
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

app.MapControllers();

/* NOTE (phase-09): EnsureCreated() is gone — Migrate() applies whatever migrations exist
 * in Tractus/Migrations/ (scaffolded via `dotnet ef migrations add`) that haven't been
 * applied to this database yet, tracked in the __EFMigrationsHistory table. This scope
 * still only exists to run that once at startup, same job EnsureCreated() did before it. */
using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<TractusDbContext>();
    dbContext.Database.Migrate();
}

app.Run();
