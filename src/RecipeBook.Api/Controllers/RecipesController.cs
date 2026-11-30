using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RecipeBook.Application;
using RecipeBook.Domain;

namespace RecipeBook.Api.Controllers;

[ApiController, Route("api/recipes")]
public sealed class RecipesController(RecipeService service) : ControllerBase
{
    private Guid OwnerId => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    [HttpGet]
    public async Task<IActionResult> List([FromQuery] string? search, [FromQuery] string? category) => Ok(await service.List(search, category));
    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid id) => Ok(await service.Get(id));
    [HttpPost, Authorize, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(RecipeInput input)
    {
        var recipe = await service.Create(OwnerId, input);
        return CreatedAtAction(nameof(Get), new { id = recipe.Id }, recipe);
    }
    [HttpPut("{id:guid}"), Authorize, ValidateAntiForgeryToken]
    public async Task<IActionResult> Update(Guid id, RecipeInput input) => Ok(await service.Update(id, OwnerId, input));
    [HttpDelete("{id:guid}"), Authorize, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(Guid id) { await service.Delete(id, OwnerId); return NoContent(); }
}
