using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using RecipeBook.Application;
using RecipeBook.Domain;
using RecipeBook.Infrastructure;
using Microsoft.Extensions.Logging.Abstractions;

namespace RecipeBook.Tests;

public class PersistenceTests
{
    private static UnitOfWork Work(RecipeDbContext db) => new(db, NullLogger<UnitOfWork>.Instance);
    [Fact]
    public async Task Repository_add_only_stages_changes_until_commit()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<RecipeDbContext>().UseSqlite(connection).Options;
        await using var db = new RecipeDbContext(options);
        await db.Database.EnsureCreatedAsync();
        await new UserRepository(db).Add(User.Create("Cook", "staged@example.com", "hash"));
        await using var observer = new RecipeDbContext(options);
        Assert.Empty(await observer.Users.ToListAsync());
    }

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
            await Work(db).SaveChangesAsync();
        }
        await using (var db = new RecipeDbContext(options))
        {
            Assert.Equal(user.Id, (await new UserRepository(db).FindByEmail(user.Email))!.Id);
            var repository = new RecipeRepository(db);
            var loaded = (await repository.Get(recipe.Id))!;
            loaded.Update(RecipeTests.Valid with { Title = "Stored update" });
            await Work(db).SaveChangesAsync();
        }
        await using (var db = new RecipeDbContext(options))
        {
            var repository = new RecipeRepository(db);
            Assert.Equal("Stored update", (await repository.Get(recipe.Id))!.Title);
            Assert.Single(await repository.List("LEMON", "Dinner"));
            Assert.Empty(await repository.List("LEMON", "Lunch"));
            await repository.Delete((await repository.Get(recipe.Id))!);
            await Work(db).SaveChangesAsync();
            Assert.Null(await repository.Get(recipe.Id));
            await new UserRepository(db).Add(User.Create("Another", user.Email, "hash"));
            await Assert.ThrowsAsync<ConflictException>(() => Work(db).SaveChangesAsync());
            await repository.Add(Recipe.Create(Guid.NewGuid(), RecipeTests.Valid));
            await Assert.ThrowsAsync<DbUpdateException>(() => Work(db).SaveChangesAsync());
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
        await DemoSeed.Run(Work(db), passwords);
        await DemoSeed.Run(Work(db), passwords);
        Assert.Equal(6, await db.Recipes.CountAsync());
        var user = await db.Users.SingleAsync();
        Assert.NotEqual("RecipeBook123!", user.PasswordHash);
        Assert.True(passwords.Verify(user.PasswordHash, "RecipeBook123!"));
        Assert.False(passwords.Verify(user.PasswordHash, "wrong"));
        Assert.NotEqual(passwords.Hash("same password"), passwords.Hash("same password"));
    }

    [Fact]
    public async Task Unit_of_work_commits_both_repositories_together()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<RecipeDbContext>().UseSqlite(connection).Options;
        await using var db = new RecipeDbContext(options);
        await db.Database.EnsureCreatedAsync();
        var work = Work(db);
        var user = User.Create("Cook", "commit@example.com", "hash");
        await work.Users.Add(user);
        await work.Recipes.Add(Recipe.Create(user.Id, RecipeTests.Valid));
        await using var observer = new RecipeDbContext(options);
        Assert.Equal(0, await observer.Users.CountAsync());
        Assert.Equal(0, await observer.Recipes.CountAsync());
        Assert.Equal(2, await work.SaveChangesAsync());
        Assert.Equal(1, await observer.Users.CountAsync());
        Assert.Equal(1, await observer.Recipes.CountAsync());
    }

    [Fact]
    public async Task Failed_batch_rolls_back_every_write_and_discards_pending_changes()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<RecipeDbContext>().UseSqlite(connection).Options;
        await using var db = new RecipeDbContext(options);
        await db.Database.EnsureCreatedAsync();
        var work = Work(db);
        var user = User.Create("Cook", "rollback@example.com", "hash");
        await work.Users.Add(user);
        await work.Recipes.Add(Recipe.Create(user.Id, RecipeTests.Valid));
        await work.Recipes.Add(Recipe.Create(Guid.NewGuid(), RecipeTests.Valid));
        await Assert.ThrowsAsync<DbUpdateException>(() => work.SaveChangesAsync());
        await using var observer = new RecipeDbContext(options);
        Assert.Empty(await observer.Users.ToListAsync());
        Assert.Empty(await observer.Recipes.ToListAsync());
        Assert.Equal(0, await work.SaveChangesAsync());
    }

    [Fact]
    public async Task Disposing_a_scope_without_commit_leaves_no_data()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<RecipeDbContext>().UseSqlite(connection).Options;
        await using (var db = new RecipeDbContext(options))
        {
            await db.Database.EnsureCreatedAsync();
            await Work(db).Users.Add(User.Create("Cook", "abandoned@example.com", "hash"));
        }
        await using var observer = new RecipeDbContext(options);
        Assert.Empty(await observer.Users.ToListAsync());
    }
}
