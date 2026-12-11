// 261211_code
// 261211_documentation

using Microsoft.Xna.Framework;

namespace Dungine.Data;

/// <summary>The coloured card frames and where words go on them. Positions are in frame units.</summary>
/// <param name="Width">The frame image's width in frame units.</param>
/// <param name="Height">The frame image's height in frame units.</param>
/// <param name="TextColor">The colour of words on a frame.</param>
/// <param name="DamagedColor">A creature's defense after damage.</param>
/// <param name="BoostedColor">A creature's defense after a bonus.</param>
/// <param name="SpentTint">Multiplies a sleeping card's colours.</param>
/// <param name="DimmedTint">Multiplies the colours of a card that cannot be cast.</param>
/// <param name="BlockedCostColor">The background of the cost circle of a card in hand that cannot be played; a card that can be is the card's own colour.</param>
/// <param name="Frames">The frame image file for each colour name.</param>
/// <param name="Name">The card's name.</param>
/// <param name="Cost">The cost, centred in its circle.</param>
/// <param name="Type">The type line.</param>
/// <param name="Rules">The rules text.</param>
/// <param name="Stats">The attack and defense, centred.</param>
/// <param name="ArtWindow">Where a card's art goes: the frame's picture window. The art fills it, cut at the sides or the top and bottom to fit.</param>
/// <param name="Notch">The notch for a creature's numbers, which a spell's card fills in.</param>
/// <param name="CostDisc">The disc and digit of a cost on a full card.</param>
/// <param name="GlowColors">The colour of the glow round a card in hand that can be played, for each colour name that has a frame.</param>
/// <param name="CostColors">The fill of the cost circle of a card that can be cast, for each colour name that has a frame. It is dark enough for the digits to read; a card that cannot be cast has <paramref name="BlockedCostColor"/>.</param>
/// <param name="SetIcon">Where the card's set icon goes, at the right of the type bar.</param>
/// <param name="LargeRules">How much bigger the rules text is on a hovered or enlarged card.</param>
/// <param name="Compact">Where the name, rules and numbers go on the simpler card of the hand view.</param>
internal sealed record CardFrameSettings(
    float Width,
    float Height,
    Color TextColor,
    Color DamagedColor,
    Color BoostedColor,
    Color SpentTint,
    Color DimmedTint,
    Color BlockedCostColor,
    Dictionary<string, string> Frames,
    Dictionary<string, Color> GlowColors,
    Dictionary<string, Color> CostColors,
    FrameLine Name,
    FrameLine Cost,
    FrameLine Type,
    FrameRules Rules,
    FrameLine Stats,
    FrameIcon SetIcon,
    FrameLargeRules LargeRules,
    FrameWindow ArtWindow,
    FrameNotch Notch,
    FrameCostDisc CostDisc,
    FrameCompact Compact);

/// <summary>A line of words on a card frame, in frame units.</summary>
/// <param name="X">The left edge, or the middle for a number that is centred.</param>
/// <param name="Y">The baseline.</param>
/// <param name="Size">The text size.</param>
/// <param name="MaxWidth">The width the words shrink to fit; zero for no limit.</param>
internal sealed record FrameLine(float X, float Y, float Size, float MaxWidth = 0);

/// <summary>Where a card's rules text goes on a frame, in frame units.</summary>
/// <param name="X">The left edge.</param>
/// <param name="Y">The first baseline.</param>
/// <param name="Size">The text size.</param>
/// <param name="LineHeight">The distance between baselines.</param>
/// <param name="MaxWidth">The width of a full line.</param>
/// <param name="CutoutX">The left edge of the notch in the frame's lower right corner.</param>
/// <param name="CutoutTop">The top of that notch.</param>
/// <param name="CutoutGap">The space kept clear beside the notch.</param>
internal sealed record FrameRules(
    float X, float Y, float Size, float LineHeight, float MaxWidth, float CutoutX, float CutoutTop, float CutoutGap);

/// <summary>The cost circle of a full card, whose size and place follow from the cost's own size in frame units.</summary>
/// <param name="RadiusFraction">The radius of the dark disc shown when the card cannot be played, as a part of the cost's size.</param>
/// <param name="RiseFraction">How far above the cost's baseline the disc's middle is, as a part of the cost's size.</param>
/// <param name="Buffer">The least space, in frame units, between the cost's digits and the circle's outline, in every view.</param>
internal sealed record FrameCostDisc(float RadiusFraction, float RiseFraction, float Buffer = 2);

