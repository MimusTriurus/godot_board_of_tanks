// VERTICAL SLICE - NOT FOR PRODUCTION
// Map/scenario content schema — serialization (string <-> POCO only).
// Date: 2026-07-30
//
// Deliberately NO file I/O here. This project does not reference Godot, and ADR-0005 requires res://
// reads to go through Godot's FileAccess rather than System.IO — so the byte-pushing lives in the Godot
// layer and this file stays a pure, headlessly-testable text transform.
//
// System.Text.Json with SOURCE GENERATION (ADR-0004): reflection-based serialization is trimmed away
// under AOT/IL2CPP on mobile, which would fail at runtime on exactly the platforms we ship to.

using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace IronHex.VS.Core.Content
{
    /// <summary>
    /// Reads and writes <see cref="CoverCell"/> in two forms:
    ///   <c>"Forest"</c>                      — the common case, no orientation
    ///   <c>{"type":"Trench","facing":2}</c>  — directional cover
    /// Writing always picks the shorter form that is lossless, so a map round-trips to a stable file and
    /// a diff shows only real edits.
    /// </summary>
    public sealed class CoverCellJsonConverter : JsonConverter<CoverCell>
    {
        public override CoverCell Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            if (reader.TokenType == JsonTokenType.String)
                return new CoverCell(ParseType(reader.GetString()));

            if (reader.TokenType != JsonTokenType.StartObject)
                throw new JsonException($"cover entry must be a string or an object, got {reader.TokenType}.");

            CoverType type = CoverType.None;
            int? facing = null;
            bool sawType = false;

            while (reader.Read())
            {
                if (reader.TokenType == JsonTokenType.EndObject)
                {
                    if (!sawType) throw new JsonException("cover object is missing the required 'type' field.");
                    return new CoverCell(type, facing);
                }

                if (reader.TokenType != JsonTokenType.PropertyName)
                    throw new JsonException($"unexpected token {reader.TokenType} in a cover object.");

                string prop = reader.GetString()!;
                reader.Read();

                switch (prop)
                {
                    case "type":
                        type = ParseType(reader.GetString());
                        sawType = true;
                        break;
                    case "facing":
                        facing = reader.TokenType == JsonTokenType.Null ? null : reader.GetInt32();
                        break;
                    default:
                        reader.Skip(); // forward compatible: ignore fields a newer authoring tool added
                        break;
                }
            }

            throw new JsonException("unterminated cover object.");
        }

        public override void Write(Utf8JsonWriter writer, CoverCell value, JsonSerializerOptions options)
        {
            string name = value.Type.ToString();

            if (value.Facing is not int facing)
            {
                writer.WriteStringValue(name);
                return;
            }

            writer.WriteStartObject();
            writer.WriteString("type", name);
            writer.WriteNumber("facing", facing);
            writer.WriteEndObject();
        }

        private static CoverType ParseType(string? raw)
            => Enum.TryParse<CoverType>(raw, ignoreCase: true, out var t)
                ? t
                : throw new JsonException($"'{raw}' is not a known cover type.");
    }

    /// <summary>Source-generated serializer metadata for the content schema.</summary>
    [JsonSourceGenerationOptions(
        WriteIndented = true,
        UseStringEnumConverter = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonSerializable(typeof(MapDefinition))]
    [JsonSerializable(typeof(ScenarioDefinition))]
    public sealed partial class ContentJsonContext : JsonSerializerContext
    {
    }

    /// <summary>Text-level entry points for map and scenario documents.</summary>
    public static class ContentJson
    {
        /// <summary>Serializes a map to its canonical on-disk form.</summary>
        public static string ToJson(MapDefinition map)
            => JsonSerializer.Serialize(map, ContentJsonContext.Default.MapDefinition);

        /// <summary>Serializes a scenario to its canonical on-disk form.</summary>
        public static string ToJson(ScenarioDefinition scenario)
            => JsonSerializer.Serialize(scenario, ContentJsonContext.Default.ScenarioDefinition);

        /// <summary>
        /// Parses and validates a map document. Returns null on failure, with the reasons in
        /// <paramref name="errors"/> — a malformed document and an invalid one are reported the same way
        /// so a caller never has to distinguish a parse crash from a content mistake.
        /// </summary>
        public static MapDefinition? TryParseMap(string json, out List<string> errors)
        {
            errors = new List<string>();
            MapDefinition? map;
            try
            {
                map = JsonSerializer.Deserialize(json, ContentJsonContext.Default.MapDefinition);
            }
            catch (JsonException ex)
            {
                errors.Add($"malformed JSON: {ex.Message}");
                return null;
            }

            if (map == null)
            {
                errors.Add("document is empty (parsed to null).");
                return null;
            }

            errors.AddRange(map.Validate());
            return errors.Count == 0 ? map : null;
        }

        /// <summary>Parses and validates a scenario document. See <see cref="TryParseMap"/>.</summary>
        public static ScenarioDefinition? TryParseScenario(string json, out List<string> errors)
        {
            errors = new List<string>();
            ScenarioDefinition? scenario;
            try
            {
                scenario = JsonSerializer.Deserialize(json, ContentJsonContext.Default.ScenarioDefinition);
            }
            catch (JsonException ex)
            {
                errors.Add($"malformed JSON: {ex.Message}");
                return null;
            }

            if (scenario == null)
            {
                errors.Add("document is empty (parsed to null).");
                return null;
            }

            errors.AddRange(scenario.Validate());
            return errors.Count == 0 ? scenario : null;
        }
    }
}
