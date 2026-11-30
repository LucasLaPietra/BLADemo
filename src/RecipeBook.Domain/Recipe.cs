namespace RecipeBook.Domain;

public record RecipeInput(string Title, string Description, string Ingredients, string Instructions, string Category, int PrepMinutes, int Servings);
public class RuleException(string message) : Exception(message);

public sealed class Recipe
{
    public Guid Id { get; private set; }
    public Guid OwnerId { get; private set; }
    public string Title { get; private set; } = "";
    public string Description { get; private set; } = "";
    public string Ingredients { get; private set; } = "";
    public string Instructions { get; private set; } = "";
    public string Category { get; private set; } = "";
    public int PrepMinutes { get; private set; }
    public int Servings { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public static readonly IReadOnlyList<string> Categories = ["Breakfast", "Lunch", "Dinner", "Dessert", "Snack"];

    private Recipe() { }
    public static Recipe Create(Guid ownerId, RecipeInput input)
    {
        if (ownerId == Guid.Empty) throw new RuleException("A recipe needs an owner.");
        var recipe = new Recipe { Id = Guid.NewGuid(), OwnerId = ownerId, CreatedAt = DateTime.UtcNow };
        recipe.Update(input);
        return recipe;
    }

    public void Update(RecipeInput input)
    {
        Check(input.Title, 100, "Title");
        Check(input.Description, 500, "Description");
        Check(input.Ingredients, 5000, "Ingredients");
        Check(input.Instructions, 10000, "Instructions");
        if (!Categories.Contains(input.Category)) throw new RuleException("Choose a valid category.");
        if (input.PrepMinutes is < 1 or > 1440) throw new RuleException("Preparation time must be 1–1440 minutes.");
        if (input.Servings is < 1 or > 100) throw new RuleException("Servings must be 1–100.");
        Title = input.Title.Trim(); Description = input.Description.Trim();
        Ingredients = input.Ingredients.Trim(); Instructions = input.Instructions.Trim();
        Category = input.Category; PrepMinutes = input.PrepMinutes; Servings = input.Servings;
    }

    private static void Check(string? value, int max, string field)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Trim().Length > max)
            throw new RuleException($"{field} is required and must be at most {max} characters.");
    }
}
