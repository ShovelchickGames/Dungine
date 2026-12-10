// 261210_code
// 261210_documentation

using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Dungine.Rules;

/// <summary>Reading and writing a floor's file text.</summary>
internal sealed partial record FloorDocument
{
    /// <summary>The reading rules of floor files, as strict as the rest of AppData: a misspelled name is an error.</summary>
    internal static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        NumberHandling = JsonNumberHandling.Strict,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        RespectRequiredConstructorParameters = true,
        RespectNullableAnnotations = true,
        Converters = { new JsonStringEnumConverter() },
    };

    // The file as written, before the objects are checked against the registry.
    private sealed record FileShape(
        int Version, int Floor, string Name, string EntryMessage, DungeonStart Start, int Width, int Height,
        LegendShape Legend, LayerShape Layers, JsonElement[]? Objects = null);

    private sealed record LegendShape(Dictionary<string, string> Floor, Dictionary<string, string> Edges, Dictionary<string, string>? Ceiling = null);

    private sealed record LayerShape(string[] Floor, string[] Edges, string[]? Ceiling = null);

    /// <summary>Reads the text of a floor file of either version: a file with no <c>version</c> is the first format and is converted.</summary>
    /// <param name="text">The file's text.</param>
    /// <param name="file">The file's name, which an error names.</param>
    /// <param name="registry">The registry that says what the ids and object types are.</param>
    /// <returns>The floor, as the current version.</returns>
    /// <exception cref="InvalidDataException">The text is not a floor file, or names something the registry does not have.</exception>
    public static FloorDocument Parse(string text, string file, FloorRegistry registry)
    {
        try
        {
            using JsonDocument json = JsonDocument.Parse(text);
            if (json.RootElement.ValueKind != JsonValueKind.Object)
                throw new InvalidDataException($"{file} is not a floor: it must be a JSON object.");
            if (!json.RootElement.TryGetProperty("version", out JsonElement version))
                return JsonSerializer.Deserialize<LegacyFloorFile>(text, JsonOptions)?.ToDocument(registry, file)
                    ?? throw new InvalidDataException($"{file} is empty.");
            if (version.ValueKind != JsonValueKind.Number || version.GetInt32() != Version)
                throw new InvalidDataException($"{file}: \"version\" is {version}; this game reads floors of version {Version}, and older ones that have none.");

            FileShape shape = json.RootElement.Deserialize<FileShape>(JsonOptions) ?? throw new InvalidDataException($"{file} is empty.");
            return FromShape(shape, file, registry);
        }
        catch (JsonException error)
        {
            throw new InvalidDataException($"{file}: {error.Message}", error);
        }
    }

    private static FloorDocument FromShape(FileShape shape, string file, FloorRegistry registry)
    {
        var legend = new FloorLegend
        {
            Floor = Table(file, "floor", shape.Legend.Floor),
            Ceiling = Table(file, "ceiling", shape.Legend.Ceiling ?? []),
            Edges = Table(file, "edges", shape.Legend.Edges),
        };
        var objects = new List<FloorObject>();
        foreach (JsonElement element in shape.Objects ?? [])
            objects.Add(ReadObject(file, element, registry));

        return new FloorDocument(shape.Floor, shape.Name, shape.EntryMessage, shape.Start, shape.Width, shape.Height, legend,
            new FloorLayers(shape.Layers.Floor, shape.Layers.Ceiling, shape.Layers.Edges), [.. objects]);
    }

    private static Dictionary<char, string> Table(string file, string grid, Dictionary<string, string> entries)
    {
        var table = new Dictionary<char, string>();
        foreach ((string key, string id) in entries)
        {
            if (key.Length != 1)
                throw new InvalidDataException($"{file}: the \"{grid}\" legend has the key \"{key}\"; a key is one character.");
            table[key[0]] = id;
        }

        return table;
    }

    // An object's own members are id, x, y and side; everything else is a property of its type, read by the type's schema.
    private static FloorObject ReadObject(string file, JsonElement element, FloorRegistry registry)
    {
        if (element.ValueKind != JsonValueKind.Object || !element.TryGetProperty("id", out JsonElement idElement) || idElement.ValueKind != JsonValueKind.String)
            throw new InvalidDataException($"{file}: every entry of \"objects\" is an object with an \"id\".");

        string id = idElement.GetString()!;
        FloorObjectType type = registry.FindObject(id) ?? throw new InvalidDataException($"{file}: the object \"{id}\" is not in the registry.");
        int x = 0, y = 0;
        Facing? side = null;
        var props = new Dictionary<string, object>();
        foreach (JsonProperty member in element.EnumerateObject())
        {
            switch (member.Name)
            {
                case "id": break;
                case "x": x = ReadInt(file, id, member); break;
                case "y": y = ReadInt(file, id, member); break;
                case "side": side = ReadSide(file, id, member.Value); break;
                default:
                    if (type.Entry.Props is not { } schema || !schema.TryGetValue(member.Name, out RegistryPropEntry? prop))
                        throw new InvalidDataException($"{file}: the object \"{id}\" has \"{member.Name}\", which its type does not have.");
                    props[member.Name] = ReadProp(file, id, member, prop);
                    break;
            }
        }

        return new FloorObject(id, x, y, side, props.Count == 0 ? null : props);
    }

    private static int ReadInt(string file, string id, JsonProperty member) =>
        member.Value.ValueKind == JsonValueKind.Number && member.Value.TryGetInt32(out int value) ? value
        : throw new InvalidDataException($"{file}: \"{member.Name}\" of the object \"{id}\" must be a whole number.");

    private static Facing ReadSide(string file, string id, JsonElement value)
    {
        int index = value.ValueKind == JsonValueKind.String && value.GetString() is { Length: 1 } letter ? "NESW".IndexOf(letter[0]) : -1;
        return index >= 0 ? (Facing)index : throw new InvalidDataException($"{file}: \"side\" of the object \"{id}\" must be \"N\", \"E\", \"S\" or \"W\".");
    }

    private static object ReadProp(string file, string id, JsonProperty member, RegistryPropEntry prop)
    {
        JsonElement value = member.Value;
        string wrong = $"{file}: \"{member.Name}\" of the object \"{id}\" must be {prop.Type switch
        {
            FloorPropType.String or FloorPropType.Enum => "text",
            FloorPropType.Bool => "true or false",
            FloorPropType.Int => "a whole number",
            FloorPropType.Point => "a cell, { \"x\", \"y\" }",
            _ => "a side of a cell, { \"x\", \"y\", \"side\" }",
        }}.";
        switch (prop.Type)
        {
            case FloorPropType.String or FloorPropType.Enum when value.ValueKind == JsonValueKind.String:
                return value.GetString()!;
            case FloorPropType.Bool when value.ValueKind is JsonValueKind.True or JsonValueKind.False:
                return value.GetBoolean();
            case FloorPropType.Int when value.ValueKind == JsonValueKind.Number && value.TryGetInt32(out int number):
                return number;
            case FloorPropType.Point or FloorPropType.Edge when value.ValueKind == JsonValueKind.Object:
                int x = 0, y = 0;
                Facing? side = null;
                foreach (JsonProperty part in value.EnumerateObject())
                {
                    switch (part.Name)
                    {
                        case "x": x = ReadInt(file, id, part); break;
                        case "y": y = ReadInt(file, id, part); break;
                        case "side" when prop.Type == FloorPropType.Edge: side = ReadSide(file, id, part.Value); break;
                        default: throw new InvalidDataException(wrong);
                    }
                }

                if (prop.Type == FloorPropType.Point)
                    return new DungeonPoint(x, y);
                return side is { } edgeSide ? DungeonEdgeMark.Of(x, y, edgeSide) : throw new InvalidDataException(wrong);
            default:
                throw new InvalidDataException(wrong);
        }
    }

    /// <summary>Writes the floor as the text of a floor file, laid out so that a diff shows one row or one object per line, with a newline at the end.</summary>
    /// <returns>The file's text, which reads back as this floor. Legend characters that no grid uses are left out.</returns>
    public string ToJson()
    {
        var text = new StringBuilder("{\n");
        text.Append($"  \"version\": {Version},\n  \"floor\": {Floor},\n  \"name\": {Quote(Name)},\n  \"entryMessage\": {Quote(EntryMessage)},\n");
        string entrance = string.Concat(new[]
        {
            (Start.AllowExit, "allowExit"), (Start.ExitSign, "exitSign"), (Start.ExitSignLit, "exitSignLit"), (Start.ExitSignSwing, "exitSignSwing"),
        }.Where(setting => setting.Item1).Select(setting => $", \"{setting.Item2}\": true"));
        text.Append($"  \"start\": {{ \"x\": {Start.X}, \"y\": {Start.Y}, \"facing\": \"{Start.Facing}\"{entrance} }},\n");
        text.Append($"  \"width\": {Width},\n  \"height\": {Height},\n");

        var legends = new List<string> { LegendJson("floor", FloorGrid.Floor, Layers.Floor.SelectMany(row => row)) };
        if (Layers.Ceiling is not null)
            legends.Add(LegendJson("ceiling", FloorGrid.Ceiling, Layers.Ceiling.SelectMany(row => row)));
        legends.Add(LegendJson("edges", FloorGrid.Edges, EdgeCharacters(Layers.Edges)));
        text.Append("  \"legend\": {\n").Append(string.Join(",\n", legends)).Append("\n  },\n");

        var layers = new List<string> { RowsJson("floor", Layers.Floor) };
        if (Layers.Ceiling is not null)
            layers.Add(RowsJson("ceiling", Layers.Ceiling));
        layers.Add(RowsJson("edges", Layers.Edges));
        text.Append("  \"layers\": {\n").Append(string.Join(",\n", layers)).Append("\n  }");

        if (Objects.Length > 0)
        {
            text.Append(",\n  \"objects\": [\n");
            text.Append(string.Join(",\n", Objects.Select(item => "    " + ObjectJson(item))));
            text.Append("\n  ]");
        }

        return text.Append("\n}\n").ToString();
    }

    private string LegendJson(string name, FloorGrid grid, IEnumerable<char> used) =>
        $"    \"{name}\": {{ {string.Join(", ", Legend.UsedBy(grid, used).Select(entry => $"{Quote(entry.Key.ToString())}: {Quote(entry.Value)}"))} }}";

    private static string RowsJson(string name, string[] rows) =>
        $"    \"{name}\": [\n{string.Join(",\n", rows.Select(row => "      " + Quote(row)))}\n    ]";

    // One object on one line, with only the properties it has, in the order of their names.
    private static string ObjectJson(FloorObject item)
    {
        var parts = new List<string> { $"\"id\": {Quote(item.Id)}", $"\"x\": {item.X}", $"\"y\": {item.Y}" };
        if (item.Side is { } side)
            parts.Add($"\"side\": \"{FloorOptions.Letter(side)}\"");
        foreach ((string name, object value) in (item.Props ?? new Dictionary<string, object>()).OrderBy(prop => prop.Key, StringComparer.Ordinal))
        {
            parts.Add($"\"{name}\": " + value switch
            {
                string words => Quote(words),
                bool flag => flag ? "true" : "false",
                int number => number.ToString(System.Globalization.CultureInfo.InvariantCulture),
                DungeonPoint point => $"{{ \"x\": {point.X}, \"y\": {point.Y} }}",
                DungeonEdgeMark edge => $"{{ \"x\": {edge.X}, \"y\": {edge.Y}, \"side\": \"{FloorOptions.Letter(edge.Side)}\" }}",
                _ => throw new InvalidOperationException($"The property \"{name}\" of \"{item.Id}\" holds a {value.GetType().Name}, which a floor file cannot write."),
            });
        }

        return $"{{ {string.Join(", ", parts)} }}";
    }

    // The grids' + and < > characters must stay as they are, so the relaxed encoder is used.
    private static string Quote(string value) => JsonSerializer.Serialize(
        value, new JsonSerializerOptions { Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping });
}
