using TMPro;
using UnityEngine;

public sealed class CampusWeatherBoard : MonoBehaviour
{
    public TMP_Text label;

    public void Show(WeatherSnapshot s)
    {
        string temp = float.IsNaN(s.temperature) ? "—" : $"{s.temperature:0.#}°C";
        string humidity = float.IsNaN(s.humidity) ? "—" : $"{s.humidity:0}%";
        string sky = string.IsNullOrWhiteSpace(s.weather) ? "暫無觀測" : s.weather;
        label.text = $"校園天氣　{sky}　{temp}　濕度 {humidity}";
    }
}
