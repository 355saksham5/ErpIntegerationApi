using ErpIntegerationApi.Infrastructure.Database;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddScoped<IDbConnectionFactory, SqlConnectionFactory>();
builder.Services.AddControllers();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    var connectionString = app.Configuration.GetConnectionString("DefaultConnection");
    DatabaseMigrator.Migrate(connectionString);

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
