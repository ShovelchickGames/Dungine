// 261211_code
// 261211_documentation

using Microsoft.Xna.Framework;

namespace Dungine.Data;

/// <summary>AppData/World/Dudeburg/Town.json: the town, in pixels of its source image.</summary>
/// <param name="Art">The town image's path inside AppData.</param>
/// <param name="Scenes">The town states in order, starting at dawn.</param>
/// <param name="DebugChimney">The clickable chimney area in pixels of the source image.</param>
/// <param name="DebugWeatherChimney">The weather control area in source-image pixels, if configured.</param>
/// <param name="WindTrees">Soft-edged treetop regions in source-image pixels.</param>
/// <param name="WindSound">The optional wind ambience WAV path.</param>
/// <param name="RainSound">The optional rain ambience WAV path.</param>
/// <param name="ThunderSound">The optional thunder WAV path.</param>
/// <param name="Signs">Freestanding signs positioned in source artwork pixels.</param>
/// <param name="LitArt">The matching artwork with its lights on.</param>
/// <param name="LightAreas">Regions of the lit artwork that can be switched on individually.</param>
/// <param name="Lanterns">Door lanterns and their associated light regions.</param>
/// <param name="Chimneys">Chimney flue openings in artwork pixels.</param>
/// <param name="Bell">The bell silhouette bounds in artwork pixels.</param>
/// <param name="BellSound">The optional bell chime WAV path.</param>
/// <param name="Hearth">An outdoor hearth controlled by its chimney.</param>
/// <param name="WellMist">The well opening and the ground below it in artwork pixels.</param>
/// <param name="Well">The clickable area of the well in artwork pixels; clicking it enters the dungeon.</param>
/// <param name="Seasons">The alternate seasonal backdrops, in cycling order after Summer.</param>
/// <param name="DebugSeasonChimney">The chimney hotspot for cycling seasons in Debug Mode.</param>
/// <param name="WinterRoofLights">Roofline paths for the winter bulbs, in artwork pixels.</param>
/// <param name="WinterSnowPatches">Snow patch bounds on the winter cobblestones.</param>
/// <param name="WinterBulbScale">Size multiplier for winter roof bulbs.</param>
/// <param name="WinterBulbFlickerSeconds">Base interval between individual bulb flickers.</param>
/// <param name="DebugChimneyPulseSeconds">Duration of one debug highlight pulse.</param>
internal sealed record TownSettings(string Art, TownLighting[] Scenes, ButtonBox DebugChimney,
    ButtonBox? DebugWeatherChimney = null, ButtonBox[]? WindTrees = null, string? WindSound = null, string? RainSound = null,
    string? ThunderSound = null, TownSign[]? Signs = null, string? LitArt = null, ButtonBox[]? LightAreas = null,
    TownLantern[]? Lanterns = null, TownChimney[]? Chimneys = null, ButtonBox? Bell = null, string? BellSound = null,
    TownHearth? Hearth = null, TownWellMist? WellMist = null, TownSeasonArt[]? Seasons = null, ButtonBox? DebugSeasonChimney = null, TownRoofPoint[][]? WinterRoofLights = null,
    float WinterBulbScale = 1.25f, double WinterBulbFlickerSeconds = 20, double DebugChimneyPulseSeconds = 3.6,
    ButtonBox[]? WinterSnowPatches = null, ButtonBox? Well = null)
{
    /// <summary>The town's settings file in AppData.</summary>
    public const string File = "World/Dudeburg/Town.json";

    /// <summary>Checks that the town has a starting state and a usable chimney area.</summary>
    /// <param name="file">The settings file's path.</param>
    /// <returns>These settings.</returns>
    /// <exception cref="InvalidDataException">The state list or the chimney area is invalid.</exception>
    public TownSettings Validate(string file)
    {
        if (Scenes.Length < 2 || Scenes.Any(scene => scene is null || string.IsNullOrWhiteSpace(scene.Name)))
            throw new InvalidDataException($"{file}: scenes must contain dawn followed by at least one named state to cycle through.");

        if (DebugChimney is { X: < 0 } or { Y: < 0 } or { Width: <= 0 } or { Height: <= 0 })
            throw new InvalidDataException($"{file}: debugChimney must have a positive size and a nonnegative position.");

        if (DebugWeatherChimney is { X: < 0 } or { Y: < 0 } or { Width: <= 0 } or { Height: <= 0 })
            throw new InvalidDataException($"{file}: debugWeatherChimney must have a positive size and a nonnegative position.");

        if (Hearth is { } hearth && (LightAreas is null || hearth.LightArea < 0 ||
            hearth.LightArea >= LightAreas.Length || Chimneys is null || hearth.Chimney < 0 ||
            hearth.Chimney >= Chimneys.Length))
        {
            throw new InvalidDataException($"{file}: hearth must reference an existing light area and chimney.");
        }

        return this;
    }
}

/// <summary>A point along a roofline that carries winter lights.</summary>
/// <param name="X">The horizontal artwork coordinate.</param>
/// <param name="Y">The vertical artwork coordinate.</param>
internal sealed record TownRoofPoint(int X, int Y);

/// <summary>An alternate season and its unlit artwork.</summary>
/// <param name="Season">The season shown in town.</param>
/// <param name="Art">The backdrop path in AppData.</param>
internal sealed record TownSeasonArt(TownSeason Season, string Art);

/// <summary>The town’s available seasons.</summary>
internal enum TownSeason
{
    /// <summary>The original town backdrop.</summary>
    Summer,
    /// <summary>Bright spring flowers.</summary>
    Spring,
    /// <summary>Autumn foliage.</summary>
    Fall,
    /// <summary>Snow-covered roofs and trees.</summary>
    Winter
}

