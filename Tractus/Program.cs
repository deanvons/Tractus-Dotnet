var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();

var app = builder.Build();

app.UseHttpsRedirection();

app.MapControllers();

/* NOTE: main is a scaffold only — no domain, no persistence, no controllers yet.
 * This message exists so running the app confirms the shell is alive before any
 * teaching content is added. phase-01 replaces this with the first real feature. */
Console.WriteLine("Tractus.NET — scaffold running. No domain, persistence, or controllers yet: see phase-01 onward.");

app.Run();
