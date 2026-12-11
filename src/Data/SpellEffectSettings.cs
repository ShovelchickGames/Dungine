// 261211_code
// 261211_documentation

using Microsoft.Xna.Framework;

namespace Dungine.Data;

/// <summary>A spell's animation, such as <c>AppData/Genre/CardBattle/Effects/Fireball/Fireball.json</c>. Sizes are design pixels.</summary>
/// <param name="FlightSeconds">How long the projectile takes to reach its target.</param>
/// <param name="ArcHeight">How far its path bows upward.</param>
/// <param name="StartSpeedFraction">The speed on leaving, as a part of the average; it rises steadily from there.</param>
/// <param name="Projectile">What flies.</param>
/// <param name="Trail">What it leaves behind.</param>
/// <param name="ExplosionSeconds">How long the burst at the target lasts.</param>
/// <param name="Bursts">The images that swell and fade at the target, drawn in order.</param>
/// <param name="Sparks">The pieces thrown outward.</param>
/// <param name="ElectricArc">Optional electrical discharge drawn between the hand and target.</param>
/// <param name="ImpactSound">Optional WAV file played when the spell hits.</param>
internal sealed record SpellEffect(
    float FlightSeconds, float ArcHeight, float StartSpeedFraction, ProjectileStyle? Projectile, TrailStyle? Trail,
    float ExplosionSeconds, BurstStyle[] Bursts, SparkStyle? Sparks, ElectricArcStyle? ElectricArc = null,
    string? ImpactSound = null)
{
    /// <summary>Checks the values the animation could not run with.</summary>
    /// <param name="file">The effect's path, named in the error.</param>
    /// <returns>This effect.</returns>
    /// <exception cref="InvalidDataException">A time is zero or less, or a length or gap in the electric arc is out of range.</exception>
    public SpellEffect Validate(string file) =>
        FlightSeconds <= 0 || ExplosionSeconds <= 0
            ? throw new InvalidDataException($"{file}: \"flightSeconds\" and \"explosionSeconds\" must be above 0.")
            : ElectricArc is not { } arc
        || (arc.SegmentLength > 0 && arc.ImpactBranches >= 0
            && arc.MinBranchGap >= 1 && arc.MaxBranchGap >= arc.MinBranchGap)
            ? this
            : throw new InvalidDataException(
                $"{file}: \"electricArc\" needs a segmentLength above 0, impactBranches of at least 0, "
                + "a minBranchGap of at least 1 and a maxBranchGap no smaller than it.");
}

/// <summary>A flickering discharge with a bright core and a colored halo.</summary>
/// <param name="LengthFraction">How much of the hand-to-target path the charge occupies.</param>
/// <param name="Width">Width of the luminous core in design pixels.</param>
/// <param name="ImpactRadius">How far the discharge reaches around the target.</param>
/// <param name="CoreColor">Color at the center of the discharge.</param>
/// <param name="GlowColor">Color around the core.</param>
/// <param name="FlickersPerSecond">How often the discharge takes a new shape.</param>
/// <param name="ImpactShrinkFraction">How much smaller the reach at the target is as it begins.</param>
/// <param name="ImpactBranches">How many branches spread from the target.</param>
/// <param name="ImpactAngleJitter">How unevenly they are spaced, as a part of the space between two.</param>
/// <param name="ImpactMinReachFraction">The shortest such branch, as a part of the reach.</param>
/// <param name="SegmentLength">About how long each straight piece is.</param>
/// <param name="SegmentJitterFraction">How far the joints wander along the line, as a part of a piece.</param>
/// <param name="MainSpreadWidths">How far the main strike strays sideways, in core widths.</param>
/// <param name="BranchSpreadWidths">The same for lighter strikes and branches.</param>
/// <param name="MaxSpreadFraction">The most any strike strays, as a part of its length.</param>
/// <param name="MinBranchGap">The fewest pieces from one branch to the next.</param>
/// <param name="MaxBranchGap">The most pieces from one branch to the next.</param>
/// <param name="BranchMinForwardFraction">The least a branch leans forward, as a part of its spread.</param>
/// <param name="BranchWidthFraction">A branch's width as a part of its parent's.</param>
/// <param name="BranchOpacityFraction">A branch's strength as a part of its parent's.</param>
/// <param name="OuterGlowWidths">The outer halo's width, in core widths.</param>
/// <param name="OuterGlowOpacityFraction">The outer halo's strength.</param>
/// <param name="InnerGlowWidths">The inner halo's width, in core widths.</param>
/// <param name="InnerGlowOpacityFraction">The inner halo's strength.</param>
/// <param name="BranchDepth">How many levels of branches the main strike can grow.</param>
internal sealed record ElectricArcStyle(
    float LengthFraction, float Width, float ImpactRadius, Color CoreColor, Color GlowColor,
    float FlickersPerSecond, float ImpactShrinkFraction, int ImpactBranches, float ImpactAngleJitter,
    float ImpactMinReachFraction, float SegmentLength, float SegmentJitterFraction, float MainSpreadWidths,
    float BranchSpreadWidths, float MaxSpreadFraction, int MinBranchGap, int MaxBranchGap,
    float BranchMinForwardFraction, float BranchWidthFraction, float BranchOpacityFraction,
    float OuterGlowWidths, float OuterGlowOpacityFraction, float InnerGlowWidths, float InnerGlowOpacityFraction,
    int BranchDepth = 1);