/// <summary>A building with a hover area and an optional door emblem.</summary>
/// <param name="X">The horizontal artwork coordinate of the emblem center.</param>
/// <param name="Y">The vertical artwork coordinate of the emblem center.</param>
/// <param name="Name">The establishment name.</param>
/// <param name="Building">The establishment type.</param>
/// <param name="Slope">The projected rise or fall per pixel across the emblem.</param>
/// <param name="Scale">The emblem size relative to the standard outline.</param>
/// <param name="Lean">Horizontal shift per pixel down the projected door panel.</param>
/// <param name="Emblem">The outline to paint.</param>
/// <param name="HoverArea">The building bounds in artwork pixels.</param>
internal sealed record TownSign(int X, int Y, string Name, string Building, float Slope = 0.15f,
    float Scale = 1, float Lean = 0, TownSignEmblem Emblem = TownSignEmblem.None, ButtonBox? HoverArea = null);

/// <summary>White outline emblems painted on town doors.</summary>
internal enum TownSignEmblem
{
    /// <summary>Leaves the door unmarked.</summary>
    None,
    /// <summary>A lidded beer stein.</summary>
    Stein,
    /// <summary>A bed with a pillow.</summary>
    Bed,
    /// <summary>A ringed Celtic cross.</summary>
    CelticCross,
    /// <summary>Two crossed swords.</summary>
    CrossedSwords,
    /// <summary>A pointed armor shield.</summary>
    Shield,
    /// <summary>A stoppered potion bottle.</summary>
    Potion
}

/// <summary>Links an outdoor hearth to its chimney.</summary>
/// <param name="LightArea">The zero-based index of the fireplace light area.</param>
/// <param name="Chimney">The zero-based index of the associated chimney.</param>
internal sealed record TownHearth(int LightArea, int Chimney);

/// <summary>A door lantern tied to a zero-based index in the town's light areas.</summary>
/// <param name="X">The lantern glass center horizontally.</param>
/// <param name="Y">The lantern glass center vertically.</param>
/// <param name="LightArea">The associated light area index.</param>
/// <param name="LinkedLightArea">The primary light area if this lantern shares a switch.</param>
/// <param name="ChangesStyle">Whether to draw the time-of-day lantern rather than a fixture baked into the artwork.</param>
internal sealed record TownLantern(int X, int Y, int LightArea, int? LinkedLightArea = null, bool ChangesStyle = false);

/// <summary>A chimney's smoke outlet in artwork pixels.</summary>
/// <param name="X">The horizontal position of the flue.</param>
/// <param name="Y">The vertical position of the flue.</param>
internal sealed record TownChimney(int X, int Y);

/// <summary>The origin and ground level for mist flowing from the town well.</summary>
/// <param name="X">The horizontal coordinate of the well opening.</param>
/// <param name="Y">The vertical coordinate of the well opening.</param>
/// <param name="GroundY">The vertical coordinate of the cobblestones at its base.</param>
/// <param name="Shadow">The deep color of the rolling fog and ground bank.</param>
/// <param name="Vapor">The violet color of the main plumes.</param>
/// <param name="Accent">The sickly green in the inner wisps and nighttime glow.</param>
internal sealed record TownWellMist(int X, int Y, int GroundY,
    Color? Shadow = null, Color? Vapor = null, Color? Accent = null);

/// <summary>The appearance of the town at a particular time of day.</summary>
/// <param name="Name">The name shown in debug mode.</param>
/// <param name="Tint">The color multiplied into the town artwork.</param>
/// <param name="Ambience">The optional time-of-day ambience WAV path.</param>
/// <param name="Lights">Which building lights to turn on.</param>
/// <param name="BoostLights">Whether to preserve a brighter warm glow after applying the town tint.</param>
/// <param name="Smoke">The proportion of chimneys with smoke.</param>
/// <param name="Chimes">Whether the 30-second, three-strike chime is enabled. Hourly strikes are always enabled.</param>
/// <param name="LanternStyle">The design of Maude’s door lantern at this time of day.</param>
/// <param name="MistGlow">The well mist’s extra light, from zero to one.</param>
internal sealed record TownLighting(string Name, Color Tint, string? Ambience = null,
    TownLightMode Lights = TownLightMode.Off, bool BoostLights = false,
    TownSmokeMode Smoke = TownSmokeMode.None, bool Chimes = false,
    TownLanternStyle LanternStyle = TownLanternStyle.IronBox, float MistGlow = 0);

/// <summary>The available shapes and finishes for Maude’s lantern.</summary>
internal enum TownLanternStyle
{
    /// <summary>A square iron lantern.</summary>
    IronBox,
    /// <summary>A squat tapered copper lantern.</summary>
    Copper,
    /// <summary>A round bronze lantern.</summary>
    BronzeGlobe,
    /// <summary>A tall faceted brass lantern.</summary>
    Brass,
    /// <summary>A pointed black iron lantern.</summary>
    Gothic
}

/// <summary>How many chimney plumes to show.</summary>
internal enum TownSmokeMode
{
    /// <summary>No chimneys emit smoke.</summary>
    None,
    /// <summary>A small random subset emits smoke.</summary>
    Few,
    /// <summary>Half of the chimneys, randomly selected, emit smoke.</summary>
    Half,
    /// <summary>Every chimney emits smoke.</summary>
    All
}

/// <summary>The building lights shown for a time of day.</summary>
internal enum TownLightMode
{
    /// <summary>Every light is off.</summary>
    Off,
    /// <summary>A randomly selected subset of the lights is on.</summary>
    Some,
    /// <summary>Every light is on.</summary>
    All
}
