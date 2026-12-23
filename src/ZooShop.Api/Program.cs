using System.Text;
using DotNetEnv;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using ZooShop.Api.Data;
using ZooShop.Api.Data.Entities;
using ZooShop.Api.Middleware;
using ZooShop.Api.Services;

Env.TraversePath().Load();

var cs = $"Server={Environment.GetEnvironmentVariable("DB_HOST")};"
       + $"Port={Environment.GetEnvironmentVariable("DB_PORT")};"
       + $"Database={Environment.GetEnvironmentVariable("DB_NAME")};"
       + $"User={Environment.GetEnvironmentVariable("DB_USER")};"
       + $"Password={Environment.GetEnvironmentVariable("DB_PASSWORD")};";

var jwtKey = Environment.GetEnvironmentVariable("JWT_SECRET")
    ?? throw new InvalidOperationException("JWT_SECRET не задан в .env");

var origins = (Environment.GetEnvironmentVariable("CORS_ORIGINS") ?? "http://localhost:5173")
    .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

var builder = WebApplication.CreateBuilder(args);

if (!builder.Environment.IsEnvironment("Testing"))
{
    builder.Services.AddDbContext<AppDbContext>(opt => opt.UseMySQL(cs));
}

// Единый формат ошибок ProblemDetails и глобальный перехватчик исключений
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

// Настройка CORS для фронтенда Vue.js
builder.Services.AddCors(opt => opt.AddPolicy("Frontend", p =>
    p.WithOrigins(origins)
     .AllowAnyHeader()
     .AllowAnyMethod()));

builder.Services.AddScoped<JwtTokenService>();
builder.Services.AddScoped<IPasswordHasher<Employee>, PasswordHasher<Employee>>();

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(opt =>
    {
        opt.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = Environment.GetEnvironmentVariable("JWT_ISSUER"),
            ValidAudience = Environment.GetEnvironmentVariable("JWT_AUDIENCE"),
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey))
        };
    });

builder.Services.AddAuthorization();
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();

builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "ZooShop AS API", Version = "v1" });
    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Введите полученный JWT-токен (без слова Bearer)"
    });
    c.AddSecurityRequirement(document => new OpenApiSecurityRequirement
    {
        [new OpenApiSecuritySchemeReference("Bearer", document)] = []
    });
});

var app = builder.Build();

// Обработка ошибок и CORS должны идти до UseAuthentication и MapControllers
app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseCors("Frontend");

app.UseSwagger();
app.UseSwaggerUI();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();

public partial class Program { }
