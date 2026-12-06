using System.Text.Json;
using Microsoft.AspNetCore.JsonPatch.SystemTextJson;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using MovieApi.DTOs;

namespace MovieApi.Presentation;

/// <summary>
/// Validates the JSON Patch operations and paths accepted by the movie endpoint.
/// </summary>
internal static class MoviePatchContract
{
    internal const string MediaType = "application/json-patch+json";
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    internal static JsonPatchDocument<MoviePatchDto>? Read(JsonElement body, ModelStateDictionary modelState)
    {
        if (body.ValueKind != JsonValueKind.Array || body.GetArrayLength() == 0)
        {
            modelState.AddModelError("patch", "Supply a JSON Patch array with at least one operation.");
            return null;
        }

        foreach (var operation in body.EnumerateArray())
        {
            // Validate the original JSON because a missing value and an explicit null can bind identically.
            if (operation.ValueKind != JsonValueKind.Object ||
                !operation.TryGetProperty("op", out var name) ||
                name.ValueKind != JsonValueKind.String || name.GetString() != "replace" ||
                !operation.TryGetProperty("path", out var path) || path.ValueKind != JsonValueKind.String ||
                !operation.TryGetProperty("value", out var value) || !Accepts(path.GetString(), value.ValueKind))
            {
                modelState.AddModelError("patch", "Each operation must replace an editable path with a value of the expected type.");
                return null;
            }
        }

        try
        {
            return body.Deserialize<JsonPatchDocument<MoviePatchDto>>(SerializerOptions);
        }
        catch (JsonException)
        {
            modelState.AddModelError("patch", "The JSON Patch document is invalid.");
            return null;
        }
    }

    private static bool Accepts(string? path, JsonValueKind kind) => path switch
    {
        "/title" or "/details/synopsis" or "/details/language" => kind == JsonValueKind.String,
        "/year" or "/duration" or "/details/budget" => kind == JsonValueKind.Number,
        "/genres" => kind == JsonValueKind.Array,
        "/contentRating" => kind is JsonValueKind.String or JsonValueKind.Null,
        "/details" => kind == JsonValueKind.Object,
        _ => false
    };
}
