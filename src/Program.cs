using BdoOptimizer.Data;
using BdoOptimizer.Models;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' is not configured.");

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(connectionString));

var app = builder.Build();

app.MapGet("/", () => "Hello, World!");

await using (var scope = app.Services.CreateAsyncScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.EnsureCreatedAsync();
}

var items = app.MapGroup("/api/items");

items.MapGet("/", async (AppDbContext db, CancellationToken cancellationToken) =>
    Results.Ok(await db.Items.AsNoTracking().OrderBy(item => item.Id).ToListAsync(cancellationToken)));

items.MapGet("/{id:int}", async (int id, AppDbContext db, CancellationToken cancellationToken) =>
{
    var item = await db.Items.AsNoTracking().FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
    return item is null ? Results.NotFound() : Results.Ok(item);
});

items.MapPost("/", async (CreateItemRequest request, AppDbContext db, CancellationToken cancellationToken) =>
{
    if (string.IsNullOrWhiteSpace(request.Name))
    {
        return Results.ValidationProblem(new Dictionary<string, string[]>
        {
            [nameof(request.Name)] = ["Name is required."]
        });
    }

    var item = new Item
    {
        Name = request.Name.Trim(),
        Description = request.Description?.Trim()
    };

    db.Items.Add(item);
    await db.SaveChangesAsync(cancellationToken);

    return Results.Created($"/api/items/{item.Id}", item);
});

items.MapPut("/{id:int}", async (int id, UpdateItemRequest request, AppDbContext db, CancellationToken cancellationToken) =>
{
    if (string.IsNullOrWhiteSpace(request.Name))
    {
        return Results.ValidationProblem(new Dictionary<string, string[]>
        {
            [nameof(request.Name)] = ["Name is required."]
        });
    }

    var item = await db.Items.FindAsync([id], cancellationToken);
    if (item is null)
    {
        return Results.NotFound();
    }

    item.Name = request.Name.Trim();
    item.Description = request.Description?.Trim();
    await db.SaveChangesAsync(cancellationToken);

    return Results.Ok(item);
});

items.MapDelete("/{id:int}", async (int id, AppDbContext db, CancellationToken cancellationToken) =>
{
    var item = await db.Items.FindAsync([id], cancellationToken);
    if (item is null)
    {
        return Results.NotFound();
    }

    db.Items.Remove(item);
    await db.SaveChangesAsync(cancellationToken);

    return Results.NoContent();
});

app.Run();

public sealed record CreateItemRequest(string? Name, string? Description);

public sealed record UpdateItemRequest(string? Name, string? Description);
