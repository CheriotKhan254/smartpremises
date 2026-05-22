using Microsoft.AspNetCore.Mvc;
using SmartPremises.Web.Models;
using System.Text.Json;

namespace SmartPremises.Web.Controllers
{
    public class DashboardController : Controller
    {
        private readonly IHttpClientFactory _httpClientFactory;

        public DashboardController(IHttpClientFactory httpClientFactory)
        {
            _httpClientFactory = httpClientFactory;
        }

        public async Task<IActionResult> Index()
        {
            try
            {
                var client = _httpClientFactory.CreateClient();
                var response = await client.GetAsync("http://localhost:5088/api/devices");

                if (!response.IsSuccessStatusCode)
                    return View(new List<DeviceViewModel>());

                var json = await response.Content.ReadAsStringAsync();

                var devices = JsonSerializer.Deserialize<List<DeviceViewModel>>(
                    json,
                    new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

                return View(devices ?? new List<DeviceViewModel>());
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.Message);
                return View(new List<DeviceViewModel>());
            }
        }
    }
}