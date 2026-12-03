using BdoOptimizer.Data;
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
builder.Services.AddScoped<IRecipeService, RecipeService>();
builder.Services.AddScoped<IMarketSyncService, MarketSyncService>();
builder.Services.AddControllers();
builder.Services.AddProblemDetails();
builder.Services.Configure<GarmothOptions>(builder.Configuration.GetSection("Garmoth"));
builder.Services.AddHttpClient<GarmothMarketSource>((services, client) =>
{
    var options = services.GetRequiredService<IOptions<GarmothOptions>>().Value;
    client.BaseAddress = new Uri(options.BaseUrl);
    client.Timeout = TimeSpan.FromSeconds(60);
    client.DefaultRequestHeaders.UserAgent.ParseAdd("BdoOptimizer/1.0");
});
builder.Services.AddSingleton<FileMarketSource>(services =>
{
    var filePath = builder.Configuration["Market:FilePath"] ?? "market.json";
    var fullPath = Path.GetFullPath(filePath, builder.Environment.ContentRootPath);
    return ActivatorUtilities.CreateInstance<FileMarketSource>(services, fullPath);
});
builder.Services.AddScoped<IMarketSource>(services =>
{
    var source = builder.Configuration["Market:Source"] ?? "File";
    return source switch
    {
        "File" => services.GetRequiredService<FileMarketSource>(),
        "Garmoth" => services.GetRequiredService<GarmothMarketSource>(),
        _ => throw new InvalidOperationException(
            $"Unknown market source '{source}'. Supported values are 'File' and 'Garmoth'.")
    };
});
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

app.UseExceptionHandler();
app.MapGet("/", () => "Hello, World!");

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

await using (var scope = app.Services.CreateAsyncScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.MigrateAsync();
}

app.MapControllers();

app.Run();
