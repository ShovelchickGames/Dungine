// 261211_code
// 261211_documentation

using Dungine.Data;
using Dungine.Rules;
using Dungine.Scenes;
using Microsoft.Xna.Framework;
using Xunit;

namespace Dungine.Tests;

/// <summary>Tests the dungeon crawler's data, its movement on a floor and the shape of its first-person view.</summary>
public class DungeonTests
{
    // A corridor one cell wide and three long, running north from (0, 2) to (0, 0), walled on both sides and at the far end.
    private static readonly DungeonFloor Corridor = new LegacyFloorFile(1, "Test", "In.", new DungeonStart(0, 2, Facing.North), 1, 3,
        ["+#+", "# #", "+ +", "# #", "+ +", "# #", "+#+"]).Validate("test.json");

    /// <summary>A lit exit sign lights its own square and nothing beyond it, open or not.</summary>
    [Fact]
    public void ExitLightStaysInItsSquare()
    {
        var floor = new LegacyFloorFile(1, "Exit", "", new DungeonStart(2, 0, Facing.West), 3, 1,
            ["+#+#+#+", "#X    #", "+#+#+#+"]).Validate("exit");
        Assert.Equal(1, floor.ExitLightAt(0.5f, 0.5f, 2));
        Assert.True(floor.ExitLightAt(0.99f, 0.01f, 2) > 0);
        Assert.Equal(0, floor.ExitLightAt(1.01f, 0.5f, 2));
        Assert.Equal(0, floor.ExitLightAt(1.5f, 0.5f, 2));
    }

    /// <summary>The entrance has a sign only if set to, lit and swinging as set, and offers to leave only if allowed; the settings are saved.</summary>
    [Fact]
    public void EntranceSettingsAreKeptAndActedOn()
    {
        FloorDocument plain = FloorLibrary.Blank(1, "Floor 1", 4, 4);
        DungeonFloor without = plain.Validate("plain");
        Assert.Null(without.ExitSignAt(without.Start.X, without.Start.Y));
        Assert.False(without.OffersExit(without.Start.X, without.Start.Y));
        Assert.DoesNotContain("allowExit", plain.ToJson());

        FloorEditor editor = FloorEditor.From(plain);
        editor.Toggle(EntranceSetting.AllowExit);
        editor.Toggle(EntranceSetting.ExitSign);
        editor.Toggle(EntranceSetting.ExitSignSwing);
        Assert.True(editor.Toggle(FloorOptions.Entrance, 1, 1));
        string json = editor.ToFile().ToJson();
        Assert.Contains("\"allowExit\": true, \"exitSign\": true, \"exitSignSwing\": true", json);

        DungeonFloor floor = editor.ToFile().Validate("set");
        Assert.True(floor.OffersExit(1, 1));
        Assert.False(floor.OffersExit(2, 1));
        Assert.Equal(new HangingExitSign(Lit: false, Swings: true), floor.ExitSignAt(1, 1));
        Assert.Equal(0, floor.ExitLightAt(1.5f, 1.5f, 2));
    }

    /// <summary>A lit sign reflects on nearby surfaces and the reflections follow its swing.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ExitSignProjectsMovingReflections(bool lit)
    {
        DungeonFloor floor = new LegacyFloorFile(1, "Exit", "", new DungeonStart(0, 0, Facing.North, ExitSign: true, ExitSignLit: lit, ExitSignSwing: true), 1, 2,
            ["+#+", "# #", "+ +", "# #", "+#+"]).Validate("exit");
        List<DungeonFace> faces = DungeonViewGeometry.Build(floor, new DungeonPosition(0, 1, Facing.North), new Rectangle(0, 0, 600, 400), 4, 0.6f);

        Assert.Equal(lit, faces.Any(face => face.Kind == DungeonFaceKind.ExitGlow));
        Assert.Equal(lit, faces.Any(face => face.Kind == DungeonFaceKind.ExitWallGlow));
        DungeonFace[] ceiling = [.. faces.Where(face => face.Kind == DungeonFaceKind.ExitCeilingGlow)];
        Assert.Equal(lit ? 1 : 0, ceiling.Length);
        if (lit)
        {
            List<DungeonFace> swung = DungeonViewGeometry.Build(floor, new DungeonPosition(0, 1, Facing.North),
                new Rectangle(0, 0, 600, 400), 4, 0.6f, exitSwing: 0.10f);
            DungeonFace swungCeiling = Assert.Single(swung, face => face.Kind == DungeonFaceKind.ExitCeilingGlow);
            Assert.NotEqual(ceiling[0].Corners[0], swungCeiling.Corners[0]);
            Assert.NotEqual(faces.First(face => face.Kind == DungeonFaceKind.ExitWallGlow).Corners[0],
                swung.First(face => face.Kind == DungeonFaceKind.ExitWallGlow).Corners[0]);
        }
    }

