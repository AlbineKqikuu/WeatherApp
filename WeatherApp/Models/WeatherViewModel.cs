using System;

namespace WeatherApp.Models
{
    public class WeatherViewModel
    {
        public string? City { get; set; }
        public string? Country { get; set; }
        public double Temperature { get; set; }
        public double WindSpeed { get; set; }
        public int WeatherCode { get; set; }
        public string? WeatherDescription { get; set; }
        public DateTime Date { get; set; }
        public string? Error { get; set; }
    }
}