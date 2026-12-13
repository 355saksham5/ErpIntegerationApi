using ErpIntegerationApi.Business;
using ErpIntegerationApi.Infrastructure.Database;
using ErpIntegerationApi.MapperProfiles;
using ErpIntegerationApi.Repository;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddHttpContextAccessor();

// In new version of Automapper we need not all profile, adding one profile is enough,
// it will scan all the profiles in the assembly and add them to the configuration.
builder.Services.AddAutoMapper(cfg => { },
    typeof(TenantUserMappingProfile));

builder.Services.AddSingleton<IDbConnectionFactory,SqlConnectionFactory>();

builder.Services.AddScoped<IDbConnectionManager, DbConnectionManager>();
builder.Services.AddScoped<ITransaction, Transaction>();
builder.Services.AddScoped<ITenantContext, TenantContext>();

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

builder.Services.AddControllers();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    // Data Migration is disabled for now. Uncomment the following lines to enable it.
    // var connectionString = app.Configuration.GetConnectionString("DefaultConnection");
    // DatabaseMigrator.Migrate(connectionString);

    app.MapOpenApi();
    app.UseSwaggerUI(o => 
    {
        o.SwaggerEndpoint("/openapi/v1.json", "ErpIntegeration Api V1");
        o.DocumentTitle = "ErpIntegeration Api";
    });
    app.MapGet("/", () => Results.Redirect("/swagger")).ExcludeFromDescription();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
