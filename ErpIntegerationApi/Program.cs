using ErpIntegerationApi.Business;
using ErpIntegerationApi.Business.Authentication;
using ErpIntegerationApi.Extension;
using ErpIntegerationApi.Infrastructure.Authentication;
using ErpIntegerationApi.Infrastructure.Database;
using ErpIntegerationApi.Infrastructure.Storage;
using ErpIntegerationApi.MapperProfiles;
using ErpIntegerationApi.Models.Configuration;
using ErpIntegerationApi.Models.Dtos;
using ErpIntegerationApi.Models.Internal;
using ErpIntegerationApi.Repository;

using Microsoft.AspNetCore.Authorization;
using Microsoft.OpenApi;

var builder = WebApplication.CreateBuilder(args);

// ---------------------------------------------------------
// REGISTER DAPPER TYPE HANDLERS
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
                "https://products-ui.lemonmushroom-889dee08.malaysiawest.azurecontainerapps.io",
                "http://products-ui.lemonmushroom-889dee08.malaysiawest.azurecontainerapps.io/"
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

// ---------------------------------------------------------
// WHATSAPP CONFIGURATION
// ---------------------------------------------------------

builder.Services
    .AddOptions<WhatsappOptions>()
    .Bind(builder.Configuration.GetSection(WhatsappOptions.SectionName))
    .Validate(
        options =>
        {
            try
            {
                options.Validate();
                return true;
            }
            catch (InvalidOperationException)
            {
                return false;
            }
        },
        "WhatsApp configuration is incomplete. Check your WhatsApp settings.")
    .ValidateOnStart();

// Register HttpClient factory for WhatsApp Cloud API.
builder.Services.AddHttpClient();

// ---------------------------------------------------------
// GEMINI AI CONFIGURATION
// ---------------------------------------------------------

builder.Services.Configure<GeminiOptions>(
    builder.Configuration.GetSection(GeminiOptions.SectionName));

builder.Services.Configure<BillProductMatchingOptions>(
    builder.Configuration.GetSection(
        BillProductMatchingOptions.SectionName));

// Gemini for semantic product matching.
builder.Services.AddHttpClient<ILlmClient, GeminiLlmClient>(
    (serviceProvider, client) =>
    {
        var options = serviceProvider
            .GetRequiredService<
                Microsoft.Extensions.Options.IOptions<GeminiOptions>>()
            .Value;

        client.Timeout = TimeSpan.FromSeconds(
            Math.Clamp(options.TimeoutSeconds, 10, 180));
    });

// Gemini for supplier invoice document extraction.
builder.Services.AddHttpClient<
    IBillDocumentLlmClient,
    GeminiBillDocumentLlmClient>(
    (serviceProvider, client) =>
    {
        var options = serviceProvider
            .GetRequiredService<
                Microsoft.Extensions.Options.IOptions<GeminiOptions>>()
            .Value;

        client.Timeout = TimeSpan.FromSeconds(
            Math.Clamp(options.TimeoutSeconds, 10, 180));
    });

// ---------------------------------------------------------
// CONTROLLERS
// ---------------------------------------------------------

builder.Services.AddControllers();

// ---------------------------------------------------------
// OPENAPI + JWT BEARER CONFIGURATION
// ---------------------------------------------------------

builder.Services.AddOpenApi(options =>
{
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
builder.Services.AddScoped<IFileStorageService, AzureBlobFileStorageService>();

builder.Services.AddScoped<ITenantService, TenantService>();
builder.Services.AddScoped<ITenantUserService, TenantUserService>();
builder.Services.AddScoped<ICategoryService, CategoryService>();
builder.Services.AddScoped<IMarginDataService, MarginDataService>();
builder.Services.AddScoped<IProductInventoryService, ProductInventoryService>();
builder.Services.AddScoped<IProductService, ProductService>();

builder.Services.AddScoped<IBillProductMatcher, BillProductMatcher>();
builder.Services.AddScoped<IBillDocumentExtractor, BillDocumentExtractor>();
builder.Services.AddScoped<IBillImportService, BillImportService>();
builder.Services.AddScoped<ISalesBillingService, SalesBillingService>();
builder.Services.AddScoped<IVoiceBillInterpretationService, VoiceBillInterpretationService>();
builder.Services.AddScoped<IVoiceBillMatchingService, VoiceBillMatchingService>();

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
builder.Services.AddScoped<IBillImportDraftRepository, BillImportDraftRepository>();
builder.Services.AddScoped<ITenantBillSequenceRepository, TenantBillSequenceRepository>();

// ---------------------------------------------------------
// BUILD APPLICATION
// ---------------------------------------------------------

var app = builder.Build();

// ---------------------------------------------------------
// MIDDLEWARE
// ---------------------------------------------------------

var connectionString =
    app.Configuration.GetConnectionString("DefaultConnection");

DatabaseMigrator.Migrate(connectionString);

app.MapOpenApi();

app.UseSwaggerUI(options =>
{
    options.SwaggerEndpoint(
        "/openapi/v1.json",
        "ErpIntegeration Api V1");

    options.DocumentTitle = "ErpIntegeration Api";
});

app.MapGet("/", () => Results.Redirect("/swagger"))
    .ExcludeFromDescription();

app.UseHttpsRedirection();

app.UseStaticFiles();

app.UseCors("AllowAngularApp");

app.UseAuthentication();

app.UseAuthorization();

app.MapControllers();

app.Run();