    /// <summary>The lettering of a sign turns about its light.</summary>
    [Fact]
    public void ExitLetteringTurns()
    {
        DungeonFloor floor = new LegacyFloorFile(1, "Exit", "", new DungeonStart(0, 1, Facing.North), 1, 2,
            ["+#+", "#X#", "+ +", "# #", "+#+"]).Validate("exit");
        DungeonFace[] Labels(float spin) => [.. DungeonViewGeometry.Build(floor, new DungeonPosition(0, 1, Facing.North),
            new Rectangle(0, 0, 600, 400), 4, 0.6f, exitSpin: spin).Where(face => face.Kind == DungeonFaceKind.ExitCylinder)];

        Assert.NotEqual(Labels(0)[0].Corners[0], Labels(0.4f)[0].Corners[0]);
    }

    /// <summary>The swinging sign projects its chain, cylinder and cap behind any nearer wall.</summary>
    [Fact]
    public void ExitSignSwingsBehindNearerWalls()
    {
        DungeonFloor floor = new LegacyFloorFile(1, "Exit", "", new DungeonStart(0, 1, Facing.North), 1, 2,
            ["+#+", "#X#", "+#+", "# #", "+#+"]).Validate("exit");
        var position = new DungeonPosition(0, 1, Facing.North);
        var area = new Rectangle(0, 0, 600, 400);
        List<DungeonFace> still = DungeonViewGeometry.Build(floor, position, area, 4, 0.6f);
        List<DungeonFace> swung = DungeonViewGeometry.Build(floor, position, area, 4, 0.6f, exitSwing: 0.09f);

        DungeonFace label = still.First(face => face.Kind == DungeonFaceKind.ExitCylinder);
        Assert.NotEqual(label.Corners[0], swung.First(face => face.Kind == DungeonFaceKind.ExitCylinder).Corners[0]);
        Assert.Contains(still, face => face.Kind == DungeonFaceKind.ExitChain);
        Assert.Contains(still, face => face.Kind == DungeonFaceKind.ExitCap);
        Assert.True(still.FindLastIndex(face => face.Kind == DungeonFaceKind.Front)
            > still.FindLastIndex(face => face.Kind == DungeonFaceKind.ExitCylinder));
        Assert.True(label.ExitSurface!.Value.EndU > label.StartU);

        foreach (DungeonFace face in still.Where(face => face.ExitSurface.HasValue))
            Assert.All(face.Corners, corner => Assert.True(float.IsFinite(corner.X) && float.IsFinite(corner.Y)));
    }

    /// <summary>The shipped settings load and are valid, and every file they name exists.</summary>
    [Fact]
    public void ShippedDungeonLoads()
    {
        using var data = new GameData(TestAppData.Root);
        DungeonSettings settings = data.Load<DungeonSettings>(DungeonScene.SettingsFile).Validate(DungeonScene.SettingsFile);
        Assert.True(File.Exists(Path.Combine(TestAppData.Root, settings.Font)));
        Assert.True(File.Exists(Path.Combine(TestAppData.Root, settings.View.StoneTexture)));
        string[] stones = Assert.IsType<string[]>(settings.View.StoneVariants);
        Assert.Equal(3, stones.Length);
        Assert.All(stones, stone => Assert.True(File.Exists(Path.Combine(TestAppData.Root, stone))));
        Assert.True(File.Exists(Path.Combine(TestAppData.Root, settings.View.OakDoorTexture)));
        Assert.True(File.Exists(Path.Combine(TestAppData.Root, settings.View.SteelDoorTexture)));
        Assert.Contains(settings.Question, data.Load<DialogSettings>(DialogSettings.File).Dialogs.Keys);
        Assert.Equal(DialogAction.ReturnToTitle, data.Load<DialogSettings>(DialogSettings.File).Dialogs[settings.Question].OnConfirm);
    }

    /// <summary>The map sits inside the design area.</summary>
    [Fact]
    public void TheMapFitsTheDesignArea()
    {
        using var data = new GameData(TestAppData.Root);
        DungeonSettings settings = data.Load<DungeonSettings>(DungeonScene.SettingsFile);
        var design = new Rectangle(0, 0, settings.DesignWidth, settings.DesignHeight);

        Assert.True(design.Contains(settings.Map.Bounds), $"{settings.Map.Bounds} is outside the design area");
    }

    /// <summary>The view fills the window's height and sits at its right edge.</summary>
    [Theory]
    [InlineData(1280, 720)]
    [InlineData(1920, 1080)]
    [InlineData(1500, 500)]
    public void TheViewFillsTheWindowsHeightAndSitsAtItsRightEdge(int width, int height)
    {
        using var data = new GameData(TestAppData.Root);
        DungeonViewSettings view = data.Load<DungeonSettings>(DungeonScene.SettingsFile).View;

        Rectangle area = view.AreaIn(new Point(width, height));

        Assert.Equal(0, area.Y);
        Assert.Equal(height, area.Height);
        Assert.Equal(1.6, (double)area.Width / area.Height, 2);
        Assert.Equal(width, area.Right);
    }

