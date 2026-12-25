using MapsAndWeatherMVC.Models;
using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;

namespace MapsAndWeatherMVC.Controllers
{
    public class HomeController(ILogger<HomeController> logger, IConfiguration configuration) : Controller
    {
        public IActionResult Index()
        {
            string? key = configuration["GoogleAPIKey"];
            if (string.IsNullOrWhiteSpace(key))
            {
                throw new Exception("GoogleAPIKey is not configured");
            }
            ViewBag.Key = key;
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
