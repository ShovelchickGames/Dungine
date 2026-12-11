// 261211_code
// 261211_documentation

using Dungine.Data;
using Dungine.Rules;
using Dungine.Scenes;
using Microsoft.Xna.Framework;
using Xunit;

namespace Dungine.Tests;

/// <summary>Tests the swing of a door: choosing which way it opens, saving that, and the pieces drawn while it swings.</summary>
public class DoorOpeningTests
{
    private static readonly string AppData = Path.Combine(AppContext.BaseDirectory, "AppData");

    // A door on the east side of (1, 1), seen from (1, 1) and, from the other side, from (2, 1).
    private static (FloorEditor Editor, DungeonEdgeMark Near, DungeonEdgeMark Far) WithDoor()
    {
        FloorEditor editor = FloorEditor.From(FloorLibrary.Blank(1, "Test", 4, 4));
        var near = new DungeonEdgeMark(1, 1, Facing.East);
        Assert.True(editor.Toggle(FloorOptions.ForSide(FloorOptions.VisibleDoor, near.Side), near.X, near.Y, DungeonDoorStyle.Oak));
        return (editor, near, new DungeonEdgeMark(2, 1, Facing.West));
    }

    private static DungeonFloor Saved(FloorEditor editor) => editor.ToFile().Validate("Saved.json");

    /// <summary>The way a door opens is saved with the face it is set on, and loads back.</summary>
    [Theory]
    [InlineData(DoorDetails.Inward)]
    [InlineData(DoorDetails.Outward)]
    public void TheWayADoorOpensRoundTrips(string opens)
    {
        (FloorEditor editor, DungeonEdgeMark near, DungeonEdgeMark far) = WithDoor();
        editor.SetDoorDetails(near, new DoorDetails(Opens: opens));
        Assert.Equal(opens, editor.DetailsAt(near).Opens);

        DungeonFloor floor = Saved(editor);
        Assert.Equal(opens, floor.DetailsAt(near)?.Opens);
        Assert.Null(floor.DetailsAt(far));
        FloorEditor again = FloorEditor.From(FloorDocument.Parse(editor.ToFile().ToJson(), "Again.json", FloorRegistry.Default));
        Assert.Equal(opens, again.DetailsAt(near).Opens);

        // Choosing nothing again leaves no trace of it in the file.
        editor.SetDoorDetails(near, new DoorDetails());
        Assert.Null(Saved(editor).DetailsAt(near));
    }

    /// <summary>A way of opening the editor does not know is refused, and a file that has one is not valid.</summary>
    [Fact]
    public void AnUnknownWayOfOpeningIsRefused()
    {
        (FloorEditor editor, DungeonEdgeMark near, _) = WithDoor();
        editor.SetDoorDetails(near, new DoorDetails(Opens: "sideways"));
        Assert.Equal("", editor.DetailsAt(near).Opens);

        editor.SetDoorDetails(near, new DoorDetails(Opens: DoorDetails.Inward));
        string json = editor.ToFile().ToJson().Replace("\"inward\"", "\"sideways\"");
        Assert.Throws<InvalidDataException>(() => FloorDocument.Parse(json, "Bad.json", FloorRegistry.Default).Validate("Bad.json"));
    }

    /// <summary>A door swings away from the party unless one of its faces says otherwise, and the party's own face has the say.</summary>
    [Fact]
    public void ADoorSwingsAwayFromThePartyUnlessAFaceSaysOtherwise()
    {
        (FloorEditor editor, DungeonEdgeMark near, DungeonEdgeMark far) = WithDoor();
        Assert.Equal(DoorSwing.Away, Saved(editor).SwingOf(near));
        Assert.Equal(DoorSwing.Away, Saved(editor).SwingOf(far));

        // Seen from (1, 1), inward is into (1, 1): toward a party there, and away from one coming the other way.
        editor.SetDoorDetails(near, new DoorDetails(Opens: DoorDetails.Inward));
        Assert.Equal(DoorSwing.Toward, Saved(editor).SwingOf(near));
        Assert.Equal(DoorSwing.Away, Saved(editor).SwingOf(far));

        editor.SetDoorDetails(near, new DoorDetails(Opens: DoorDetails.Outward));
        Assert.Equal(DoorSwing.Away, Saved(editor).SwingOf(near));
        Assert.Equal(DoorSwing.Toward, Saved(editor).SwingOf(far));

        // The face the party leaves by has the say over the other.
        editor.SetDoorDetails(far, new DoorDetails(Opens: DoorDetails.Outward));
        Assert.Equal(DoorSwing.Away, Saved(editor).SwingOf(near));
        Assert.Equal(DoorSwing.Away, Saved(editor).SwingOf(far));
    }

    private static readonly DoorLayout SingleLeaf = new([(0.12f, 0.88f)], [true], 0.12f);