    /// <summary>The view is flush right at full height, for several window sizes.</summary>
    [Theory]
    [InlineData(1280, 720, 128, 0, 1152, 720)]
    [InlineData(1920, 1080, 192, 0, 1728, 1080)]
    [InlineData(1500, 500, 700, 0, 800, 500)]
    public void TheViewIsFlushRightAtFullHeight(int width, int height, int x, int y, int viewWidth, int viewHeight) =>
        Assert.Equal(new Rectangle(x, y, viewWidth, viewHeight), DungeonLayout.ViewArea(new Point(width, height), 832, 520));

    /// <summary>A window too narrow for the view limits it by width, and the view keeps its shape.</summary>
    [Fact]
    public void ATooNarrowWindowLimitsTheViewByWidthAndKeepsItsShape()
    {
        Rectangle area = DungeonLayout.ViewArea(new Point(400, 900), 832, 520);

        Assert.Equal(400, area.Width);
        Assert.Equal(0, area.X);
        Assert.Equal(400, area.Right);
        Assert.Equal(250, area.Height);
        Assert.Equal((900 - 250) / 2, area.Y);
    }

    /// <summary>A window with no size leaves no view.</summary>
    [Fact]
    public void AWindowWithNoSizeLeavesNoView() =>
        Assert.Equal(Rectangle.Empty, DungeonLayout.ViewArea(new Point(0, 600), 832, 520));

    /// <summary>A blank floor fits inside the map's area, and the party's marker and facing mark sit on its cell.</summary>
    [Fact]
    public void MapFitsItsAreaAndMarksThePartyAndItsFacing()
    {
        using var data = new GameData(TestAppData.Root);
        DungeonSettings settings = data.Load<DungeonSettings>(DungeonScene.SettingsFile);
        DungeonFloor floor = FloorLibrary.Blank(1, "Floor 1", settings.BlankFloor.Width, settings.BlankFloor.Height).Validate("blank");

        (Point origin, int cell) = DungeonLayout.MapCells(settings.Map, floor.Width, floor.Height);
        var drawn = new Rectangle(origin.X, origin.Y, cell * floor.Width, cell * floor.Height);
        Assert.True(cell > 1);
        Assert.True(settings.Map.Bounds.Contains(drawn));

        var position = new DungeonPosition(3, 2, Facing.East);
        var cellArea = new Rectangle(origin.X + 3 * cell, origin.Y + 2 * cell, cell, cell);
        Assert.True(cellArea.Contains(DungeonLayout.PartyMarker(origin, cell, 3, 2)));
        Rectangle mark = DungeonLayout.FacingMark(origin, cell, position);
        Assert.True(mark.Center.X >= cellArea.Right - 1 && mark.Center.X <= cellArea.Right + 1);
        Assert.InRange(mark.Center.Y, cellArea.Center.Y - 1, cellArea.Center.Y + 1);
        Assert.True(DungeonLayout.FacingMark(origin, cell, position with { Facing = Facing.North }).Center.Y <= cellArea.Top + 1);
    }

    /// <summary>The party steps along open floor, is stopped by walls, and turns on the spot.</summary>
    [Fact]
    public void PartyStepsTurnsAndBumps()
    {
        var position = new DungeonPosition(0, 2, Facing.North);

        (position, bool blocked) = position.Apply(Corridor, DungeonMove.Forward);
        Assert.Equal((new DungeonPosition(0, 1, Facing.North), false), (position, blocked));
        (position, blocked) = position.Apply(Corridor, DungeonMove.StrafeLeft);
        Assert.Equal((new DungeonPosition(0, 1, Facing.North), true), (position, blocked));
        (position, _) = position.Apply(Corridor, DungeonMove.TurnRight);
        Assert.Equal(Facing.East, position.Facing);
        (position, blocked) = position.Apply(Corridor, DungeonMove.StrafeLeft);
        Assert.Equal((new DungeonPosition(0, 0, Facing.East), false), (position, blocked));
        (position, _) = position.Apply(Corridor, DungeonMove.TurnLeft);
        (position, _) = position.Apply(Corridor, DungeonMove.TurnLeft);
        Assert.Equal(Facing.West, position.Facing);
        (position, blocked) = position.Apply(Corridor, DungeonMove.Back);
        Assert.True(blocked);
        Assert.Equal((2, 1), new DungeonPosition(1, 1, Facing.West).Relative(-1, 0));
        Assert.True(Corridor.CellAt(-1, 0) == DungeonCell.Rock && Corridor.CellAt(1, 99) == DungeonCell.Rock);
    }

