using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using Insightboard.Api.Ai;
using Insightboard.Api.Ai.Prompts;
using Insightboard.Api.Ai.Validation;
using Insightboard.Api.Background;
using Insightboard.Api.Files.Parsing;
using Insightboard.Api.Services;
using Insightboard.Api.Services.Abstractions;
using Insightboard.Api.Storage;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder
    .Services.AddControllers()
    .AddJsonOptions(
        (options) =>
        {
            options.JsonSerializerOptions.Converters.Add(
                new JsonStringEnumConverter(JsonNamingPolicy.CamelCase)
            );
        }
    );

// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

builder.Services.AddCors(options =>
{
    options.AddPolicy(
        "frontend",
        policy =>
            policy
                .WithOrigins(builder.Configuration["Cors:FrontendOrigin"]!) // кому разрешаем
                .AllowAnyHeader()
                .AllowAnyMethod()
    );
});

builder.Services.AddSingleton<IAiProvider, AnthropicAiProvider>();

builder.Services.AddSingleton<DashboardPromptBuilder>();

builder.Services.AddDbContextFactory<AppDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("Default"))
);

builder.Services.AddSingleton<IFileParser, CsvFileParser>();

builder.Services.AddSingleton<IFileParser, ExcelFileParser>();

builder.Services.AddSingleton<IFileParser, PdfFileParser>();

builder.Services.AddSingleton<DashboardSpecValidator>();

builder.Services.AddSingleton<DashboardStore>();
builder.Services.AddSingleton<AiCallLogStore>();
builder.Services.AddSingleton<IDashboardService, DashboardService>();

builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.KnownIPNetworks.Clear();
    options.KnownProxies.Clear();
});

builder.Services.AddSingleton<DashboardGenerationQueue>();

builder.Services.AddHostedService<DashboardGenerationWorker>();

builder.Services.AddRateLimiter(options =>
{
    options.AddPolicy(
        "uploads",
        context =>
            RateLimitPartition.GetFixedWindowLimiter(
                partitionKey: context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                factory: _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = 5,
                    Window = TimeSpan.FromHours(1),
                }
            )
    );
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.OnRejected = async (context, token) =>
    {
        await context.HttpContext.Response.WriteAsJsonAsync(
            new { error = "Too many uploads. Try again in an hour." },
            token
        );
    };
});

var app = builder.Build();

app.UseForwardedHeaders();

var dbFactory = app.Services.GetRequiredService<IDbContextFactory<AppDbContext>>();
using (var db = dbFactory.CreateDbContext())
{
    db.Database.Migrate();
}

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

if (!app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
}

app.UseCors("frontend");

app.UseRateLimiter();

app.UseAuthorization();

app.MapControllers();

app.Run();
