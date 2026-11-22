using System.Text.Json.Serialization;
using Asp.Versioning;
using FluentValidation;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Scalar.AspNetCore;
using ShiftPlanner.Api.Authorization;
using ShiftPlanner.Api.Errors;
using ShiftPlanner.Api.Mapping;
using ShiftPlanner.Api.OpenApi;
using ShiftPlanner.Api.Services;
using ShiftPlanner.Data;
using ShiftPlanner.Data.Seeding;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("ShiftPlannerDb")
    ?? throw new InvalidOperationException("Connection string ShiftPlannerDb is missing.");
builder.Services.AddDbContext<ShiftPlannerDbContext>(options => options
    .UseSqlServer(connectionString)
    .UseShiftPlannerSeeding());

builder.Services.AddControllers()
    .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddApiVersioning(options =>
    {
        options.DefaultApiVersion = new ApiVersion(1, 0);
        options.ReportApiVersions = true;
        options.ApiVersionReader = new UrlSegmentApiVersionReader();
    })
    .AddMvc()
    .AddApiExplorer(options =>
    {
        options.GroupNameFormat = "'v'VVV";
        options.SubstituteApiVersionInUrl = true;
    });

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<ShiftPlannerMapper>();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUser, CurrentUser>();
builder.Services.AddScoped<IScheduleRules, ScheduleRules>();
builder.Services.AddScoped<IReferenceService, ReferenceService>();
builder.Services.AddScoped<IEmployeeService, EmployeeService>();
builder.Services.AddScoped<IShiftService, ShiftService>();
builder.Services.AddScoped<IUnavailabilityService, UnavailabilityService>();
builder.Services.AddScoped<ISwapRequestService, SwapRequestService>();
builder.Services.AddValidatorsFromAssemblyContaining<Program>(ServiceLifetime.Singleton);
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

var oidc = builder.Configuration.GetSection("Oidc");
builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.Authority = oidc["Authority"];
        options.Audience = oidc["Audience"];
        options.RequireHttpsMetadata = oidc.GetValue<bool>("RequireHttpsMetadata");
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            NameClaimType = "preferred_username",
            RoleClaimType = "roles"
        };
    });

builder.Services.AddAuthorizationBuilder()
    .AddPolicy(Policies.ManageStaff, policy => policy
        .RequireAuthenticatedUser()
        .RequireRole(AppRoles.Admin))
    .AddPolicy(Policies.ManageSchedule, policy => policy
        .RequireAuthenticatedUser()
        .RequireRole(AppRoles.Manager, AppRoles.Admin))
    .AddPolicy(Policies.EmployeeAccess, policy => policy
        .RequireAuthenticatedUser()
        .RequireRole(AppRoles.Employee, AppRoles.Manager, AppRoles.Admin))
    .AddPolicy(Policies.OwnerOrManager, policy => policy
        .AddRequirements(new OwnerOrManagerRequirement()));
builder.Services.AddSingleton<IAuthorizationHandler, OwnerOrManagerHandler>();

builder.Services.AddOpenApi(options => options.AddDocumentTransformer<KeycloakDocumentTransformer>());

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    using (var scope = app.Services.CreateScope())
    {
        await scope.ServiceProvider.GetRequiredService<ShiftPlannerDbContext>().Database.MigrateAsync();
    }

    app.MapOpenApi();
    app.MapScalarApiReference(options => options
        .WithTitle("Shift Planner API")
        .AddPreferredSecuritySchemes(KeycloakDocumentTransformer.SchemeName)
        .AddAuthorizationCodeFlow(KeycloakDocumentTransformer.SchemeName, flow =>
        {
            flow.ClientId = oidc["ClientId"];
            flow.Pkce = Pkce.Sha256;
            flow.SelectedScopes = ["openid", "profile", "email"];
        }));
}

app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();

public partial class Program;