    /// <summary>
    /// In the corridor, the view shows the far wall straight ahead, centred and smaller with distance, the walls on
    /// both sides, and floor below and ceiling above; the pieces come furthest first.
    /// </summary>
    [Fact]
    public void CorridorViewShowsTheEndWallAndBothSides()
    {
        var view = new Rectangle(0, 0, 800, 500);
        List<DungeonFace> faces = DungeonViewGeometry.Build(Corridor, new DungeonPosition(0, 2, Facing.North), view, 4, 0.6f);

        // Straight ahead, the nearest wall face is the end of the corridor.
        DungeonFace end = CentredFronts(faces, view).MaxBy(face => face.Corners[3].Y - face.Corners[0].Y);
        // The end wall is three cells ahead: its face is at distance 2.6, so it is 0.6 / 2.6 of the view's height.
        Assert.Equal(500 * 0.6f / 2.6f, end.Corners[3].Y - end.Corners[0].Y, 2);
        Assert.Contains(faces, face => face.Kind == DungeonFaceKind.Side && face.Corners[0].X < view.Center.X);
        Assert.Contains(faces, face => face.Kind == DungeonFaceKind.Side && face.Corners[0].X > view.Center.X);
        Assert.Contains(faces, face => face.Kind == DungeonFaceKind.Floor && face.Corners[0].Y > view.Center.Y);
        Assert.Contains(faces, face => face.Kind == DungeonFaceKind.Ceiling && face.Corners[0].Y < view.Center.Y);
        Assert.Equal(DungeonFaceKind.Far, faces[0].Kind);
        Assert.All(faces, face => Assert.InRange(face.Fog, 0f, 1f));
        Assert.True(faces.IndexOf(end) < faces.FindLastIndex(face => face.Kind == DungeonFaceKind.Side),
            "the nearest walls are drawn after the far one");
    }

    /// <summary>A wall right in front of the party fills the view's height.</summary>
    [Fact]
    public void AWallAheadFillsTheView()
    {
        var view = new Rectangle(0, 0, 800, 500);
        List<DungeonFace> faces = DungeonViewGeometry.Build(Corridor, new DungeonPosition(0, 0, Facing.North), view, 4, 0.6f);
        DungeonFace wall = CentredFronts(faces, view).MaxBy(face => face.Corners[3].Y - face.Corners[0].Y);

        Assert.Equal(0, wall.Corners[0].Y, 2);
        Assert.Equal(500, wall.Corners[3].Y, 2);
    }

    /// <summary>The wall faces straight ahead of the party, in the middle of the view.</summary>
    private static IEnumerable<DungeonFace> CentredFronts(List<DungeonFace> faces, Rectangle view) =>
        faces.Where(face => face.Kind == DungeonFaceKind.Front
            && Math.Abs((face.Corners[0].X + face.Corners[1].X) / 2 - view.Center.X) < 0.5f);

    /// <summary>A door in the corridor's far end is drawn as a doorway over its wall, and a door beside the party as a side door.</summary>
    [Fact]
    public void DoorsAreDrawnAsDoors()
    {
        var view = new Rectangle(0, 0, 800, 500);
        DungeonFloor doors = new LegacyFloorFile(1, "Test", "In.", new DungeonStart(0, 1, Facing.North), 1, 2,
            ["+d+", "# #", "+ +", "# d", "+#+"]).Validate("test.json");
        List<DungeonFace> faces = DungeonViewGeometry.Build(doors, new DungeonPosition(0, 1, Facing.North), view, 4, 0.6f);

        Assert.Contains(faces, face => face.Kind == DungeonFaceKind.Door);
        Assert.Contains(faces, face => face.Kind == DungeonFaceKind.SideDoor && face.Corners[0].X > view.Center.X);
        // Each doorway is drawn straight after the stone it stands in, covering the same ground.
        for (int i = 0; i < faces.Count; i++)
        {
            if (faces[i].Kind is not (DungeonFaceKind.Door or DungeonFaceKind.SideDoor))
                continue;

            Assert.Equal(faces[i].Kind == DungeonFaceKind.Door ? DungeonFaceKind.Front : DungeonFaceKind.Side, faces[i - 1].Kind);
            Assert.Equal(faces[i - 1].Corners, faces[i].Corners);
        }
    }

