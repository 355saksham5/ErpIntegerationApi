using ErpIntegerationApi.Business;
using ErpIntegerationApi.Business.Authentication;
using ErpIntegerationApi.Extension;
using ErpIntegerationApi.Infrastructure.Authentication;
using ErpIntegerationApi.Infrastructure.Database;
using ErpIntegerationApi.Infrastructure.Storage;
using ErpIntegerationApi.MapperProfiles;
using ErpIntegerationApi.Models.Internal;
using ErpIntegerationApi.Repository;

using Microsoft.AspNetCore.Authorization;
using Microsoft.OpenApi;

var builder = WebApplication.CreateBuilder(args);
// ---------------------------------------------------------
// Register Dapper type handlers
// ---------------------------------------------------------

Dapper.SqlMapper.AddTypeHandler(
    new MetricEnumListTypeHandler());

// ---------------------------------------------------------
// CORS CONFIGURATION
// ---------------------------------------------------------

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAngularApp", policy =>
    {
        policy
            .WithOrigins(
                "http://localhost:4200",
                "https://localhost:4200"
            )
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials();
    });
});

// ---------------------------------------------------------
// SERVICES
// ---------------------------------------------------------

builder.Services.AddHttpContextAccessor();

builder.Services.AddControllers();

// ---------------------------------------------------------
// OPENAPI + JWT BEARER CONFIGURATION
// ---------------------------------------------------------

builder.Services.AddOpenApi(options =>
{
    // Register JWT Bearer security scheme.
    options.AddDocumentTransformer((document, context, cancellationToken) =>
    {
        document.Components ??= new OpenApiComponents();

        document.Components.SecuritySchemes ??=
            new Dictionary<string, IOpenApiSecurityScheme>();

        document.Components.SecuritySchemes["Bearer"] =
            new OpenApiSecurityScheme
            {
                Type = SecuritySchemeType.Http,
                Scheme = "bearer",
                BearerFormat = "JWT",
                Description = "Enter your JWT access token."
            };

        return Task.CompletedTask;
    });

    // Apply security only to endpoints having [Authorize].
    options.AddOperationTransformer((operation, context, cancellationToken) =>
    {
        var requiresAuthorization =
            context.Description.ActionDescriptor.EndpointMetadata
                .OfType<IAuthorizeData>()
                .Any();

        if (!requiresAuthorization)
            return Task.CompletedTask;

        operation.Security ??= [];

        operation.Security.Add(
            new OpenApiSecurityRequirement
            {
                [new OpenApiSecuritySchemeReference(
                    "Bearer",
                    context.Document)] = []
            });

        return Task.CompletedTask;
    });
});

// ---------------------------------------------------------
// AUTOMAPPER
// ---------------------------------------------------------

builder.Services.AddAutoMapper(
    cfg => { },
    typeof(TenantUserMappingProfile));

// ---------------------------------------------------------
// AUTHENTICATION
// ---------------------------------------------------------

builder.Services.AddErpAuthentication(builder.Configuration);

builder.Services.AddSingleton<JwtTokenGenerator>();
builder.Services.AddSingleton<RefreshTokenGenerator>();

builder.Services.AddScoped<IOtpService, OtpService>();
builder.Services.AddScoped<IOtpDeliveryProvider, OtpDeliveryProvider>();
builder.Services.AddScoped<ITokenService, TokenService>();
builder.Services.AddScoped<IAuthService, AuthService>();

// ---------------------------------------------------------
// DATABASE
// ---------------------------------------------------------

builder.Services.AddSingleton<IDbConnectionFactory, SqlConnectionFactory>();

builder.Services.AddScoped<IDbConnectionManager, DbConnectionManager>();
builder.Services.AddScoped<ITransaction, Transaction>();

// ---------------------------------------------------------
// BUSINESS SERVICES
// ---------------------------------------------------------

builder.Services.AddScoped<ITenantContext, TenantContext>();
builder.Services.AddScoped<IFileStorageService, LocalFileStorageService>();

builder.Services.AddScoped<ITenantService, TenantService>();
builder.Services.AddScoped<ITenantUserService, TenantUserService>();
builder.Services.AddScoped<ICategoryService, CategoryService>();
builder.Services.AddScoped<IMarginDataService, MarginDataService>();
builder.Services.AddScoped<IProductInventoryService, ProductInventoryService>();
builder.Services.AddScoped<IProductService, ProductService>();

// ---------------------------------------------------------
// REPOSITORIES
// ---------------------------------------------------------

builder.Services.AddScoped<IProductRepository, ProductRepository>();
builder.Services.AddScoped<IStocksRepository, StocksRepository>();
builder.Services.AddScoped<IBatchRepository, BatchRepository>();
builder.Services.AddScoped<ICategoryRepository, CategoryRepository>();
builder.Services.AddScoped<ITenantRepository, TenantRepository>();
builder.Services.AddScoped<ITenantUserRepository, TenantUserRepository>();
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<IMarginDataRepository, MarginDataRepository>();
builder.Services.AddScoped<IProductUnitConversionRepository, ProductUnitConversionRepository>();
builder.Services.AddScoped<IBillingLogRepository, BillingLogRepository>();
builder.Services.AddScoped<IAuthRepository, AuthRepository>();

// ---------------------------------------------------------
// BUILD APPLICATION
// ---------------------------------------------------------

var app = builder.Build();

// ---------------------------------------------------------
// MIDDLEWARE
// ---------------------------------------------------------

if (app.Environment.IsDevelopment())
{
    // Database migration
    var connectionString =
        app.Configuration.GetConnectionString("DefaultConnection");

    DatabaseMigrator.Migrate(connectionString);

    // OpenAPI document
    app.MapOpenApi();

    // Swagger UI
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint(
            "/openapi/v1.json",
            "ErpIntegeration Api V1");

        options.DocumentTitle = "ErpIntegeration Api";
    });

    app.MapGet("/", () => Results.Redirect("/swagger"))
        .ExcludeFromDescription();
}

app.UseHttpsRedirection();

app.UseStaticFiles();

app.UseCors("AllowAngularApp");

app.UseAuthentication();

app.UseAuthorization();

app.MapControllers();

app.Run();