    private static List<DungeonFace> Swinging(DoorSwing swing, float angle, DoorLayout? layout = null)
    {
        (FloorEditor editor, DungeonEdgeMark near, _) = WithDoor();
        var opening = new DoorOpening(near, layout ?? SingleLeaf, angle, swing);
        return DungeonViewGeometry.Build(Saved(editor), new DungeonPosition(near.X, near.Y, near.Side), new Rectangle(0, 0, 400, 300), 3, 0.6f, openings: new Dictionary<DungeonEdgeMark, DoorOpening> { [near] = opening });
    }

    /// <summary>A door in a side wall that stays open is drawn in pieces too, not as a flat door.</summary>
    [Fact]
    public void AnOpenDoorInASideWallIsDrawnInPieces()
    {
        FloorEditor editor = FloorEditor.From(FloorLibrary.Blank(1, "Test", 5, 4));
        var side = new DungeonEdgeMark(2, 1, Facing.South);
        Assert.True(editor.Toggle(FloorOptions.ForSide(FloorOptions.VisibleDoor, side.Side), side.X, side.Y, DungeonDoorStyle.Oak));
        var position = new DungeonPosition(0, 1, Facing.East);
        var area = new Rectangle(0, 0, 400, 300);

        List<DungeonFace> shut = DungeonViewGeometry.Build(Saved(editor), position, area, 4, 0.6f);
        Assert.Contains(shut, face => face.Kind == DungeonFaceKind.SideDoor);

        var open = new Dictionary<DungeonEdgeMark, DoorOpening> { [side] = new DoorOpening(side, SingleLeaf, 1.2f, DoorSwing.Away) };
        List<DungeonFace> faces = DungeonViewGeometry.Build(Saved(editor), position, area, 4, 0.6f, openings: open);
        Assert.DoesNotContain(faces, face => face.Kind == DungeonFaceKind.SideDoor);
        Assert.Contains(faces, face => face.Kind == DungeonFaceKind.DoorFrame);
        Assert.Contains(faces, face => face.Kind == DungeonFaceKind.DoorLeaf);
    }

    /// <summary>The two leaves of a double door in a side wall are drawn the farther first, so the nearer is not hidden by it.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void TheFartherLeafOfASideDoorIsDrawnFirst(bool toward)
    {
        DoorSwing swing = toward ? DoorSwing.Toward : DoorSwing.Away;
        FloorEditor editor = FloorEditor.From(FloorLibrary.Blank(1, "Test", 5, 4));
        var side = new DungeonEdgeMark(2, 1, Facing.South);
        Assert.True(editor.Toggle(FloorOptions.ForSide(FloorOptions.VisibleDoor, side.Side), side.X, side.Y, DungeonDoorStyle.Oak));
        var open = new Dictionary<DungeonEdgeMark, DoorOpening> { [side] = new DoorOpening(side, new DoorLayout([(0.04f, 0.48f), (0.52f, 0.96f)], [true, false], 0.1f), 1.3f, swing) };

        List<DungeonFace> leaves = DungeonViewGeometry.Build(Saved(editor), new DungeonPosition(0, 1, Facing.East), new Rectangle(0, 0, 400, 300), 4, 0.6f, openings: open)
            .Where(face => face.Kind == DungeonFaceKind.DoorLeaf).ToList();

        Assert.Equal(2, leaves.Count);
        float Height(DungeonFace face) => face.Corners[3].Y - face.Corners[0].Y + face.Corners[2].Y - face.Corners[1].Y;
        Assert.True(Height(leaves[0]) < Height(leaves[1]));
    }

    // The height on screen of the left or right edge of a leaf.
    private static float EdgeHeight(DungeonFace face, bool left) => left ? face.Corners[3].Y - face.Corners[0].Y : face.Corners[2].Y - face.Corners[1].Y;

    /// <summary>A swinging door is the stone round its doorway, its frame and its leaves, and not the whole door.</summary>
    [Fact]
    public void ASwingingDoorIsDrawnInPieces()
    {
        List<DungeonFace> faces = Swinging(DoorSwing.Away, 0.6f);

        Assert.DoesNotContain(faces, face => face.Kind == DungeonFaceKind.Door);
        Assert.Single(faces, face => face.Kind == DungeonFaceKind.DoorFrame);
        Assert.Single(faces, face => face.Kind == DungeonFaceKind.DoorLeaf);
        // The wall in front is cut round the doorway: a strip above it and a strip at each side.
        Assert.Equal(3, faces.Count(face => face.Kind == DungeonFaceKind.Front && face.Uv is not null));
        Assert.Contains(faces, face => face.Kind == DungeonFaceKind.Front && face.Uv == new Vector4(0, 0, 1, 0.12f));
    }