    /// <summary>On a side wall a torch is turned toward the party, and one sharing the wall with a sign stands clear of it.</summary>
    [Theory]
    [InlineData("East", 1)]
    [InlineData("West", 0)]
    public void ASideWallTorchFacesThePartyAndKeepsOffTheSign(string wall, int column)
    {
        var view = new Rectangle(0, 0, 800, 500);
        // Two columns with nothing between them; the cell ahead of the party has its sign and torch on the outer wall.
        DungeonFloor hall = new LegacyFloorFile(1, "Test", "In.", new DungeonStart(column, 2, Facing.North), 2, 3,
            ["+#+#+", "#   #", "+ + +", "#   #", "+ + +", "#   #", "+#+#+"],
            Notes: [new DungeonCellNotes(column, 1, Message: "Beware the dog", Torches: FloorOptions.Letter(Enum.Parse<Facing>(wall)).ToString())]).Validate("test.json");
        List<DungeonFace> faces = DungeonViewGeometry.Build(hall, new DungeonPosition(column, 2, Facing.North), view, 4, 0.6f);

        DungeonFace torch = Assert.Single(faces, face => face.Kind == DungeonFaceKind.TorchSide);
        DungeonFace sign = Assert.Single(faces, face => face.Kind == DungeonFaceKind.SignBoardSide);
        float width = Math.Abs(torch.Corners[1].X - torch.Corners[0].X), height = torch.Corners[3].Y - torch.Corners[0].Y;
        Assert.True(width > 0.35f * height, $"the torch is seen edge on: {width} wide, {height} high");
        float middle = Math.Abs(torch.Corners.Average(corner => corner.X) - view.Center.X);
        Assert.All(sign.Corners, corner => Assert.True(Math.Abs(corner.X - view.Center.X) > middle));
    }

    // A room three cells across and three down with no walls inside it, a message in its middle cell.
    private static DungeonFloor Room(params DungeonCellNotes[] notes) => new LegacyFloorFile(
        1, "Test", "In.", new DungeonStart(1, 2, Facing.North), 3, 3,
        ["+#+#+#+", "#     #", "+ + + +", "#     #", "+ + + +", "#     #", "+#+#+#+"], Notes: notes).Validate("test.json");

    /// <summary>A message in a cell with a wall is a sign on that wall, seen when the party faces it from that cell.</summary>
    [Fact]
    public void AMessageOnAWallIsASign()
    {
        var view = new Rectangle(0, 0, 800, 500);
        DungeonFloor corridor = new LegacyFloorFile(1, "Test", "In.", new DungeonStart(0, 2, Facing.North), 1, 3,
            ["+#+", "# #", "+ +", "# #", "+ +", "# #", "+#+"], Notes: [new DungeonCellNotes(0, 0, Message: "Hi")]).Validate("test.json");

        Assert.Equal("Hi", corridor.MessageAt(0, 0));
        Assert.Equal(Facing.North, corridor.MessageWall(0, 0));
        Assert.Null(corridor.MessageAt(0, 1));
        List<DungeonFace> faces = DungeonViewGeometry.Build(corridor, new DungeonPosition(0, 2, Facing.North), view, 4, 0.6f);
        DungeonFace board = Assert.Single(faces, face => face.Kind == DungeonFaceKind.SignBoard);
        Assert.Equal((0, 0), board.Sign);
        Assert.Equal(DungeonSign.Of("Hi").Height, board.HeightCells, 4);
        Assert.DoesNotContain(faces, face => face.Kind == DungeonFaceKind.Post);

        // The board is on the end wall, drawn after it, and smaller than it.
        DungeonFace end = CentredFronts(faces, view).MaxBy(face => face.Corners[3].Y - face.Corners[0].Y);
        DungeonFace sign = board;
        Assert.True(faces.IndexOf(sign) > faces.IndexOf(end));
        Assert.True(sign.Corners[0].X > end.Corners[0].X && sign.Corners[2].X < end.Corners[2].X);
        Assert.True(sign.Corners[0].Y > end.Corners[0].Y && sign.Corners[2].Y < end.Corners[2].Y);

        // From the other end the sign, on the north wall, is behind the party; from the side it is on a side wall.
        Assert.DoesNotContain(DungeonViewGeometry.Build(corridor, new DungeonPosition(0, 0, Facing.South), view, 4, 0.6f),
            face => face.Kind is DungeonFaceKind.SignBoard or DungeonFaceKind.SignBoardSide);
        DungeonFloor east = new LegacyFloorFile(1, "Test", "In.", new DungeonStart(0, 2, Facing.North), 1, 3,
            ["+d+", "# #", "+ +", "# #", "+ +", "# #", "+#+"], Notes: [new DungeonCellNotes(0, 0, Message: "Hi")]).Validate("test.json");
        Assert.Equal(Facing.East, east.MessageWall(0, 0));
        Assert.Contains(DungeonViewGeometry.Build(east, new DungeonPosition(0, 2, Facing.North), view, 4, 0.6f),
            face => face.Kind == DungeonFaceKind.SignBoardSide && face.Sign == (0, 0) && face.Corners[0].X > view.Center.X);
    }

