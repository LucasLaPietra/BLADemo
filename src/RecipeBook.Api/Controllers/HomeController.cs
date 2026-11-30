using Microsoft.AspNetCore.Mvc;
namespace RecipeBook.Api.Controllers;
public sealed class HomeController : Controller
{
    [HttpGet("/about")]
    public IActionResult About() => View();
}
