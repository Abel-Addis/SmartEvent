using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using SmartEvent.Application.Interfaces;
using SmartEvent.Infrastructure.Helpers;
using SmartEvent.Infrastructure.Persistence;
using SmartEvent.Infrastructure.Seeders;
using SmartEvent.Infrastructure.Services;
using System.Security.Claims;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

// ------------------------------------------------------------
//  Database Context
// ------------------------------------------------------------
builder.Services.AddDbContext<SmartEventDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

// ------------------------------------------------------------
//  Application Services
// ------------------------------------------------------------
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IAdminService, AdminService>();
builder.Services.AddScoped<IEventService, EventService>();
builder.Services.AddScoped<IEventCategoryService, EventCategoryService>();
builder.Services.AddScoped<ITicketTypeService, TicketTypeService>();
builder.Services.AddScoped<IPricingRuleService, PricingRuleService>();
builder.Services.AddScoped<IPricingService, PricingService>();
builder.Services.AddScoped<IBookingService, BookingService>();
builder.Services.AddScoped<ITicketService, TicketService>();
builder.Services.AddScoped<IEmailService, EmailService>();
builder.Services.AddScoped<IPaymentService, PaymentService>();

builder.Services.AddHostedService<SimpleNotificationService>();

// ------------------------------------------------------------
//  Helpers
// ------------------------------------------------------------
builder.Services.AddScoped<PasswordHasher>();
builder.Services.AddScoped<JwtService>();
builder.Services.AddHttpClient();

// ------------------------------------------------------------
//  CORS (Allow All Frontends - Development Mode)
// ------------------------------------------------------------
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", builder =>
    {
        builder
            .AllowAnyOrigin()   //  Allow all origins (all domains and ports)
            .AllowAnyMethod()   //  Allow all HTTP methods
            .AllowAnyHeader();  //  Allow all headers
    });
});

// ------------------------------------------------------------
//  JWT Authentication
// ------------------------------------------------------------
var jwtSecret = builder.Configuration["Jwt:Secret"];
if (string.IsNullOrEmpty(jwtSecret))
    throw new Exception("JWT secret key is missing in configuration.");

var key = Encoding.UTF8.GetBytes(jwtSecret);

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = false,
        ValidateAudience = false,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = new SymmetricSecurityKey(key),
        NameClaimType = ClaimTypes.Email,
        RoleClaimType = ClaimTypes.Role
    };

    options.Events = new JwtBearerEvents
    {
        OnMessageReceived = context =>
        {
            var token = context.Request.Headers["Authorization"].FirstOrDefault();
            if (!string.IsNullOrEmpty(token))
            {
                if (!token.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
                    token = "Bearer " + token;

                context.Token = token.Substring("Bearer ".Length).Trim();
            }
            return Task.CompletedTask;
        }
    };
});

builder.Services.AddAuthorization();

// ------------------------------------------------------------
//  Controllers & Swagger
// ------------------------------------------------------------
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();

builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "SmartEvent API", Version = "v1" });

    c.AddSecurityDefinition("Token", new OpenApiSecurityScheme
    {
        In = ParameterLocation.Header,
        Name = "Authorization",
        Type = SecuritySchemeType.ApiKey,
        Description = "Paste your JWT token directly (no 'Bearer ' prefix needed)"
    });

    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Token"
                }
            },
            Array.Empty<string>()
        }
    });
});

var app = builder.Build();

// ------------------------------------------------------------
//  Middleware Pipeline
// ------------------------------------------------------------

// Swagger
app.UseSwagger();
app.UseSwaggerUI();

app.UseMiddleware<EndpointTrackingMiddleware>();

// Custom error handler middleware
app.UseErrorHandling();

app.UseHttpsRedirection();

//  Enable unrestricted CORS for all frontends
app.UseCors("AllowAll");

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

// ------------------------------------------------------------
//  Seed Initial Data
// ------------------------------------------------------------
using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<SmartEventDbContext>();
    var hasher = scope.ServiceProvider.GetRequiredService<PasswordHasher>();

    var errors = new List<string>();

    // Migrations
    try
    {
        Console.WriteLine("Applying database migrations...");
        await dbContext.Database.MigrateAsync();
        Console.WriteLine("Migrations applied successfully.");
    }
    catch (Exception ex)
    {
        errors.Add($"Migrations: {ex.Message}");
        Console.WriteLine($"Migrations failed: {ex.Message}");
    }

    // Seeders
    var seeders = new (Func<Task>, string)[]
    {
        (() => DbSeeder.SeedSuperAdminAsync(dbContext, hasher), "Super Admin"),
        (() => EventCategorySeeder.SeedAsync(dbContext), "Event Categories")
    };

    foreach (var (seeder, name) in seeders)
    {
        try
        {
            Console.WriteLine($"Seeding {name}...");
            await seeder();
            Console.WriteLine($"{name} seeded successfully.");
        }
        catch (Exception ex)
        {
            errors.Add($"{name}: {ex.Message}");
            Console.WriteLine($"{name} seeding failed: {ex.Message}");
        }
    }

    // Summary
    if (errors.Count > 0)
    {
        Console.WriteLine($"Completed with {errors.Count} warning(s):");
        foreach (var error in errors)
        {
            Console.WriteLine($"  - {error}");
        }
    }
    else
    {
        Console.WriteLine("All database operations completed successfully!");
    }
}

app.Run();
