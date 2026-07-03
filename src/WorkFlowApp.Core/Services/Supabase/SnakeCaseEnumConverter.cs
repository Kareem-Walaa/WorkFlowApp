using System.Text;
using Newtonsoft.Json;

namespace WorkFlowApp.Core.Services.Supabase;

/// <summary>
/// Serializes an enum as snake_case (e.g. UserRole.SuperAdmin -> "super_admin",
/// IrStatus.PendingSync -> "pending_sync"), matching the text values used by the
/// Postgres CHECK constraints in the Supabase schema. Deserializes case-insensitively,
/// accepting both snake_case and PascalCase input.
/// </summary>
public class SnakeCaseEnumConverter<TEnum> : JsonConverter where TEnum : struct, Enum
{
    public override bool CanConvert(Type objectType)
        => objectType == typeof(TEnum) || objectType == typeof(TEnum?);

    public override void WriteJson(JsonWriter writer, object? value, JsonSerializer serializer)
    {
        if (value is null)
        {
            writer.WriteNull();
            return;
        }

        writer.WriteValue(ToSnakeCase(((TEnum)value).ToString()));
    }

    public override object? ReadJson(JsonReader reader, Type objectType, object? existingValue, JsonSerializer serializer)
    {
        if (reader.TokenType == JsonToken.Null) return null;

        var text = (reader.Value?.ToString() ?? string.Empty).Replace("_", string.Empty);
        return Enum.TryParse<TEnum>(text, ignoreCase: true, out var result) ? result : default(TEnum);
    }

    private static string ToSnakeCase(string pascalCase)
    {
        var sb = new StringBuilder();
        for (var i = 0; i < pascalCase.Length; i++)
        {
            var c = pascalCase[i];
            if (char.IsUpper(c))
            {
                if (i > 0) sb.Append('_');
                sb.Append(char.ToLowerInvariant(c));
            }
            else
            {
                sb.Append(c);
            }
        }
        return sb.ToString();
    }
}
