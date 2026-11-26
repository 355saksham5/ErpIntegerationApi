using ErpIntegerationApi.Infrastructure.Database;
using ErpIntegerationApi.Repository;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddSingleton<IDbConnectionFactory,SqlConnectionFactory>();
builder.Services.AddScoped<IDbConnectionManager,DbConnectionManager>();
builder.Services.AddScoped<IProductRepository, ProductRepository>();

builder.Services.AddControllers();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    // Data Migration is disabled for now. Uncomment the following lines to enable it.
    //var connectionString = app.Configuration.GetConnectionString("DefaultConnection");
    //DatabaseMigrator.Migrate(connectionString);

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
