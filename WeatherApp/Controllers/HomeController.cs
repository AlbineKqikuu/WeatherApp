using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using WeatherApp.Models;

namespace WeatherApp.Controllers;

public class HomeController : Controller
{
    private readonly ILogger<HomeController> _logger;

    public HomeController(ILogger<HomeController> logger)
    {
        _logger = logger;
    }

    public IActionResult Index()
    {
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> Index(string city)
    {
        if (string.IsNullOrWhiteSpace(city))
            return View();

        var model = new WeatherViewModel { City = city };
        try
        {
            using var http = new HttpClient();
            // Step 1: Get coordinates from Nominatim
            var nominatimUrl = $"https://nominatim.openstreetmap.org/search?format=json&q={Uri.EscapeDataString(city)}";
            http.DefaultRequestHeaders.UserAgent.ParseAdd("WeatherApp/1.0"); // Nominatim requires a User-Agent
            var geoResp = await http.GetAsync(nominatimUrl);
            if (!geoResp.IsSuccessStatusCode)
            {
                model.Error = "City not found.";
                return View(model);
            }
            var geoJson = await geoResp.Content.ReadAsStringAsync();
            var geoDoc = System.Text.Json.JsonDocument.Parse(geoJson);
            if (geoDoc.RootElement.GetArrayLength() == 0)
            {
                model.Error = "City not found.";
                return View(model);
            }
            var geo = geoDoc.RootElement[0];
            var lat = geo.GetProperty("lat").GetString();
            var lon = geo.GetProperty("lon").GetString();
            model.City = geo.GetProperty("display_name").GetString()?.Split(',')[0];
            model.Country = geo.GetProperty("display_name").GetString()?.Split(',')[^1].Trim();
            // Step 2: Get weather from Open-Meteo
            var meteoUrl = $"https://api.open-meteo.com/v1/forecast?latitude={lat}&longitude={lon}&current_weather=true";
            var meteoResp = await http.GetAsync(meteoUrl);
            if (!meteoResp.IsSuccessStatusCode)
            {
                model.Error = "Weather data not found.";
                return View(model);
            }
            var meteoJson = await meteoResp.Content.ReadAsStringAsync();
            var meteoDoc = System.Text.Json.JsonDocument.Parse(meteoJson);
            var current = meteoDoc.RootElement.GetProperty("current_weather");
            model.Temperature = current.GetProperty("temperature").GetDouble();
            model.WindSpeed = current.GetProperty("windspeed").GetDouble();
            model.WeatherCode = current.GetProperty("weathercode").GetInt32();
            model.Date = DateTime.Parse(current.GetProperty("time").GetString());
            model.WeatherDescription = WeatherCodeToDescription(model.WeatherCode);
        }
        catch (Exception ex)
        {
            model.Error = "Could not retrieve weather data. " + ex.Message;
        }
        return View(model);
    }

    // Open-Meteo weather code to description
    private string WeatherCodeToDescription(int code)
    {
        return code switch
        {
            0 => "Clear sky",
            1 or 2 or 3 => "Mainly clear, partly cloudy, and overcast",
            45 or 48 => "Fog and depositing rime fog",
            51 or 53 or 55 => "Drizzle: Light, moderate, and dense intensity",
            56 or 57 => "Freezing Drizzle: Light and dense intensity",
            61 or 63 or 65 => "Rain: Slight, moderate and heavy intensity",
            66 or 67 => "Freezing Rain: Light and heavy intensity",
            71 or 73 or 75 => "Snow fall: Slight, moderate, and heavy intensity",
            77 => "Snow grains",
            80 or 81 or 82 => "Rain showers: Slight, moderate, and violent",
            85 or 86 => "Snow showers slight and heavy",
            95 => "Thunderstorm: Slight or moderate",
            96 or 99 => "Thunderstorm with slight and heavy hail",
            _ => "Unknown",
        };
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
