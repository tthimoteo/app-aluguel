using System.Text;
using System.Text.Json.Serialization;
using Aluguel.Api.Auth;
using Aluguel.Api.Endpoints;
using Aluguel.Api.Middleware;
using Aluguel.Api.Setup;
using Aluguel.Application;
using Aluguel.Application.Abstractions;
using Aluguel.Application.Autorizacao;
using Aluguel.Application.Planos.ObterPlanos;
using Aluguel.Infrastructure;
using Aluguel.Infrastructure.Identity;
using Aluguel.Infrastructure.Persistence;
using MediatR;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((context, config) =>
    config.ReadFrom.Configuration(context.Configuration).WriteTo.Console());

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddHostedService<Aluguel.Api.Jobs.CobrancaAutomaticaHostedService>();

// Resolução de tenant a partir do JWT (sobrescreve o provider nulo registrado na Infraestrutura).
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentTenant, JwtCurrentTenant>();
builder.Services.AddScoped<ICurrentUser, JwtCurrentUser>();

var jwt = builder.Configuration.GetSection(JwtOptions.Section).Get<JwtOptions>() ?? new JwtOptions();
if (string.IsNullOrWhiteSpace(jwt.SigningKey) || jwt.SigningKey.Length < 32)
    throw new InvalidOperationException("Jwt:SigningKey é obrigatória e deve ter pelo menos 32 caracteres.");

builder.Services.Configure<JwtOptions>(builder.Configuration.GetSection(JwtOptions.Section));

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(o =>
    {
        o.MapInboundClaims = false;
        o.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwt.Issuer,
            ValidateAudience = true,
            ValidAudience = jwt.Audience,
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(30),
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.SigningKey)),
            RoleClaimType = "role",
            NameClaimType = "name",
        };
    });

builder.Services.AddAuthorization(o =>
{
    o.AddPolicy(Politicas.GerenciaUsuarios, p => p.RequireRole(Perfis.Administrador, Perfis.Gestor));
    o.AddPolicy(Politicas.GerenciaCadastros, p => p.RequireRole(Perfis.Administrador, Perfis.Gestor));
    o.AddPolicy(Politicas.EmitirNfse, p => p.RequireRole(Perfis.Administrador, Perfis.Gestor, Perfis.Analista));
    o.AddPolicy(Politicas.CancelarNfse, p => p.RequireRole(Perfis.Administrador, Perfis.Gestor, Perfis.Analista));
    o.AddPolicy(Politicas.OperaCobranca, p => p.RequireRole(Perfis.Administrador, Perfis.Gestor, Perfis.Analista));
});

builder.Services.ConfigureHttpJsonOptions(o =>
    o.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

// Cors:Origins (appsettings / Cors__Origins__N) ou CORS_ORIGINS (lista separada por vírgula).
var corsOrigins = builder.Configuration.GetSection("Cors:Origins").Get<string[]>()
    ?? [];
var corsOriginsEnv = builder.Configuration["CORS_ORIGINS"];
if (!string.IsNullOrWhiteSpace(corsOriginsEnv))
{
    corsOrigins = corsOrigins
        .Concat(corsOriginsEnv.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        .Distinct(StringComparer.OrdinalIgnoreCase)
        .ToArray();
}
if (corsOrigins.Length == 0)
    corsOrigins = ["http://localhost:3000", "http://127.0.0.1:3000"];

builder.Services.AddCors(o =>
{
    o.AddPolicy("Frontend", p =>
        p.WithOrigins(corsOrigins)
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials());
});

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "Lunno API", Version = "v1" });
    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Informe apenas o token JWT (o prefixo 'Bearer' é adicionado automaticamente).",
    });
    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" },
            },
            Array.Empty<string>()
        },
    });
});

var app = builder.Build();

if (builder.Configuration.GetValue("Database:MigrateOnStartup", true))
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.MigrateAsync();
    var sincronizarTotais = scope.ServiceProvider.GetRequiredService<Aluguel.Application.Cobrancas.SincronizarTotalCobrancaNfse>();
    await sincronizarTotais.SincronizarEmitidasAsync();
}

// Roles + admin sempre. Demo: Development por padrão; Database:SeedDemoUsers=false desliga mesmo em Development.
var seedDemoExplicit = builder.Configuration.GetValue<bool?>("Database:SeedDemoUsers");
var seedDemo = seedDemoExplicit ?? app.Environment.IsDevelopment();
await IdentitySeeder.SeedAsync(app.Services, seedDemoUsers: seedDemo);
if (seedDemo)
    await CobrancaDemoSeeder.SeedAsync(app.Services);

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseMiddleware<ExceptionHandlingMiddleware>();

app.UseCors("Frontend");
app.UseAuthentication();
app.UseAuthorization();
app.UseMiddleware<AssinaturaSuspensaGuardMiddleware>();

app.MapGet("/health", () => Results.Ok(new { status = "healthy", utc = DateTimeOffset.UtcNow }))
    .WithName("Health");

app.MapGet("/api/planos", async (HttpContext http, ISender sender, CancellationToken ct) =>
    {
        var incluirAdmin = http.User.IsInRole(Aluguel.Application.Autorizacao.Perfis.Administrador);
        return Results.Ok(await sender.Send(new ObterPlanosQuery(incluirAdmin), ct));
    })
    .WithName("ObterPlanos");

app.MapAuthEndpoints();
app.MapCadastroPublicoEndpoints();
app.MapClienteEndpoints();
app.MapUsuarioEndpoints();
app.MapImovelEndpoints();
app.MapInquilinoEndpoints();
app.MapContratoEndpoints();
app.MapCobrancaEndpoints();
app.MapAssinaturaEndpoints();
app.MapRelatorioEndpoints();
app.MapAuditoriaEndpoints();
app.MapManutencaoEndpoints();

// Endpoints de diagnóstico para demonstrar a autorização por role/política.
app.MapGet("/api/admin/ping", () => Results.Ok(new { escopo = "Administrador", ok = true }))
    .RequireAuthorization(p => p.RequireRole(Perfis.Administrador))
    .WithTags("Diagnóstico");

app.MapGet("/api/gestao/ping", () => Results.Ok(new { escopo = "GerenciaUsuarios", ok = true }))
    .RequireAuthorization(Politicas.GerenciaUsuarios)
    .WithTags("Diagnóstico");

app.MapGet("/api/nfse/ping", () => Results.Ok(new { escopo = "EmitirNfse", ok = true }))
    .RequireAuthorization(Politicas.EmitirNfse)
    .WithTags("Diagnóstico");

app.Run();

public partial class Program { }