/// <summary>
/// The notch in a frame's rules box that holds a creature's attack and defense, which a spell has no use for and has
/// filled in. All in frame units.
/// </summary>
/// <param name="SampleX">Across, where the rules box's colour is read from the frame.</param>
/// <param name="SampleY">Down, where the rules box's colour is read from the frame.</param>
/// <param name="Left">The notch's left edge.</param>
/// <param name="Right">The notch's right edge.</param>
/// <param name="Top">The notch's top edge.</param>
/// <param name="Bottom">The notch's bottom edge.</param>
/// <param name="CornerRadius">The radius of the filled-in corners.</param>
internal sealed record FrameNotch(float SampleX, float SampleY, float Left, float Right, float Top, float Bottom,
    float CornerRadius);

/// <summary>The picture window of a full card's frame, where a card's art goes, in frame units.</summary>
/// <param name="X">The left edge.</param>
/// <param name="Y">The top edge.</param>
/// <param name="Width">The width.</param>
/// <param name="Height">The height.</param>
internal sealed record FrameWindow(float X, float Y, float Width, float Height);

/// <summary>How the rules text grows on a hovered or enlarged card, whose frame is drawn much larger than on the board.</summary>
/// <param name="Scale">What the text size and the distance between lines are multiplied by.</param>
/// <param name="LastBaseline">
/// The lowest baseline the text may reach, in frame units. If the text would go below it, it is drawn smaller, down to
/// its usual size, until it fits.
/// </param>
internal sealed record FrameLargeRules(float Scale, float LastBaseline);

/// <summary>Where a set's icon goes on a full card's frame, in frame units.</summary>
/// <param name="X">The left edge.</param>
/// <param name="Y">The top edge.</param>
/// <param name="Size">The width and height.</param>
internal sealed record FrameIcon(float X, float Y, float Size);

/// <summary>
/// The card of the hand view: the frame without its picture window, so shorter than the full card. The frame image is
/// cut at <c>cuts</c> (frame units down the image) into four bands: the top is kept, a thin band below the name is
/// stretched to make room for the name's lines, the line under the name is kept, the picture window is left out, and the
/// type bar, the rules box with its notch, and the bottom are kept. The rules text and the numbers sit where they do on
/// a full card, moved up with their bands.
/// </summary>
/// <param name="Cuts">Ten heights down the frame image, making nine bands: kept, stretched for the name, kept (the line
/// under the name), left out (the picture window), kept, stretched for the type, kept, stretched for the rules, kept (with
/// the notch).</param>
/// <param name="TypeExtra">How much taller the stretched type band is made, in frame units.</param>
/// <param name="RulesExtra">How much taller the stretched rules band is made, in frame units.</param>
/// <param name="Name">The first line of the name; its <c>Y</c> is a baseline in the new card.</param>
/// <param name="NameLineHeight">The distance between the name's baselines.</param>
/// <param name="NameLines">The lines the name has room for; the card always has room for all of them.</param>
/// <param name="CostSize">The size of the cost's digit, which is centred in its circle.</param>
/// <param name="CostRadius">The radius of the cost's circle, in frame units, which is drawn over the frame's own.</param>
/// <param name="CostMargin">The space, in design pixels, between the circle and the card's top and right edges.</param>
/// <param name="NameFirstLineCharacters">The most characters, spaces included, on the name's first line; the rest of the name follows on the second.</param>
/// <param name="Type">The type line: <c>X</c>, the size and the width it is cut short at with "..."; it is centred up and down between the frame's lines above and below it, so <c>Y</c> is not used.</param>
/// <param name="TypeBarTop">The height, on the full frame, of the lower edge of the line above the type.</param>
/// <param name="TypeBarBottom">The height, on the full frame, of the upper edge of the line below the type.</param>
/// <param name="Rules">The rules text: <c>Y</c> is its first baseline on the new card, which has its own size and spacing.</param>
/// <param name="RulesLines">The most lines of rules text; more are cut short with "...".</param>
/// <param name="Stats">The attack and defense, centred on <c>X</c>, on a baseline <c>Y</c> on the new card, with their own size.</param>
/// <param name="CostCoverOffset">How far left of the frame's own cost circle, in frame units, the header's plain colour is read from, to cover that circle.</param>
internal sealed record FrameCompact(
    float[] Cuts, float TypeExtra, float RulesExtra, FrameLine Name, float NameLineHeight, int NameLines, int NameFirstLineCharacters, float CostSize, float CostRadius, float CostMargin, FrameLine Type,
    float TypeBarTop, float TypeBarBottom, FrameRules Rules, int RulesLines, FrameLine Stats, float CostCoverOffset);

