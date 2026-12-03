using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using TechXpress.Web.Models;

namespace TechXpress.Web.Controllers;

public class HomeController : Controller
{
    // The product list is the home page.
    public IActionResult Index() => RedirectToAction("Index", "Products");

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error() =>
        View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
}
