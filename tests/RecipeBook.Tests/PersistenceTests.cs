using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using RecipeBook.Application;
using RecipeBook.Domain;
using RecipeBook.Infrastructure;

namespace RecipeBook.Tests;

public class PersistenceTests
{
    [Fact]
    public async Task Sqlite_persists_users_and_recipe_changes_across_contexts()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<RecipeDbContext>().UseSqlite(connection).Options;
        var user = User.Create("Cook", "cook@example.com", "hashed");
        var recipe = Recipe.Create(user.Id, RecipeTests.Valid);
        await using (var db = new RecipeDbContext(options))
        {
            await db.Database.EnsureCreatedAsync();
            await new UserRepository(db).Add(user);
            await new RecipeRepository(db).Add(recipe);
        }
        await using (var db = new RecipeDbContext(options))
        {
            Assert.Equal(user.Id, (await new UserRepository(db).FindByEmail(user.Email))!.Id);
            var repository = new RecipeRepository(db);
            var loaded = (await repository.Get(recipe.Id))!;
            loaded.Update(RecipeTests.Valid with { Title = "Stored update" });
            await repository.Save();
        }
        await using (var db = new RecipeDbContext(options))
        {
            var repository = new RecipeRepository(db);
            Assert.Equal("Stored update", (await repository.Get(recipe.Id))!.Title);
            Assert.Single(await repository.List("LEMON", "Dinner"));
            Assert.Empty(await repository.List("LEMON", "Lunch"));
            await repository.Delete((await repository.Get(recipe.Id))!);
            Assert.Null(await repository.Get(recipe.Id));
            await Assert.ThrowsAsync<ConflictException>(() => new UserRepository(db).Add(User.Create("Another", user.Email, "hash")));
            await Assert.ThrowsAsync<DbUpdateException>(() => repository.Add(Recipe.Create(Guid.NewGuid(), RecipeTests.Valid)));
        }
    }

    [Fact]
    public async Task Demo_seed_is_idempotent_and_password_is_hashed()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var db = new RecipeDbContext(new DbContextOptionsBuilder<RecipeDbContext>().UseSqlite(connection).Options);
        await db.Database.EnsureCreatedAsync();
        var passwords = new PasswordService();
        await DemoSeed.Run(db, passwords);
        await DemoSeed.Run(db, passwords);
        Assert.Equal(6, await db.Recipes.CountAsync());
        var user = await db.Users.SingleAsync();
        Assert.NotEqual("RecipeBook123!", user.PasswordHash);
        Assert.True(passwords.Verify(user.PasswordHash, "RecipeBook123!"));
        Assert.False(passwords.Verify(user.PasswordHash, "wrong"));
        Assert.NotEqual(passwords.Hash("same password"), passwords.Hash("same password"));
    }
}
