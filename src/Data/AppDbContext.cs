using BdoOptimizer.Models;
using Microsoft.EntityFrameworkCore;

namespace BdoOptimizer.Data;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Item> Items => Set<Item>();

    public DbSet<Recipe> Recipes => Set<Recipe>();

    public DbSet<RecipeIngredient> RecipeIngredients => Set<RecipeIngredient>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Item>(entity =>
        {
            entity.HasKey(item => item.Id);
            entity.Property(item => item.Name).HasMaxLength(200).IsRequired();
            entity.Property(item => item.Description).HasMaxLength(2000);
            entity.Property(item => item.Price).IsRequired();
        });

        modelBuilder.Entity<Recipe>(entity =>
        {
            entity.HasKey(recipe => recipe.Id);
            entity.HasOne(recipe => recipe.OutputItem)
                .WithMany(item => item.Recipes)
                .HasForeignKey(recipe => recipe.OutputItemId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<RecipeIngredient>(entity =>
        {
            entity.HasKey(ingredient => new { ingredient.RecipeId, ingredient.ItemId });
            entity.HasOne(ingredient => ingredient.Recipe)
                .WithMany(recipe => recipe.Ingredients)
                .HasForeignKey(ingredient => ingredient.RecipeId);
            entity.HasOne(ingredient => ingredient.Item)
                .WithMany(item => item.RecipeIngredients)
                .HasForeignKey(ingredient => ingredient.ItemId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
