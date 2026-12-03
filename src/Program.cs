using BdoOptimizer.Data;
using BdoOptimizer.Models;
using BdoOptimizer.Services;
using BdoOptimizer.Source;
using BdoOptimizer.Source.Garmoth;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' is not configured.");

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(connectionString));
builder.Services.AddScoped<IItemService, ItemService>();
builder.Services.AddControllers();
builder.Services.Configure<GarmothOptions>(builder.Configuration.GetSection("Garmoth"));
builder.Services.AddHttpClient<IMarketSource, GarmothMarketSource>((services, client) =>
{
    var options = services.GetRequiredService<IOptions<GarmothOptions>>().Value;
    client.BaseAddress = new Uri(options.BaseUrl);
    client.Timeout = TimeSpan.FromSeconds(60);
    client.DefaultRequestHeaders.UserAgent.ParseAdd("BdoOptimizer/1.0");
});
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

app.MapGet("/", () => "Hello, World!");

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

await using (var scope = app.Services.CreateAsyncScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.EnsureCreatedAsync();
}

app.MapControllers();

app.Run();