    /// <summary>A leaf swung away is drawn before the wall, which hides what is not in the doorway, and one swung toward after it.</summary>
    [Fact]
    public void ALeafIsDrawnBehindTheWallOrInFrontOfIt()
    {
        List<DungeonFace> away = Swinging(DoorSwing.Away, 0.6f);
        Assert.True(away.FindIndex(face => face.Kind == DungeonFaceKind.DoorLeaf) < away.FindIndex(face => face.Kind == DungeonFaceKind.DoorFrame));
        List<DungeonFace> toward = Swinging(DoorSwing.Toward, 0.6f);
        Assert.True(toward.FindIndex(face => face.Kind == DungeonFaceKind.DoorLeaf) > toward.FindIndex(face => face.Kind == DungeonFaceKind.DoorFrame));
    }

    /// <summary>The hinge stays where it is as the free end of a leaf goes away from the party, or comes toward it.</summary>
    [Fact]
    public void TheFreeEndOfALeafGoesAwayOrComesTowardTheParty()
    {
        DungeonFace closed = Swinging(DoorSwing.Away, 0).Single(face => face.Kind == DungeonFaceKind.DoorLeaf);
        Assert.Equal(EdgeHeight(closed, true), EdgeHeight(closed, false), 0.01f);

        // The hinge is at the left, so the right end is free.
        DungeonFace away = Swinging(DoorSwing.Away, 0.8f).Single(face => face.Kind == DungeonFaceKind.DoorLeaf);
        Assert.Equal(EdgeHeight(closed, true), EdgeHeight(away, true), 0.01f);
        Assert.True(EdgeHeight(away, false) < EdgeHeight(closed, false));
        Assert.True(away.Corners[1].X < closed.Corners[1].X);

        DungeonFace toward = Swinging(DoorSwing.Toward, 0.8f).Single(face => face.Kind == DungeonFaceKind.DoorLeaf);
        Assert.Equal(EdgeHeight(closed, true), EdgeHeight(toward, true), 0.01f);
        Assert.True(EdgeHeight(toward, false) > EdgeHeight(closed, false));
        Assert.All(toward.Corners, corner => Assert.True(float.IsFinite(corner.X) && float.IsFinite(corner.Y)));
    }

    /// <summary>A leaf on the right of a door hinges on its right, so its left end is the free one; each leaf of a double door turns the same way.</summary>
    [Fact]
    public void ALeafHingesWhereItsLayoutSays()
    {
        var right = new DoorLayout([(0.12f, 0.88f)], [false], 0.12f);
        DungeonFace leaf = Swinging(DoorSwing.Away, 0.8f, right).Single(face => face.Kind == DungeonFaceKind.DoorLeaf);
        DungeonFace closed = Swinging(DoorSwing.Away, 0, right).Single(face => face.Kind == DungeonFaceKind.DoorLeaf);
        Assert.Equal(EdgeHeight(closed, false), EdgeHeight(leaf, false), 0.01f);
        Assert.True(EdgeHeight(leaf, true) < EdgeHeight(closed, true));

        var pair = new DoorLayout([(0.12f, 0.5f), (0.5f, 0.88f)], [true, false], 0.12f);
        List<DungeonFace> leaves = [.. Swinging(DoorSwing.Away, 0.8f, pair).Where(face => face.Kind == DungeonFaceKind.DoorLeaf)];
        Assert.Equal([0, 1], leaves.Select(face => face.Leaf));
        Assert.True(leaves[0].Corners[1].X < leaves[1].Corners[0].X);
    }

    /// <summary>Every door picture has a shape file that says how to take it apart, and the settings for the swing are in range.</summary>
    [Fact]
    public void EveryDoorPictureHasAShapeAndTheSwingIsSet()
    {
        using var data = new GameData(AppData);
        foreach (string door in new[] { "OakDoor", "SteelDoor" })
        {
            foreach (char letter in "ABCDEF")
            {
                string picture = $"Genre/DungeonCrawler/Asset/{door}_{letter}.png";
                Assert.True(File.Exists(Path.Combine(AppData, picture)));
                string file = Path.ChangeExtension(picture, ".json");
                DoorShape shape = data.Load<DoorShape>(file).Validate(file);
                Assert.Equal(letter is 'C' or 'F' ? 2 : 1, shape.Leaves);
                Assert.Equal(letter is 'B' or 'E' ? "right" : "left", shape.Hinge);
            }
        }

        DungeonSettings settings = data.Load<DungeonSettings>("Genre/DungeonCrawler/UI/DungeonCrawlerUI.json").Validate("Genre/DungeonCrawler/UI/DungeonCrawlerUI.json");
        Assert.True(settings.View.DoorOpenSeconds > 0 && settings.View.DoorOpenDegrees is > 0 and < 90);
        Assert.Throws<InvalidDataException>(() => (settings with { View = settings.View with { DoorOpenDegrees = 90 } }).Validate("x"));
        Assert.Throws<InvalidDataException>(() => (settings with { View = settings.View with { DoorOpenSeconds = -1 } }).Validate("x"));
        Assert.Throws<InvalidDataException>(() => new DoorShape(3).Validate("x"));
        Assert.Throws<InvalidDataException>(() => new DoorShape(Hinge: "top").Validate("x"));
    }
}
