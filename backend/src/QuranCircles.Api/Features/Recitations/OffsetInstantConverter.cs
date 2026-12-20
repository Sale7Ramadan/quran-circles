using System.Text.Json;
using System.Text.Json.Serialization;
using QuranCircles.BS.Features.Education;

namespace QuranCircles.Api.Features.Recitations;

public sealed class OffsetInstantConverter : JsonConverter<DateTimeOffset?>
{
    public override bool HandleNull => true;
    public override DateTimeOffset? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.Null) return null;
        if (reader.TokenType != JsonTokenType.String || !EducationTime.TryParseInstant(reader.GetString(), out var utc))
            throw new JsonException("An ISO 8601 timestamp with an explicit offset is required.");
        return new DateTimeOffset(utc);
    }

    public override void Write(Utf8JsonWriter writer, DateTimeOffset? value, JsonSerializerOptions options)
    {
        if (value.HasValue) writer.WriteStringValue(value.Value); else writer.WriteNullValue();
    }
}