    /// <summary>A message in a cell with no wall is a signpost facing the party, and nothing is drawn for a floor with no messages.</summary>
    [Fact]
    public void AMessageWithoutAWallIsASignpost()
    {
        var view = new Rectangle(0, 0, 800, 500);
        DungeonFloor room = Room(new DungeonCellNotes(1, 1, Message: "Hi"));

        Assert.Null(room.MessageWall(1, 1));
        List<DungeonFace> faces = DungeonViewGeometry.Build(room, new DungeonPosition(1, 2, Facing.North), view, 4, 0.6f);
        Assert.Single(faces, face => face.Kind == DungeonFaceKind.Post);
        Assert.Single(faces, face => face.Kind == DungeonFaceKind.SignBoard);
        DungeonFace post = faces.Single(face => face.Kind == DungeonFaceKind.Post);
        Assert.InRange((post.Corners[0].X + post.Corners[1].X) / 2, view.Center.X - 1, view.Center.X + 1);
        Assert.True(faces.IndexOf(faces.Single(face => face.Kind == DungeonFaceKind.SignBoard)) > faces.IndexOf(post));

        Assert.DoesNotContain(Build(Room(), new DungeonPosition(1, 2, Facing.North), view),
            face => face.Kind is DungeonFaceKind.SignBoard or DungeonFaceKind.SignBoardSide or DungeonFaceKind.Post);
        // Standing in the cell with the post, it is not drawn on top of the party.
        Assert.DoesNotContain(Build(room, new DungeonPosition(1, 1, Facing.North), view), face => face.Kind == DungeonFaceKind.Post);
    }

    /// <summary>A torch is drawn on the wall of the side the cell notes, ahead or beside the party, never from behind, and not on a wall that is a door.</summary>
    [Fact]
    public void ATorchIsOnTheWallOfItsSide()
    {
        var view = new Rectangle(0, 0, 800, 500);
        DungeonFloor corridor = new LegacyFloorFile(1, "Test", "In.", new DungeonStart(0, 2, Facing.North), 1, 3,
            ["+#+", "# #", "+ +", "# #", "+ +", "# #", "+#+"],
            Notes: [new DungeonCellNotes(0, 0, Torches: "N"), new DungeonCellNotes(0, 1, Torches: "ES")]).Validate("test.json");

        Assert.True(corridor.HasTorch(0, 0, Facing.North));
        Assert.False(corridor.HasTorch(0, 0, Facing.South));
        Assert.True(corridor.HasTorch(0, 1, Facing.East) && corridor.HasTorch(0, 1, Facing.South));

        List<DungeonFace> faces = DungeonViewGeometry.Build(corridor, new DungeonPosition(0, 2, Facing.North), view, 4, 0.6f);
        DungeonFace ahead = Assert.Single(faces, face => face.Kind == DungeonFaceKind.Torch);
        Assert.Equal(DungeonFaceKind.TorchSide, Assert.Single(faces, face => face.Kind == DungeonFaceKind.TorchSide).Kind);
        Assert.True(ahead.Corners[0].X < view.Center.X && ahead.Corners[1].X > view.Center.X);
        Assert.True(ahead.HeightCells > 0.4f);

        // From the other end the wall ahead (the south wall of the last cell) has no torch.
        List<DungeonFace> back = DungeonViewGeometry.Build(corridor, new DungeonPosition(0, 0, Facing.South), view, 4, 0.6f);
        Assert.DoesNotContain(back, face => face.Kind == DungeonFaceKind.Torch);
    }

    /// <summary>Each torch has its own seed, and its flicker scales the light it throws and the faces that show it.</summary>
    [Fact]
    public void EachTorchFlickersOnItsOwn()
    {
        var view = new Rectangle(0, 0, 800, 500);
        DungeonFloor corridor = new LegacyFloorFile(1, "Test", "In.", new DungeonStart(0, 5, Facing.North), 1, 6,
            ["+#+", "# #", "+ +", "# #", "+ +", "# #", "+ +", "# #", "+ +", "# #", "+ +", "# #", "+#+"],
            Notes: [new DungeonCellNotes(0, 0, Torches: "N")]).Validate("test.json");
        float steady = corridor.LightAt(0.5f, 1.5f);

        corridor.TorchFlicker = _ => 0.5f;
        Assert.Equal(steady * 0.5f, corridor.LightAt(0.5f, 1.5f), 3);
        corridor.TorchFlicker = seed => seed == DungeonFloor.TorchSeed(0, 0, Facing.North, 0) ? 0 : 1;
        Assert.Equal(0, corridor.LightAt(0.5f, 1.5f));

        Assert.NotEqual(DungeonFloor.TorchSeed(0, 0, Facing.North, 0), DungeonFloor.TorchSeed(0, 0, Facing.South, 0));
        Assert.NotEqual(DungeonFloor.TorchSeed(0, 0, Facing.North, 1), DungeonFloor.TorchSeed(0, 0, Facing.North, 2));
        Assert.NotEqual(DungeonFloor.TorchSeed(0, 0, Facing.North, 0), DungeonFloor.TorchSeed(1, 0, Facing.North, 0));
        List<DungeonFace> faces = DungeonViewGeometry.Build(corridor, new DungeonPosition(0, 2, Facing.North), view, 6, 0.6f);
        Assert.Equal(DungeonFloor.TorchSeed(0, 0, Facing.North, 0), faces.First(face => face.Kind == DungeonFaceKind.Torch).TorchSeed);
        Assert.Equal(DungeonFloor.TorchSeed(0, 0, Facing.North, 0), faces.First(face => face.Kind == DungeonFaceKind.Glow).TorchSeed);
    }

