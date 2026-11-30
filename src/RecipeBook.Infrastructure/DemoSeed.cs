using RecipeBook.Application;
using RecipeBook.Domain;

namespace RecipeBook.Infrastructure;

public static class DemoSeed
{
    public static async Task Run(IUnitOfWork unitOfWork, IPasswordService passwords)
    {
        if (await unitOfWork.Users.FindByEmail("demo@recipebook.local") is not null) return;
        var user = User.Create("Alex Morgan", "demo@recipebook.local", passwords.Hash("RecipeBook123!"));
        await unitOfWork.Users.Add(user);
        RecipeInput[] recipes = [
            new("Lemon & basil pasta", "A little sunshine in a bowl. Silky lemon sauce, fresh basil, and a generous snowfall of parmesan.", "250 g spaghetti\n1 lemon, zest and juice\n40 g parmesan\n2 tbsp olive oil\nA handful of fresh basil\nSalt and black pepper", "1. Cook spaghetti in well-salted water until al dente. Reserve a mug of cooking water.\n2. Warm olive oil and lemon zest in a pan. Add pasta and a splash of its water.\n3. Toss with lemon juice and parmesan until glossy. Finish with basil and black pepper.", "Dinner", 20, 2),
            new("Slow Sunday pancakes", "Golden edges, fluffy middles, and absolutely no reason to rush. Best shared over a second cup of coffee.", "150 g flour\n1 tbsp sugar\n1 tsp baking powder\n1 egg\n180 ml milk\n1 tbsp melted butter\nBerries and maple syrup", "1. Whisk flour, sugar, and baking powder.\n2. Stir in egg, milk, and melted butter until just combined. Rest for 5 minutes.\n3. Cook small ladles of batter in a warm buttered pan. Flip when bubbles appear.\n4. Serve with berries and maple syrup.", "Breakfast", 25, 3),
            new("Roasted chickpea bowl", "Crunchy chickpeas meet cool cucumber and a creamy tahini drizzle. Your lunch break just got better.", "400 g canned chickpeas, drained\n1 tsp paprika\n1 tbsp olive oil\n100 g cooked quinoa\n1 cucumber\n2 tbsp tahini\n1 tbsp lemon juice", "1. Heat the oven to 200°C. Toss chickpeas with oil and paprika; roast for 20 minutes.\n2. Slice cucumber and divide quinoa between bowls.\n3. Mix tahini with lemon juice and enough water to drizzle.\n4. Add chickpeas and cucumber to the bowls and spoon over the dressing.", "Lunch", 30, 2),
            new("Dark chocolate cookies", "Soft in the center with crisp edges and pockets of melted chocolate. Make a batch for someone you love.", "110 g softened butter\n100 g brown sugar\n1 egg\n160 g flour\n1/2 tsp baking soda\n120 g dark chocolate, chopped", "1. Heat oven to 180°C. Beat butter and sugar until creamy, then add egg.\n2. Fold in flour and baking soda, followed by chocolate.\n3. Place spoonfuls on a lined tray with room to spread.\n4. Bake 10–12 minutes; cool on the tray before serving.", "Dessert", 25, 12),
            new("Avocado garden toast", "A crisp slice, a creamy avocado, and whatever fresh herbs are on the windowsill.", "2 slices sourdough\n1 ripe avocado\n6 cherry tomatoes\n1 tsp lemon juice\nFresh herbs\nSalt and chili flakes", "1. Toast the sourdough.\n2. Mash avocado with lemon juice and salt.\n3. Spread over toast. Top with halved tomatoes, herbs, and chili flakes.", "Breakfast", 10, 2),
            new("Honey yogurt & berries", "An everyday treat with juicy berries, toasted oats, and a golden ribbon of honey.", "300 g Greek yogurt\n150 g mixed berries\n3 tbsp rolled oats\n2 tsp honey", "1. Toast oats in a dry pan until fragrant. Let cool.\n2. Spoon yogurt into bowls and top with berries.\n3. Scatter with oats and drizzle with honey.", "Snack", 5, 2)
        ];
        foreach (var input in recipes)
            await unitOfWork.Recipes.Add(Recipe.Create(user.Id, input));
        await unitOfWork.SaveChangesAsync();
    }
}
