using Newtonsoft.Json;

namespace WorkFlowApp.Core.Services.Supabase;

/// <summary>
/// Serializes DateOnly as "yyyy-MM-dd", matching Postgres `date` columns.
/// Newtonsoft.Json (used internally by Postgrest-csharp) has no built-in DateOnly support.
/// </summary>
public class DateOnlyJsonConverter : JsonConverter
{
    private const string Format = "yyyy-MM-dd";

    public override bool CanConvert(Type objectType)
        => objectType == typeof(DateOnly) || objectType == typeof(DateOnly?);

    public override void WriteJson(JsonWriter writer, object? value, JsonSerializer serializer)
    {
        if (value is DateOnly date)
            writer.WriteValue(date.ToString(Format));
        else
            writer.WriteNull();
    }

    public override object? ReadJson(JsonReader reader, Type objectType, object? existingValue, JsonSerializer serializer)
    {
        if (reader.TokenType == JsonToken.Null) return null;

        var text = reader.Value?.ToString();
        return string.IsNullOrEmpty(text) ? null : DateOnly.Parse(text);
    }
}
