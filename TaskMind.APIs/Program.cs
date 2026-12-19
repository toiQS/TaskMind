using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using System.Threading.RateLimiting;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.Aspires.ServiceDefaults;
using TaskMind.InfrastructorLayer.Datas;
using TaskMind.InfrastructorLayer.Emails;
using TaskMind.InfrastructorLayer.Security;
using TaskMind.InfrastructorLayer.SeedingDatas;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();

builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddTaskMindApplication();
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("auth", context =>
        RateLimitPartition.GetFixedWindowLimiter(
            context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 10,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
                AutoReplenishment = true
            }));
});

var connectionString = builder.Configuration.GetConnectionString("PostgreConnectString");
if (string.IsNullOrWhiteSpace(connectionString))
    throw new InvalidOperationException("ConnectionStrings:PostgreConnectString must be configured.");

var jwtOptions = builder.Configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>() ?? new JwtOptions();
jwtOptions.Validate();
builder.Services.AddDataProtection()
    .SetApplicationName("TaskMind");

//builder.Services.Handler();

builder.Services.AddDbContext<ApplicationDbContext>(options => options.UseNpgsql(connectionString));
builder.Services.AddScoped<IApplicationDbContext>(
    services => services.GetRequiredService<ApplicationDbContext>());
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentSessionProvider, CurrentSessionProvider>();
builder.Services.AddScoped<IAuthenticationTokenService, JwtAuthenticationTokenService>();
builder.Services.AddScoped<ILoginSelectionTokenService, LoginSelectionTokenService>();
builder.Services.Configure<JwtOptions>(builder.Configuration.GetSection(JwtOptions.SectionName));
builder.Services.Configure<EmailSettings>(builder.Configuration.GetSection("Mail"));
builder.Services.AddScoped<IEmailSender, SmtpEmailSender>();
builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwtOptions.Issuer,
            ValidateAudience = true,
            ValidAudience = jwtOptions.Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtOptions.SigningKey)),
            ValidateLifetime = true,
            RequireExpirationTime = true,
            ClockSkew = TimeSpan.FromSeconds(30),
            RoleClaimType = "role",
            NameClaimType = "sub",
            ValidAlgorithms = [SecurityAlgorithms.HmacSha256]
        };
    });
builder.Services.AddAuthorization();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    await using var scope = app.Services.CreateAsyncScope();
    var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    await dbContext.Database.MigrateAsync();

    var seedingService = scope.ServiceProvider.GetRequiredService<IExcelSeedingService>();

    if (await seedingService.IsDatabaseEmptyAsync())
        await seedingService.SeedAsync();
}

//var adminSeed = builder.Configuration.GetSection("AdminSeed").Get<AdminSeedOptions>();
//if (adminSeed is not null)
//{
//    await using var scope = app.Services.CreateAsyncScope();
//    var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
//    await SeededAdminInitializer.SeedAsync(dbContext, adminSeed);
//}

//if (app.Environment.IsDevelopment())
//{
//    await using var scope = app.Services.CreateAsyncScope();
//    var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
//    var credentialsFilePath = Path.Combine(
//        app.Environment.ContentRootPath,
//        ".taskmind-seed-credentials.txt");
//    await SeededDemoDataInitializer.SeedAsync(dbContext, credentialsFilePath);
//}

app.MapDefaultEndpoints();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/openapi/v1.json", "TaskMind API v1");
        options.RoutePrefix = "swagger";
    });
}

app.UseHttpsRedirection();

app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
