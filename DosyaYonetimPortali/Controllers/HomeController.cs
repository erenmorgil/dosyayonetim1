using Microsoft.AspNetCore.Mvc;

namespace DosyaYonetimPortali.Controllers;

public class HomeController : Controller
{
    public IActionResult Index() => View();

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error() => View();

    // 404, 403 vb. durum kodları için (Program.cs > UseStatusCodePagesWithReExecute)
    public IActionResult HttpStatus(int code = 500)
    {
        ViewData["Code"] = code;
        return View();
    }
}