    /// <summary>Torchlight is full at the torch, fades with distance to nothing at its reach, and a view puts a glow behind each torch and light on the walls near it.</summary>
    [Fact]
    public void TorchesLightWhatIsNearThem()
    {
        var view = new Rectangle(0, 0, 800, 500);
        DungeonFloor corridor = new LegacyFloorFile(1, "Test", "In.", new DungeonStart(0, 5, Facing.North), 1, 6,
            ["+#+", "# #", "+ +", "# #", "+ +", "# #", "+ +", "# #", "+ +", "# #", "+ +", "# #", "+#+"],
            Notes: [new DungeonCellNotes(0, 0, Torches: "N")]).Validate("test.json");

        float atTorch = corridor.LightAt(0.5f, 0.05f);
        Assert.True(atTorch > 0.9f && atTorch <= 1);
        Assert.True(corridor.LightAt(0.5f, 1.5f) < atTorch && corridor.LightAt(0.5f, 1.5f) > 0);
        Assert.Equal(0, corridor.LightAt(0.5f, 0.05f + DungeonFloor.LightReach + 0.1f));

        List<DungeonFace> faces = DungeonViewGeometry.Build(corridor, new DungeonPosition(0, 2, Facing.North), view, 6, 0.6f);
        int glow = faces.FindIndex(face => face.Kind == DungeonFaceKind.Glow);
        int torch = faces.FindIndex(face => face.Kind == DungeonFaceKind.Torch);
        Assert.True(glow >= 0 && torch == glow + 1);
        Assert.Equal((0, 0), faces[torch].Sign);
        Assert.Contains(faces, face => face.Kind == DungeonFaceKind.Side && face.Light > 0);
        Assert.Contains(faces, face => face.Kind == DungeonFaceKind.Floor && face.Light > 0);

        // Far from any torch there is no light and no glow.
        List<DungeonFace> dark = DungeonViewGeometry.Build(corridor, new DungeonPosition(0, 5, Facing.South), view, 2, 0.6f);
        Assert.DoesNotContain(dark, face => face.Light > 0 || face.Kind is DungeonFaceKind.Glow or DungeonFaceKind.Torch);
    }

    /// <summary>A wall, a door or rock stops torchlight; an open edge does not.</summary>
    [Fact]
    public void WallsAndDoorsStopTorchlight()
    {
        // Two cells side by side with the torch on the north wall of the left one; the edge between them is varied.
        DungeonFloor Pair(char between) => new LegacyFloorFile(1, "Test", "In.", new DungeonStart(0, 0, Facing.East), 2, 1,
            ["+#+#+", $"# {between} #", "+#+#+"], Notes: [new DungeonCellNotes(0, 0, Torches: "N")]).Validate("test.json");

        float open = Pair(' ').LightAt(1.5f, 0.5f);
        Assert.True(open > 0);
        Assert.Equal(0, Pair('#').LightAt(1.5f, 0.5f));
        Assert.Equal(0, Pair('d').LightAt(1.5f, 0.5f));
        // The same wall that stops the light still lights the face of it that the torch looks at.
        Assert.True(Pair('#').LightAt(0.99f, 0.5f) > 0);
    }

    /// <summary>The faces in a Darkness cell are marked dark, and one a torch lights has light, while a lit cell's faces are not dark.</summary>
    [Fact]
    public void DarknessCellsAreDarkUnlessATorchLightsThem()
    {
        var view = new Rectangle(0, 0, 800, 500);
        // A corridor of three cells, the middle one a Darkness cell ('~'), a torch on the far wall.
        DungeonFloor corridor = new LegacyFloorFile(1, "Test", "In.", new DungeonStart(0, 2, Facing.North), 1, 3,
            ["+#+", "# #", "+ +", "#~#", "+ +", "# #", "+#+"],
            Notes: [new DungeonCellNotes(0, 0, Torches: "N")]).Validate("test.json");

        Assert.True(corridor.IsDark(0, 1) && !corridor.IsDark(0, 0));
        List<DungeonFace> faces = DungeonViewGeometry.Build(corridor, new DungeonPosition(0, 2, Facing.North), view, 4, 0.6f);
        Assert.Contains(faces, face => face.Dark);
        Assert.Contains(faces, face => face.Dark && face.Light > 0);
    }

