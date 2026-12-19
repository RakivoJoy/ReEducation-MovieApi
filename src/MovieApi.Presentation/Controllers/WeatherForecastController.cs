using System;
using System.Linq;
using System.Collections.Generic;
using Microsoft.AspNetCore.Mvc;
using MovieApi.DTOs;
using MovieApi.Presentation;

namespace MovieApi.Controllers;

/// <summary>Serves the sample forecast endpoint.</summary>
[ApiController]
[Route("[controller]")]
public class WeatherForecastController : ControllerBase
{
    private const int ForecastDays = 5;

    private static readonly string[] Summaries =
    [
        "Freezing", "Bracing", "Chilly", "Cool", "Mild", "Warm", "Balmy", "Hot", "Sweltering", "Scorching"
    ];

    [HttpGet(Name = "GetWeatherForecast")]
    [ProducesResponseType(200)]
    [ProducesResponseType(typeof(ValidationProblemDetails), 400)]
    public ActionResult<IEnumerable<WeatherForecast>> Get([FromQuery] PaginationQuery pagination)
    {
        var page = pagination.ToPageRequest();
        // Bound the offset to the sample's horizon before converting it for Enumerable.Range.
        var offset = (int)Math.Min(page.Offset, ForecastDays);
        var count = Math.Min(page.PageSize, ForecastDays - offset);
        var today = DateOnly.FromDateTime(DateTime.Now);
        var forecasts = Enumerable.Range(offset + 1, count).Select(index => new WeatherForecast
        {
            Date = today.AddDays(index),
            TemperatureC = Random.Shared.Next(-20, 55),
            Summary = Summaries[Random.Shared.Next(Summaries.Length)]
        })
        .ToArray();
        PaginationHeaders.Write(Response, new PagedResult<WeatherForecast>(forecasts, ForecastDays, page));
        return Ok(forecasts);
    }
}