/// <summary>The flying part of a spell.</summary>
/// <param name="Image">The image's path inside AppData.</param>
/// <param name="StartSize">Its width as it leaves.</param>
/// <param name="EndSize">Its width as it arrives.</param>
/// <param name="TurnDegreesPerSecond">How fast it spins.</param>
/// <param name="AlignToFlight">Whether the sprite's right edge leads along the flight path.</param>
internal sealed record ProjectileStyle(
    string Image, float StartSize, float EndSize, float TurnDegreesPerSecond, bool AlignToFlight = false);

/// <summary>The trail behind a projectile.</summary>
/// <param name="Image">The image's path inside AppData.</param>
/// <param name="Count">The number of pieces.</param>
/// <param name="SpacingSeconds">How far apart in time they follow.</param>
/// <param name="Size">The width of the newest piece.</param>
/// <param name="SwayPixels">How far a piece drifts to either side.</param>
/// <param name="SwayStepRadians">How far the drift's swing advances from one piece to the next.</param>
/// <param name="RisePixels">How far a piece rises while it shows.</param>
/// <param name="StartSizeFraction">A piece's first width as a part of the size it grows to.</param>
/// <param name="TurnStepDegrees">How much further round each piece is turned than the one before.</param>
internal sealed record TrailStyle(
    string Image, int Count, float SpacingSeconds, float Size,
    float SwayPixels, float SwayStepRadians, float RisePixels, float StartSizeFraction, float TurnStepDegrees);

/// <summary>One swelling image of an explosion.</summary>
/// <param name="Image">The image's path inside AppData.</param>
/// <param name="StartSize">Its width as it appears.</param>
/// <param name="EndSize">Its width as it vanishes.</param>
/// <param name="DelaySeconds">How long after the impact it appears.</param>
/// <param name="TurnDegrees">How far it turns while it shows.</param>
/// <param name="GrowthPower">How sharply it swells at first: 1 is steady, higher is quicker.</param>
/// <param name="DurationSeconds">How long it shows, or zero to use the rest of the explosion.</param>
internal sealed record BurstStyle(
    string Image, float StartSize, float EndSize, float DelaySeconds, float TurnDegrees, float GrowthPower,
    float DurationSeconds = 0);

/// <summary>The sparks thrown out by an explosion.</summary>
/// <param name="Image">The image's path inside AppData.</param>
/// <param name="Count">The number of sparks.</param>
/// <param name="Distance">About how far they travel.</param>
/// <param name="Size">Their width as they start.</param>
/// <param name="MinReachFraction">The shortest flight, as a part of the distance.</param>
/// <param name="FallPixels">How far they drop by the end.</param>
/// <param name="FadeStagger">How much sooner each of six groups of sparks fades than the one before.</param>
/// <param name="MinSizeFraction">The smallest spark's width as a part of the size.</param>
/// <param name="SizeStepFraction">How much wider each of five sizes is than the one before.</param>
/// <param name="ShrinkFraction">How much of its width a spark loses by the end.</param>
internal sealed record SparkStyle(
    string Image, int Count, float Distance, float Size, float MinReachFraction, float FallPixels,
    float FadeStagger, float MinSizeFraction, float SizeStepFraction, float ShrinkFraction);
