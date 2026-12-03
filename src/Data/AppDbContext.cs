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
            entity.Property(item => item.Id).ValueGeneratedNever();
            entity.Property(item => item.Name).HasMaxLength(200).IsRequired();
            entity.Property(item => item.Description).HasMaxLength(2000);
            entity.HasIndex(item => item.Name);
        });

        modelBuilder.Entity<Recipe>(entity =>
        {
            entity.HasKey(recipe => recipe.Id);
            entity.Property(recipe => recipe.Name).HasMaxLength(200).IsRequired();
            entity.HasIndex(recipe => recipe.Name);
            entity.HasIndex(recipe => recipe.OutputItemId);
            entity.ToTable(table => table.HasCheckConstraint(
                "CK_Recipes_OutputQuantity_Positive", "\"OutputQuantity\" > 0"));
            entity.HasOne(recipe => recipe.OutputItem)
                .WithMany(item => item.Recipes)
                .HasForeignKey(recipe => recipe.OutputItemId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<RecipeIngredient>(entity =>
        {
            entity.HasKey(ingredient => new { ingredient.RecipeId, ingredient.ItemId });
            entity.ToTable(table => table.HasCheckConstraint(
                "CK_RecipeIngredients_Quantity_Positive", "\"Quantity\" > 0"));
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