/// <summary>AppData/Genre/CardBattle/Card/Rarities.json</summary>
/// <param name="OutlineWidth">The width of a set icon's outline, as a fraction of the icon's width.</param>
/// <param name="GlowRadius">How far a glow reaches from a set icon's edge, as a fraction of the icon's width.</param>
/// <param name="Rarities">
/// The official rarities, from the most common to the rarest. A card's <c>rarity</c> must name one of them, and a
/// rarity ranks above those before it in this list.
/// </param>
internal sealed record RaritySettings(float OutlineWidth, float GlowRadius, RarityStyle[] Rarities)
{
    /// <summary>The file, inside AppData.</summary>
    public const string File = "Genre/CardBattle/Card/Rarities.json";

    /// <summary>Checks that there are rarities, each named once, with sensible numbers.</summary>
    /// <param name="file">The file, used in the error message.</param>
    /// <returns>This list.</returns>
    /// <exception cref="InvalidDataException">The list is empty, or a name is repeated or empty, or a number is out of range.</exception>
    public RaritySettings Validate(string file) =>
        Rarities.Length > 0 && Rarities.All(rarity => !string.IsNullOrWhiteSpace(rarity.Name) && rarity.Gradient is >= 0 and <= 1)
            && Rarities.Select(rarity => rarity.Name).Distinct(StringComparer.OrdinalIgnoreCase).Count() == Rarities.Length
            && OutlineWidth >= 0 && GlowRadius >= 0
            ? this
            : throw new InvalidDataException(
                $"{file} must list at least one rarity, each named once, with a gradient from 0 to 1, and no negative outlineWidth or glowRadius.");
}

/// <summary>One rarity, and how a set icon looks on a card of that rarity.</summary>
/// <param name="Name">The rarity's name, which a card's <c>rarity</c> uses.</param>
/// <param name="Color">The colour the set icon is filled with.</param>
/// <param name="Outline">The colour of a thin line just inside the icon's edge; none if the icon has no outline.</param>
/// <param name="Gradient">How much the fill lightens at the top and darkens at the bottom, 0 for a flat colour to 1.</param>
/// <param name="Glow">The colour of a glow around the icon; none if it has no glow.</param>
internal sealed record RarityStyle(string Name, Color Color, Color? Outline = null, float Gradient = 0, Color? Glow = null);

/// <summary>AppData/Genre/CardBattle/Card/Library.json: where the cards of the game are kept.</summary>
/// <param name="SetFolder">The folder of the sets, each in a folder of its own with its art: <c>Set/&lt;Name&gt;/&lt;Name&gt;.json</c>.</param>
/// <param name="OwnerFolders">
/// The folders of those that own their own cards, each in a folder of its own: <c>Actor/Mob/&lt;Name&gt;/&lt;Name&gt;.json</c>,
/// with a "cards" list.
/// </param>
/// <param name="ArtExtension">The file type of a card's art, with its dot, such as <c>.png</c>.</param>
internal sealed record LibrarySettings(string SetFolder, string[] OwnerFolders, string ArtExtension)
{
    /// <summary>The file, inside AppData.</summary>
    public const string File = "Genre/CardBattle/Card/Library.json";

    /// <summary>Checks that the folders are named and the extension starts with a dot.</summary>
    /// <param name="file">The file named in the error.</param>
    /// <returns>These settings.</returns>
    /// <exception cref="InvalidDataException">A folder is not named, or the extension has no dot.</exception>
    public LibrarySettings Validate(string file) =>
        !string.IsNullOrWhiteSpace(SetFolder) && OwnerFolders.All(folder => !string.IsNullOrWhiteSpace(folder))
        && ArtExtension.Length > 1 && ArtExtension[0] == '.'
            ? this
            : throw new InvalidDataException(
                $"{file}: \"setFolder\" and each of \"ownerFolders\" must be named, and \"artExtension\" must start with a dot.");
}