    /// <summary>The floor and ceiling are drawn cell by cell, so Darkness to one side does not spread across the view.</summary>
    [Fact]
    public void DarknessToOneSideDarkensOnlyItsOwnFloorAndCeiling()
    {
        var view = new Rectangle(0, 0, 800, 500);
        // An open room with a Darkness cell ahead and to the left of the party.
        DungeonFloor room = new LegacyFloorFile(1, "Test", "In.", new DungeonStart(1, 2, Facing.North), 3, 3,
            ["+#+#+#+", "#     #", "+ + + +", "#~    #", "+ + + +", "#     #", "+#+#+#+"]).Validate("test.json");

        List<DungeonFace> faces = Build(room, new DungeonPosition(1, 2, Facing.North), view);
        foreach (DungeonFaceKind kind in new[] { DungeonFaceKind.Floor, DungeonFaceKind.Ceiling })
        {
            DungeonFace dark = Assert.Single(faces, face => face.Kind == kind && face.Dark);
            Assert.True(dark.Corners.Max(corner => corner.X) < view.Center.X);
        }
    }

    /// <summary>A signpost and its board in a Darkness cell are dark.</summary>
    [Fact]
    public void ASignpostInDarknessIsDark()
    {
        var view = new Rectangle(0, 0, 800, 500);
        DungeonFloor room = new LegacyFloorFile(1, "Test", "In.", new DungeonStart(1, 2, Facing.North), 3, 3,
            ["+#+#+#+", "#     #", "+ + + +", "#  ~  #", "+ + + +", "#     #", "+#+#+#+"],
            Notes: [new DungeonCellNotes(1, 1, Message: "Hi")]).Validate("test.json");

        List<DungeonFace> faces = Build(room, new DungeonPosition(1, 2, Facing.North), view);
        Assert.True(faces.Single(face => face.Kind == DungeonFaceKind.Post).Dark);
        Assert.True(faces.Single(face => face.Kind == DungeonFaceKind.SignBoard).Dark);
    }

    private static List<DungeonFace> Build(DungeonFloor floor, DungeonPosition position, Rectangle view) =>
        DungeonViewGeometry.Build(floor, position, view, 4, 0.6f);

    /// <summary>A door a key is linked to stays shut until the party holds that very key; no other key opens it.</summary>
    [Fact]
    public void ALockedDoorOpensOnlyForItsOwnKey()
    {
        DungeonFloor floor = new LegacyFloorFile(1, "Test", "In.", new DungeonStart(0, 0, Facing.East), 3, 1,
            ["+#+#+#+", "#K Kd #", "+#+#+#+"],
            Notes: [new DungeonCellNotes(1, 0, KeyDoor: new DungeonEdgeMark(2, 0, Facing.West))]).Validate("Test.json", new DungeonLimits(24, 99));
        var own = new HashSet<DungeonPoint> { new(1, 0) };
        var other = new HashSet<DungeonPoint> { new(0, 0) };

        Assert.True(floor.IsLocked(1, 0, Facing.East));
        Assert.True(floor.IsLocked(2, 0, Facing.West));
        Assert.False(floor.CanStep(1, 0, Facing.East));
        Assert.False(floor.CanStep(1, 0, Facing.East, other));
        Assert.True(floor.CanStep(1, 0, Facing.East, own));
        Assert.True(floor.CanStep(2, 0, Facing.West, own));
        Assert.True(floor.CanStep(0, 0, Facing.East));
        Assert.True(new DungeonPosition(1, 0, Facing.East).Apply(floor, DungeonMove.Forward, own) is { Blocked: false });
        Assert.True(new DungeonPosition(1, 0, Facing.East).Apply(floor, DungeonMove.Forward) is { Blocked: true });
    }

    /// <summary>A quarter turn right goes north, east, south, west and round again, and each way steps one cell along it.</summary>
    [Fact]
    public void FacingsTurnRoundAndStepOneCell()
    {
        Assert.Equal([Facing.East, Facing.South, Facing.West, Facing.North], Enum.GetValues<Facing>().Select(facing => Facings.Turned(facing, 1)));
        Assert.All(Enum.GetValues<Facing>(), facing => Assert.Equal(facing, Facings.Turned(facing, 4)));
        Assert.Equal(Facing.West, Facings.Turned(Facing.North, 3));
        Assert.All(Enum.GetValues<Facing>(), facing =>
            Assert.Equal(new DungeonPosition(2, 2, facing).Relative(1, 0), (2 + Facings.Step(facing).X, 2 + Facings.Step(facing).Y)));
    }

    /// <summary>A door's face seen from the cell beyond is on the facing side of that cell, and from there leads back.</summary>
    [Fact]
    public void TheFaceBeyondADoorIsSeenFromTheNextCell()
    {
        Assert.Equal(new DungeonEdgeMark(3, 1, Facing.South), new DungeonEdgeMark(3, 2, Facing.North).FaceBeyond());
        Assert.Equal(new DungeonEdgeMark(4, 2, Facing.West), new DungeonEdgeMark(3, 2, Facing.East).FaceBeyond());
        Assert.All(Enum.GetValues<Facing>(), side =>
            Assert.Equal(new DungeonEdgeMark(3, 2, side), new DungeonEdgeMark(3, 2, side).FaceBeyond().FaceBeyond()));
    }
}
