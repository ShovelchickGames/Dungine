// 261212_code
// 261212_documentation

using Dungine.Data;
using Dungine.Rules;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace Dungine.Scenes;

/// <summary>
/// The dungeon crawler: a first-person view of a grid dungeon that the party walks one cell at a time, against the
/// window's right edge with the space on the left kept for controls, and a top-down map of the level that stays hidden until the settings turn it on. A combat
/// square opens the card board over this screen until the fight is over. Everything it shows is set in
/// AppData/DungeonCrawler/UI/DungeonCrawlerUI.json and the floor it names.
/// </summary>
internal sealed partial class DungeonScene : IScene
{
    /// <summary>The crawler UI settings path inside AppData.</summary>
    internal const string SettingsFile = "Genre/DungeonCrawler/UI/DungeonCrawlerUI.json";

    // The two triangles that make up a four-cornered piece of the view.
    private static readonly int[] QuadTriangles = [0, 1, 2, 0, 2, 3];

    private readonly GraphicsDevice _device;
    private readonly DungeonSettings _settings;
    private readonly string _firstFloor;
    private readonly DungeonLimits _limits;
    private readonly GameData _data;
    private readonly Func<IScene> _leave;
    private bool _leaving;
    private string? _asks;
    private readonly Func<IScene>? _openEditor;
    private DungeonFloor _floor;
    private int _floorNumber;
    private readonly SpriteBatch _sprites;
    private readonly RoundedShapes _rounded;
    private readonly UiFont _font;
    private readonly BasicEffect _effect;
    private readonly RasterizerState _clipped = new() { CullMode = CullMode.None, ScissorTestEnable = true };
    private DungeonPosition _position;
    // Smooth movement: the step or turn being shown, and the one key press kept for when it ends.
    private readonly DungeonMovementSettings _movement;
    private DungeonMotion? _motion;
    private DungeonMove? _queuedMove;
    private DungeonTurnBlend? _turnBlend;
    // Where the next view built is seen from, when it is not from the party's own square.
    private (DungeonPosition Position, float Forward, float Lateral)? _viewPose;
    private DungeonPosition _drawnPosition;
    private Rectangle _drawnArea;
    private VertexPositionColorTexture[] _viewTriangles = [];
    private readonly List<(Texture2D? Texture, int Start, int Count)> _viewBatches = [];
    private readonly Texture2D[] _stone;
    private readonly Texture2D[] _dirt;
    private readonly Dictionary<string, Texture2D> _ceilings;
    private readonly Texture2D[] _torchFrames;
    private readonly Dictionary<DungeonDoorStyle, Texture2D> _doors;
    private readonly Dictionary<DungeonEdgeMark, RenderTarget2D> _letteredDoors = [];
    private readonly Dictionary<DungeonDoorStyle, (DoorShape Shape, Rectangle Bounds)> _doorParts;
    // The door the party is waiting for to swing open before it steps through, and for how long it has swung.
    private (DungeonEdgeMark Face, DungeonMove Move, DoorSwing Swing, DoorPieces Pieces)? _opening;
    private double _openingTime;
    // The doors that have swung open and stay open, by floor and by the face they are seen from (both faces of a door are kept).
    private readonly Dictionary<(int Floor, DungeonEdgeMark Face), (DoorSwing Swing, DoorPieces Pieces)> _openDoors = [];
    private readonly HashSet<Texture2D> _doorPieceTextures = [];
    private readonly Texture2D _glow;
    private readonly Texture2D _exitHalo;
    private readonly DungeonExitSignSettings _exitSign;
    private readonly RenderTarget2D _exitLettering;
    private double _time;
    private int _drawnTick;
    private bool _animated;
    private bool _exitAnimated;
    private int _drawnExitTick;
    private readonly Dictionary<(int X, int Y), RenderTarget2D> _signs = [];
    private KeyboardState _keyboardBefore;
    private GamePadState _gamePadBefore;
    private bool _inputSeen;
    // The card game being played over the dungeon, and what a loss goes back to.
    private GameBoardScene? _fight;
    private (int Floor, DungeonPosition From) _fightStart;
    // The combat squares won on each floor, which do not fight again while the party stays in the dungeon.
    private readonly Dictionary<int, HashSet<DungeonPoint>> _beaten = [];
    // The keys the party holds on each floor, by the cells they lay on: a key is picked up by stepping onto its cell.
    private readonly Dictionary<int, HashSet<DungeonPoint>> _keys = [];

    /// <summary>The width in pixels of the torch picture; it is twice as tall.</summary>
    private const int TorchPictureWidth = 96;

    /// <summary>The precomputed flame cycle runs at 60 frames per second.</summary>
    private const int FlickerRate = 60;
    private const int TorchFrameCount = 144;

    /// <summary>Gives a wandering value between -1 and 1 that never quite repeats: a few waves of different speeds added.</summary>
    /// <param name="t">The time, in seconds.</param>
    /// <returns>The value.</returns>
    private static float Wander(double t) => (float)((Math.Sin(t * 2.1) + 0.7 * Math.Sin(t * 3.7 + 1.3)
        + 0.5 * Math.Sin(t * 6.3 + 2.9) + 0.3 * Math.Sin(t * 11.3 + 0.4) + 0.2 * Math.Sin(t * 19.1)) / 2.7);

    /// <summary>
    /// Gives the picture of the flame of a torch at this moment: each torch starts at its own point in the cycle and runs a
    /// little faster or slower than the others, so no two flames move together.
    /// </summary>
    /// <param name="seed">The torch's seed, from <see cref="DungeonFloor.TorchSeed"/>.</param>
    /// <returns>The frame of the flame.</returns>
    private Texture2D FlameOf(int seed)
    {
        // In the synchronized style every torch is the same torch.
        if (_style.SyncTorches)
            seed = 0;
        int offset = seed % TorchFrameCount;
        float speed = 0.85f + 0.3f * ((seed >> 8) % 100) / 100f;
        return _torchFrames[((int)(_drawnTick * speed) + offset) % TorchFrameCount];
    }

    /// <summary>
    /// Tells how bright one torch is at this moment, from its seed: a wandering flicker of its own, which lights the walls it
    /// reaches and its glow alike. It dips well below and rises above 1 so the wall light visibly gutters.
    /// </summary>
    /// <param name="seed">The torch's seed, from <see cref="DungeonFloor.TorchSeed"/>.</param>
    /// <returns>The brightness, at least 0.15.</returns>
    private float FlickerOf(int seed)
    {
        if (_style.SyncTorches)
            seed = 0;
        double time = _drawnTick / (double)FlickerRate + (seed % 9973) * 0.37;
        double pace = 0.8 + 0.4 * ((seed >> 12) % 100) / 100.0;
        return Math.Max(0.15f, 0.82f + 0.3f * (float)Wander(time * 1.7 * pace) + 0.12f * (float)Wander(time * 7.3 * pace + 5) + 0.06f * (float)Wander(time * 17.9 * pace));
    }

    /// <summary>Lights a colour with the torches' light: warm amber-orange firelight, brighter by how much light there is.</summary>
    /// <param name="color">The colour in the dark.</param>
    /// <param name="light">The light, from 0; above 1 is no warmer than 1.</param>
    /// <returns>The lit colour, with the same alpha.</returns>
    private static Color Lit(Color color, float light)
    {
        Vector3 warm = Vector3.Lerp(Vector3.One, new Vector3(2.1f, 1.25f, 0.55f), Math.Min(1, light));
        Vector3 lit = Vector3.Clamp(color.ToVector3() * warm, Vector3.Zero, Vector3.One);
        return new Color(lit.X, lit.Y, lit.Z, color.A / 255f);
    }

    /// <summary>Loads the dungeon screen and puts the party at the floor's start.</summary>
    /// <param name="device">The graphics device to draw with.</param>
    /// <param name="data">The loader for the AppData files.</param>
    /// <param name="leave">Makes the screen the up stair of the top floor leads back to, the town.</param>
    /// <param name="openEditor">Makes the map editor, which a click in the view's upper-left corner opens; null where there is no Design Mode.</param>
    /// <param name="resume">The floor number and place to start at instead of the floor file's start, as when the editor closes.</param>
    /// <exception cref="InvalidDataException">The settings or the floor are not valid.</exception>
    public DungeonScene(GraphicsDevice device, GameData data, Func<IScene> leave, Func<IScene>? openEditor = null,
        (int Floor, DungeonPosition Position)? resume = null)
    {
        _device = device;
        _leave = leave;
        _openEditor = openEditor;
        _data = data;
        _settings = data.Load<DungeonSettings>(SettingsFile).Validate(SettingsFile);
        _movement = _settings.MovementOrDefault;
        _limits = DungeonLimits.Load(data);
        // The floors are the source's own where there is a source, as in the editor.
        _firstFloor = DungeonGameSettings.Load(data).Floor;
        data.KeepInSource(Path.GetDirectoryName(_firstFloor)!);
        FloorLibrary.EnsureFirst(data, _firstFloor, _settings.BlankFloor);
        _floor = data.LoadDungeonFloor(_firstFloor, _limits);
        if (resume is { } back)
        {
            string folder = Path.GetDirectoryName(_firstFloor)!.Replace('\\', '/');
            string file = $"{folder}/{FloorLibrary.FileName(back.Floor)}";
            // The floor may have been removed in the editor; then the party starts where the settings say.
            if (File.Exists(data.AssetPath(file)))
                _floor = data.LoadDungeonFloor(file, _limits);
            else
                resume = null;
        }

        _floor.TorchFlicker = FlickerOf;
        _floorNumber = _floor.Number;
        StartOverlays();
        StartOptions();
        Say(_floor.EntryMessage);
        _position = new DungeonPosition(_floor.Start.X, _floor.Start.Y, _floor.Start.Facing);
        // Back from the editor, to the same square, unless the edits made it rock or took it off the floor.
        if (resume is { } spot && spot.Position.X < _floor.Width && spot.Position.Y < _floor.Height
            && _floor.CellAt(spot.Position.X, spot.Position.Y) != DungeonCell.Rock)
            _position = spot.Position;
        _sprites = new SpriteBatch(device);
        _rounded = new RoundedShapes(device);
        _font = new UiFont(device, data, _settings.Font);
        Texture2D primaryStone = data.LoadMippedTexture(device, _settings.View.StoneTexture);
        _stone = _settings.View.StoneVariants is { } variants
            ? [primaryStone, .. variants.Select(file => data.LoadMippedTexture(device, file))]
            : [primaryStone, primaryStone, primaryStone, primaryStone];
        _dirt = _settings.View.DirtFloorTextures is { } dirtFiles ? [.. dirtFiles.Select(file => data.LoadMippedTexture(device, file))] : [];
        _ceilings = data.FloorRegistry.CeilingTiles.Select(tile => tile.Texture!).Distinct()
            .ToDictionary(name => name, name => data.LoadMippedTexture(device, $"Genre/DungeonCrawler/Asset/{name}.png"));
        const string torchAsset = "Genre/DungeonCrawler/Asset/TorchFixture.png";
        Color[]? fixture = null;
        if (File.Exists(data.AssetPath(torchAsset)))
        {
            Texture2D art = data.LoadTexture(device, torchAsset);
            if (art.Width == TorchPictureWidth && art.Height == 2 * TorchPictureWidth)
            {
                fixture = new Color[art.Width * art.Height];
                art.GetData(fixture);
            }
        }

        _torchFrames = new Texture2D[TorchFrameCount];
        for (int index = 0; index < _torchFrames.Length; index++)
        {
            var frame = new Texture2D(device, TorchPictureWidth, 2 * TorchPictureWidth);
            frame.SetData(TorchArt.PaintFrame(frame.Width, frame.Height, index / (float)TorchFrameCount, fixture));
            _torchFrames[index] = frame;
        }

        DungeonViewSettings view = _settings.View;
        Texture2D oak = data.LoadTexture(device, view.OakDoorTexture);
        Texture2D steel = data.LoadTexture(device, view.SteelDoorTexture);
        FittedDoor oakFit = DoorArt.Fit(device, oak);
        FittedDoor steelFit = DoorArt.Fit(device, steel);
        _doors = new()
        {
            [DungeonDoorStyle.Oak] = oakFit.Texture,
            // The coded arched door is retired for now; floors that still name it show the oak door.
            [DungeonDoorStyle.Arched] = oakFit.Texture,
            [DungeonDoorStyle.Steel] = steelFit.Texture,
        };
        var oakParts = (ShapeOf(data, view.OakDoorTexture), oakFit.Bounds);
        _doorParts = new()
        {
            [DungeonDoorStyle.Oak] = oakParts,
            [DungeonDoorStyle.Arched] = oakParts,
            [DungeonDoorStyle.Steel] = (ShapeOf(data, view.SteelDoorTexture), steelFit.Bounds),
        };
        _glow = new Texture2D(device, 64, 64);
        _glow.SetData(TorchArt.PaintGlow(64));
        _exitHalo = new Texture2D(device, 64, 64);
        _exitHalo.SetData(DungeonExitSign.PaintHalo(64));
        _effect = new BasicEffect(device)
        {
            VertexColorEnabled = true,
            Texture = _stone[0],
            FogColor = _settings.View.FogColor.ToVector3(),
            FogStart = _settings.View.NearDistance,
            FogEnd = _settings.View.NearDistance + _settings.View.Depth,
        };
        _exitSign = view.ExitSign ?? DungeonExitSignSettings.Default;
        _exitLettering = PrepareExitLettering();
        PrepareSigns();
        StartTorchParticles(data);
    }

    /// <summary>Reads what a door picture is made of from the <c>.json</c> file beside it.</summary>
    /// <param name="data">The loader for the AppData files.</param>
    /// <param name="texture">The picture's path inside AppData.</param>
    /// <returns>The shape.</returns>
    /// <exception cref="InvalidDataException">The file is missing or is not a door's shape.</exception>
    private static DoorShape ShapeOf(GameData data, string texture)
    {
        string file = Path.ChangeExtension(texture, ".json");
        return data.Load<DoorShape>(file).Validate(file);
    }

    /// <summary>
    /// Starts a door swinging open if the party's forward step goes through a visible door that it can open, cutting the door
    /// into its frame and leaves; the step is taken when the door has opened. A door that is already open is simply walked through.
    /// </summary>
    /// <param name="move">The move.</param>
    /// <returns><see langword="true"/> if a door started to open and the step waits for it.</returns>
    private bool StartOpening(DungeonMove move)
    {
        DungeonPosition at = _position;
        var face = new DungeonEdgeMark(at.X, at.Y, at.Facing);
        if (move != DungeonMove.Forward || !_style.Smooth || _settings.View.DoorOpenSeconds <= 0 || _opening is not null
            || _floor.EdgeToward(at.X, at.Y, at.Facing) != DungeonEdge.Door || !_floor.CanStep(at.X, at.Y, at.Facing, TakenKeys)
            || _openDoors.ContainsKey((_floorNumber, face)))
            return false;

        _opening = (face, move, _floor.SwingOf(face), CutDoor(face));
        _openingTime = 0;
        return true;
    }

    /// <summary>Cuts the door seen from a face into its frame and leaves.</summary>
    /// <param name="face">The face.</param>
    /// <returns>The pieces, which the caller disposes of.</returns>
    private DoorPieces CutDoor(DungeonEdgeMark face)
    {
        DungeonDoorStyle style = _floor.DoorStyleAt(face.X, face.Y, face.Side);
        (DoorShape shape, Rectangle bounds) = _doorParts[style];
        // A door with writing on it swings with its writing.
        Texture2D picture = _letteredDoors.TryGetValue(face, out RenderTarget2D? lettered) ? lettered : _doors[style];
        return DoorPieces.Cut(_device, picture, bounds, shape);
    }

    /// <summary>Keeps the door that has swung open open, from both of its faces.</summary>
    private void FinishOpening()
    {
        if (_opening is not { } done)
            return;

        _opening = null;
        _openDoors[(_floorNumber, done.Face)] = (done.Swing, done.Pieces);
        DungeonEdgeMark far = done.Face.FaceBeyond();
        // Seen from the other side the same leaves swing the other way.
        _openDoors[(_floorNumber, far)] = (done.Swing == DoorSwing.Away ? DoorSwing.Toward : DoorSwing.Away, CutDoor(far));
        _doorPieceTextures.Clear();
        foreach ((_, DoorPieces pieces) in _openDoors.Values)
        {
            _doorPieceTextures.Add(pieces.Frame);
            foreach (Texture2D leaf in pieces.Leaves)
                _doorPieceTextures.Add(leaf);
        }

        // The view built for the half-open door is built again.
        _drawnArea = Rectangle.Empty;
    }

    /// <summary>How far open the swinging door is, in radians; it eases in and out.</summary>
    private float OpeningAngle()
    {
        float done = Math.Clamp((float)(Sample(_openingTime) / _settings.View.DoorOpenSeconds), 0, 1);
        return MathHelper.ToRadians(_settings.View.DoorOpenDegrees) * done * done * (3 - 2 * done);
    }

    /// <summary>The doors on this floor that are open or opening, by face, with how far they are open.</summary>
    private Dictionary<DungeonEdgeMark, DoorOpening> OpenDoorsInView()
    {
        float open = MathHelper.ToRadians(_settings.View.DoorOpenDegrees);
        Dictionary<DungeonEdgeMark, DoorOpening> result = [];
        foreach (((int floor, DungeonEdgeMark face), (DoorSwing swing, DoorPieces pieces)) in _openDoors)
        {
            if (floor == _floorNumber)
                result[face] = new DoorOpening(face, pieces.Layout, open, swing);
        }

        if (_opening is { } door)
            result[door.Face] = new DoorOpening(door.Face, door.Pieces.Layout, OpeningAngle(), door.Swing);

        return result;
    }

    /// <summary>The frame and leaf textures of the open or opening door seen from a face.</summary>
    /// <param name="face">The face, if any.</param>
    /// <returns>The pieces, or <see langword="null"/> if the door is shut.</returns>
    private DoorPieces? PiecesOf(DungeonEdgeMark? face)
        => face is not { } mark ? null : _opening is { } door && door.Face == mark ? door.Pieces
            : _openDoors.TryGetValue((_floorNumber, mark), out var open) ? open.Pieces : null;

    /// <summary>Draws one repeat of the lettering and the red shade that wraps around the sign.</summary>
    /// <returns>The opaque texture for the cylinder's side.</returns>
    private RenderTarget2D PrepareExitLettering()
    {
        const int width = 256, height = 144;
        var picture = new RenderTarget2D(_device, width, height);
        _device.SetRenderTarget(picture);
        _device.Clear(_exitSign.BodyColor);
        _sprites.Begin(samplerState: SamplerState.LinearClamp);
        _rounded.Fill(_sprites, new Rectangle(0, 0, width, 7), 0, Color.Lerp(Color.Black, _exitSign.BodyColor, 0.54f));
        _rounded.Fill(_sprites, new Rectangle(0, height - 8, width, 8), 0,
            Color.Lerp(_exitSign.BodyColor, Color.White, 0.35f));
        _font.DrawMiddle(_sprites, _exitSign.Text, new Vector2(width / 2f, height / 2f), 90, _exitSign.TextColor, width - 32);
        _sprites.End();
        _device.SetRenderTarget(null);
        return picture;
    }

    /// <summary>Draws the writing of the floor's doors onto copies of their pictures, once for each door face that has writing.</summary>
    private void PrepareDoorWriting()
    {
        foreach (RenderTarget2D old in _letteredDoors.Values)
            old.Dispose();
        _letteredDoors.Clear();
        _font.SetTransform(Matrix.Identity);
        foreach (FloorObject item in _floor.Objects)
        {
            if (item.Id != "doorDetails" || item.Side is not { } side)
                continue;
            DoorDetails detail = DoorDetails.From(item);
            if (string.IsNullOrWhiteSpace(detail.Text) || !DoorDetails.TryInk(detail.Ink, out uint rgb))
                continue;

            Texture2D door = _doors[_floor.DoorStyleAt(item.X, item.Y, side)];
            var picture = new RenderTarget2D(_device, door.Width, door.Height);
            _device.SetRenderTarget(picture);
            _device.Clear(Color.Transparent);
            _sprites.Begin(samplerState: SamplerState.LinearClamp);
            _sprites.Draw(door, Vector2.Zero, Color.White);
            var ink = new Color((int)(rgb >> 16), (int)(rgb >> 8 & 255), (int)(rgb & 255));
            _font.DrawMiddle(_sprites, detail.Text,
                new Vector2(door.Width * 0.5f, door.Height * 0.43f), door.Height * 0.082f, ink, door.Width * 0.48f);
            _sprites.End();
            _device.SetRenderTarget(null);
            _letteredDoors.Add(new DungeonEdgeMark(item.X, item.Y, side), picture);
        }
    }

    /// <summary>
    /// Paints the board of every message on the floor: old wood (<see cref="WornWood"/>), the message in the board's
    /// size (<see cref="DungeonSign"/>) and a bolt in each corner. Each is kept as a picture the view draws on a wall or a signpost.
    /// </summary>
    private void PrepareSigns()
    {
        foreach (RenderTarget2D old in _signs.Values)
            old.Dispose();
        _signs.Clear();
        PrepareDoorWriting();

        DungeonViewSettings view = _settings.View;
        _font.SetTransform(Matrix.Identity);
        _rounded.SetTransform(Matrix.Identity);
        foreach (((int x, int y), string text) in _floor.Messages)
        {
            DungeonSign sign = DungeonSign.Of(text);
            (int width, int height) = sign.PixelSize;
            // The words, each line as large as the board allows; the wood keeps its gaps and cracks clear of them.
            float pad = height * 0.1f;
            float lineHeight = (height - 2 * pad) / sign.Lines.Length;
            float size = Math.Min(lineHeight * 0.82f, 26);
            float widest = width - 2 * pad - 6;
            var middles = new Vector2[sign.Lines.Length];
            var words = new Rectangle[sign.Lines.Length];
            for (int i = 0; i < sign.Lines.Length; i++)
            {
                middles[i] = new Vector2(width / 2f, pad + lineHeight * (i + 0.5f));
                float length = _font.Width(sign.Lines[i], size);
                float drawn = length > widest ? size * widest / length : size;
                float wide = Math.Min(length, widest), capital = _font.CapHeightFraction * drawn;
                // From a little above the capitals to the foot of the letters that hang below the line.
                words[i] = new Rectangle((int)(middles[i].X - wide / 2) - 2, (int)(middles[i].Y - capital / 2) - 1,
                    (int)wide + 5, (int)(capital + 0.2f * drawn) + 2);
            }

            using var wood = new Texture2D(_device, width, height);
            wood.SetData(WornWood.Paint(width, height, HashCode.Combine(x, y, _floor.Number), view.SignColor, view.SignBorderColor, words));

            var picture = new RenderTarget2D(_device, width, height);
            _device.SetRenderTarget(picture);
            _device.Clear(Color.Black);
            _sprites.Begin(samplerState: SamplerState.PointClamp);
            _sprites.Draw(wood, Vector2.Zero, Color.White);

            // The words, in the ink of the sign.
            for (int i = 0; i < sign.Lines.Length; i++)
                _font.DrawMiddle(_sprites, sign.Lines[i], middles[i], size, view.SignWritingColor, widest);

            // A bolt in each corner: a dark ring with a pale glint.
            int bolt = Math.Max(3, height / 14), inset = Math.Max(6, height / 9);
            foreach ((int bx, int by) in new[] { (inset, inset), (width - inset, inset), (inset, height - inset), (width - inset, height - inset) })
            {
                _rounded.Fill(_sprites, new Rectangle(bx - bolt / 2 - 1, by - bolt / 2 - 1, bolt + 2, bolt + 2), bolt / 2 + 1, view.SignBorderColor);
                _rounded.Fill(_sprites, new Rectangle(bx - bolt / 2, by - bolt / 2, bolt, bolt), bolt / 2, new Color(150, 150, 145));
                _rounded.Fill(_sprites, new Rectangle(bx - bolt / 4 - 1, by - bolt / 4 - 1, 2, 2), 1, new Color(225, 225, 220));
            }

            _sprites.End();
            _device.SetRenderTarget(null);
            _signs[(x, y)] = picture;
        }
    }

    /// <summary>The question Esc and the window's Close button ask here, a name in Game/Messages.json.</summary>
    public string Question => _settings.Question;

    /// <inheritdoc/>
    public bool ResizableWindow => true;

    /// <inheritdoc/>
    public string? TakeQuestion()
    {
        string? asked = _asks;
        _asks = null;
        return asked;
    }

    /// <summary>The party has said it will return to town.</summary>
    /// <param name="question">The question answered yes.</param>
    public void Confirmed(string question) => _leaving = question == _settings.EntranceQuestion;

    /// <summary>The floor the party is on and where, so a new screen can pick up from here.</summary>
    public (int Floor, DungeonPosition Position) Where => (_floorNumber, _position);

    /// <summary>The square in the view's upper-left corner that opens the map editor in Design Mode.</summary>
    internal static Rectangle EditorCorner(Rectangle view, int side) => new(view.X, view.Y, side, side);

    /// <inheritdoc/>
    public IScene Update(TimeSpan elapsed, SceneInput input)
    {
        if (_fight is not null)
        {
            UpdateFight(elapsed, input);
            return this;
        }

        _time += elapsed.TotalSeconds;
        double frameBefore = _frameTime;
        _frameTime = Sample(_time);
        AdvanceTorchParticles(_frameTime - frameBefore);
        if (_motion is not null)
        {
            _motion.Advance(elapsed.TotalSeconds);
            if (_motion.Finished)
                _motion = null;
        }

        if (_opening is { } swinging)
        {
            // Keys pressed while the door swings do not wait to be played afterwards.
            _keyboardBefore = Keyboard.GetState();
            _gamePadBefore = GamePad.GetState(PlayerIndex.One);
            _openingTime += elapsed.TotalSeconds;
            if (_openingTime >= _settings.View.DoorOpenSeconds)
            {
                FinishOpening();
                Move(swinging.Move, doorOpen: true);
            }

            return _leaving ? _leave() : this;
        }

        if (_openEditor is not null && input.Clicked && !_optionsOpen)
        {
            Rectangle area = ViewArea;
            int side = (int)MathF.Round(_settings.View.EditorCorner * area.Height / (float)_settings.View.Height);
            if (EditorCorner(area, side).Contains(input.Pointer))
                return _openEditor();
        }

        if (UpdateOptions(input))
        {
            // Keys pressed while the window is open do not move the party afterwards.
            _keyboardBefore = Keyboard.GetState();
            _gamePadBefore = GamePad.GetState(PlayerIndex.One);
            return this;
        }

        UpdateOverlays(input);

        KeyboardState keyboard = Keyboard.GetState();
        GamePadState gamePad = GamePad.GetState(PlayerIndex.One);
        // A key already held when the screen opens, such as the click or key that got here, does not move the party.
        if (!_inputSeen)
        {
            _keyboardBefore = keyboard;
            _gamePadBefore = gamePad;
            _inputSeen = true;
        }

        foreach ((DungeonMove move, InputBinding binding) in _settings.Keys.All)
        {
            if (binding.IsDown(keyboard, gamePad) && !binding.IsDown(_keyboardBefore, _gamePadBefore))
            {
                // A move made while another is still being shown waits for it to end.
                if (_motion is not null)
                    _queuedMove = move;
                else
                    Move(move);
            }

            // A combat square stops movement as soon as its encounter begins.
            if (_fight is not null)
                break;
        }

        if (_motion is null && _queuedMove is { } queued && _fight is null)
        {
            _queuedMove = null;
            Move(queued);
        }

        _keyboardBefore = keyboard;
        _gamePadBefore = gamePad;
        return _leaving ? _leave() : this;
    }

    /// <summary>Moves or turns the party, teleports it if it steps onto a teleporter, takes a stair or exit it steps onto, and starts the fight of a combat square.</summary>
    /// <param name="move">The move.</param>
    /// <param name="doorOpen"><see langword="true"/> if a door in the way has just swung open, so the step is taken at once.</param>
    private void Move(DungeonMove move, bool doorOpen = false)
    {
        if (!doorOpen && StartOpening(move))
            return;

        DungeonPosition before = _position;
        int floorBefore = _floorNumber;
        (DungeonPosition next, bool blocked) = _position.Apply(_floor, move, TakenKeys);
        _position = next;
        if (blocked)
            SayBlocked(before, move);
        if (!blocked && (next.X != before.X || next.Y != before.Y))
        {
            if (_floor.WarpFrom(_position.X, _position.Y) is { } arrival)
                _position = _position with { X = arrival.X, Y = arrival.Y };
            else if (_floor.CellAt(_position.X, _position.Y) == DungeonCell.Exit)
                _leaving = true;
            else
                TakeStairs();
            if (_floor.CellAt(_position.X, _position.Y) == DungeonCell.Key && TakenKeys.Add(new DungeonPoint(_position.X, _position.Y)))
                Say(_settings.Overlays.Text.KeyTaken);
            if (_floor.MessageAt(_position.X, _position.Y) is { Length: > 0 } message)
                Say(message);
            if (!_leaving && _floor.CombatAt(_position.X, _position.Y) is { } combat
                && !SquaresOn(_beaten, _floorNumber).Contains(new DungeonPoint(_position.X, _position.Y)))
                StartFight(combat, floorBefore, before);
            // Arriving by a stair is not walking back onto the entrance.
            else if (_floorNumber == floorBefore && _floor.OffersExit(_position.X, _position.Y))
                _asks = _settings.EntranceQuestion;
        }

        // Smooth movement shows a plain step or turn on its way; anything else (a wall, a stair, a teleporter, a fight) is shown at once.
        _motion = _style.Smooth && _fight is null && !_leaving && _floorNumber == floorBefore
            ? DungeonMotion.For(before, _position, move, _movement, _style.FramesPerSecond)
            : null;
        _queuedMove = null;
    }

    /// <summary>Gives the squares kept for one floor, such as the combats won or the keys taken there, making the set if it has none yet.</summary>
    /// <param name="byFloor">The squares by floor number.</param>
    /// <param name="floorNumber">The floor's number.</param>
    /// <returns>The floor's squares, which the dictionary keeps.</returns>
    private static HashSet<DungeonPoint> SquaresOn(Dictionary<int, HashSet<DungeonPoint>> byFloor, int floorNumber)
    {
        if (!byFloor.TryGetValue(floorNumber, out HashSet<DungeonPoint>? squares))
            byFloor[floorNumber] = squares = [];
        return squares;
    }

    /// <summary>Opens the card board against the mob of a combat square.</summary>
    /// <param name="combat">What the square names, a mob or <c>Random</c>.</param>
    /// <param name="floorBefore">The floor the party stepped from.</param>
    /// <param name="before">Where it stepped from.</param>
    private void StartFight(string combat, int floorBefore, DungeonPosition before)
    {
        DungeonCombatSettings settings = _settings.Combat;
        SideSettings opponent = DungeonCombat.Opponent(_data, settings.MobsFolder, combat, Random.Shared);
        _fightStart = (floorBefore, before);
        _fight = new GameBoardScene(_device, _data, encounter: new BoardEncounter(opponent, settings.LeaveButton));
    }

    /// <summary>
    /// Plays the fight, and when it is left returns to the dungeon. A won square stays quiet; after a loss the party is
    /// back where it stepped from, unless that was on another floor, and the square will fight again.
    /// </summary>
    /// <param name="elapsed">Time since the previous update.</param>
    /// <param name="input">What the player did.</param>
    private void UpdateFight(TimeSpan elapsed, SceneInput input)
    {
        GameBoardScene fight = _fight!;
        fight.Update(elapsed, input);
        if (fight.EncounterWinner is not { } winner)
            return;

        bool won = winner == Side.Player;
        Say(Template.Fill(won ? _settings.Overlays.Text.Won : _settings.Overlays.Text.Lost, ("mob", fight.OpponentName)));
        if (won)
            SquaresOn(_beaten, _floorNumber).Add(new DungeonPoint(_position.X, _position.Y));
        else if (_floorNumber == _fightStart.Floor)
            _position = _fightStart.From;
        fight.Dispose();
        _fight = null;
        // A key held as the board closes does not move the party.
        _inputSeen = false;
    }

    /// <inheritdoc/>
    public bool ClosesOnQuit => _fight?.ClosesOnQuit ?? false;

    /// <summary>The keys the party holds from the floor it is on.</summary>
    private HashSet<DungeonPoint> TakenKeys => SquaresOn(_keys, _floorNumber);

    /// <summary>
    /// Takes the stair the party has just stepped onto, if it is on one, to the floor below or above. The up stair of the
    /// top floor leaves the dungeon.
    /// </summary>
    private void TakeStairs()
    {
        DungeonCell cell = _floor.CellAt(_position.X, _position.Y);
        if (cell is not (DungeonCell.DownStairs or DungeonCell.UpStairs))
            return;

        bool down = cell == DungeonCell.DownStairs;
        string folder = Path.GetDirectoryName(_firstFloor)!.Replace('\\', '/');
        string file = $"{folder}/{FloorLibrary.FileName(_floorNumber + (down ? 1 : -1))}";
        if (!File.Exists(_data.AssetPath(file)))
        {
            // No floor above is the way out; no floor below is a dead end.
            if (down)
                Say(_settings.Overlays.Text.SealedDown);
            else
                _leaving = true;
            return;
        }

        _floor = _data.LoadDungeonFloor(file, _limits);
        PrepareSigns();
        // Seeds are only unique within a floor, so the last floor's torch particles go.
        _torchEmitters.Clear();
        _floor.TorchFlicker = FlickerOf;
        _floorNumber = _floor.Number;
        Say(down ? _floor.EntryMessage : Template.Fill(_settings.Overlays.Text.Ascend, ("floor", _floor.Name)));
        _position = _floor.Arrive(down ? DungeonCell.UpStairs : DungeonCell.DownStairs);
        _drawnArea = Rectangle.Empty;
    }

    /// <summary>The first-person view's area in the window, in pixels.</summary>
    private Rectangle ViewArea => _settings.View.AreaIn(new Point(_device.Viewport.Width, _device.Viewport.Height));

    /// <summary>The scale and offset that fit the design area against the window's top-right corner, where the map sits.</summary>
    private Matrix DesignToScreen
    {
        get
        {
            Viewport view = _device.Viewport;
            float scale = Math.Min((float)view.Width / _settings.DesignWidth, (float)view.Height / _settings.DesignHeight);
            return Matrix.CreateScale(scale, scale, 1) * Matrix.CreateTranslation(
                MathF.Round(view.Width - _settings.DesignWidth * scale), 0, 0);
        }
    }

    /// <inheritdoc/>
    public void Draw()
    {
        if (_fight is not null)
        {
            _fight.Draw();
            return;
        }

        Matrix transform = DesignToScreen;
        Rectangle area = ViewArea;
        DungeonMotion? motion = _motion;
        // A turn is drawn from two pictures made before anything goes to the window.
        Rectangle turnArea = Rectangle.Intersect(area, _device.Viewport.Bounds);
        bool turning = motion is { IsTurn: true } && turnArea.Width > 0 && turnArea.Height > 0;
        if (turning)
        {
            _turnBlend ??= new DungeonTurnBlend(_device);
            _turnBlend.Render(turnArea.Size, _settings.BackgroundColor,
                inside => DrawView(inside, (motion!.From, 0, 0)), inside => DrawView(inside, (motion!.To, 0, 0)));
        }

        _device.Clear(_settings.BackgroundColor);
        if (turning)
            _turnBlend!.Draw(turnArea, turnArea.Height * _settings.View.NearDistance, motion!.TurnRadians);
        else if (motion is not null)
            DrawView(area, motion.StepPose(_settings.View.NearDistance));
        else
            DrawView(area);

        _font.SetTransform(transform);
        _rounded.SetTransform(transform);
        _sprites.Begin(samplerState: SamplerState.LinearClamp, transformMatrix: transform);
        DrawOverlays();
        DrawOptions();
        _sprites.End();

        // The view's frame is in window pixels, not design pixels.
        _rounded.SetTransform(Matrix.Identity);
        _sprites.Begin(samplerState: SamplerState.LinearClamp);
        Panel(area, filled: false);
        _sprites.End();
    }

    /// <summary>Draws the first-person view, clipped to its area, with its walls fading into the distance.</summary>
    /// <param name="viewArea">The view's area in the window.</param>
    /// <param name="pose">Where to see it from, if not from the party's own square: a square, and how far ahead and to the right of its usual viewpoint.</param>
    private void DrawView(Rectangle viewArea, (DungeonPosition Position, float Forward, float Lateral)? pose = null)
    {
        DungeonViewSettings settings = _settings.View;
        Rectangle area = Rectangle.Intersect(viewArea, _device.Viewport.Bounds);
        if (area.Width <= 0 || area.Height <= 0)
            return;

        // Torchlight flickers, so a view with any is built again at each tick of the flame.
        int tick = (int)(_frameTime * FlickerRate);
        int exitTick = (int)(_frameTime * FlickerRate);
        if (pose is not null || area != _drawnArea || _position != _drawnPosition || _opening is not null || (_animated && tick != _drawnTick)
            || (_exitAnimated && exitTick != _drawnExitTick))
        {
            _drawnTick = tick;
            _drawnExitTick = exitTick;
            _viewPose = pose;
            _viewTriangles = BuildViewTriangles(area, settings);
            _viewPose = null;
            // A view seen from elsewhere is not kept: the next one is built again.
            _drawnArea = pose is null ? area : Rectangle.Empty;
            _drawnPosition = _position;
        }

        Viewport view = _device.Viewport;
        // Recover clip-space W from the distance stored in -Z so the texture
        // interpolates in perspective, while keeping the existing screen-space layout.
        _effect.Projection = new Matrix(
            2f / view.Width, 0, 0, 0,
            0, -2f / view.Height, 0, 0,
            1, -1, 0, -1,
            0, 0, 0, 0);
        _device.RasterizerState = _clipped;
        _device.ScissorRectangle = area;
        _device.DepthStencilState = DepthStencilState.None;
        foreach ((Texture2D? texture, int start, int count) in _viewBatches)
        {
            // Torches and doorways have clear surrounds: their pictures blend over the wall behind them, which is already drawn.
            _device.BlendState = texture == _glow || texture == _exitHalo || texture is not null && texture == _particleDot ? BlendState.Additive : Array.IndexOf(_torchFrames, texture) >= 0 ? BlendState.NonPremultiplied
                : texture is not null && (_doors.ContainsValue(texture) || texture is RenderTarget2D lettered && _letteredDoors.ContainsValue(lettered)
                    || _doorPieceTextures.Contains(texture) || _opening is { } open && (texture == open.Pieces.Frame || Array.IndexOf(open.Pieces.Leaves, texture) >= 0)) ? BlendState.AlphaBlend : BlendState.Opaque;
            bool textured = texture is not null;
            _effect.Texture = texture ?? _stone[0];
            _effect.TextureEnabled = textured;
            _effect.FogEnabled = textured;
            bool tile = texture is not null && (Array.IndexOf(_stone, texture) >= 0 || Array.IndexOf(_dirt, texture) >= 0 || _ceilings.ContainsValue(texture));
            _device.SamplerStates[0] = tile ? SamplerState.AnisotropicWrap : SamplerState.LinearClamp;
            foreach (EffectPass pass in _effect.CurrentTechnique.Passes)
            {
                pass.Apply();
                _device.DrawUserPrimitives(PrimitiveType.TriangleList, _viewTriangles, start, count / 3);
            }
        }
    }

    /// <summary>Builds consecutive batches of dungeon surfaces in painter order.</summary>
    /// <param name="area">The view rectangle in screen pixels.</param>
    /// <param name="settings">The projection and surface settings.</param>
    /// <returns>Triangles for the clipped view pass.</returns>
    private VertexPositionColorTexture[] BuildViewTriangles(Rectangle area, DungeonViewSettings settings)
    {
        _viewBatches.Clear();
        _animated = false;
        _exitAnimated = false;
        var vertices = new List<VertexPositionColorTexture>();
        float focalLength = area.Height * settings.NearDistance;
        float wave = MathF.Sin(MathHelper.TwoPi * (float)(_frameTime % _exitSign.SwingSeconds) / _exitSign.SwingSeconds);
        float swing = wave * MathHelper.ToRadians(_exitSign.SwingDegrees);
        float spin = _exitSign.SpinSeconds > 0 ? MathHelper.TwoPi * (float)(_frameTime % _exitSign.SpinSeconds) / _exitSign.SpinSeconds : 0;
        Dictionary<DungeonEdgeMark, DoorOpening> openings = OpenDoorsInView();
        foreach (DungeonFace face in DungeonViewGeometry.Build(_floor, _viewPose?.Position ?? _position, area, settings.Depth, settings.NearDistance,
            TakenKeys, _exitSign.LightRadius, swing, spin, _exitSign.UnlitBrightness, openings,
            _viewPose?.Forward ?? 0, _viewPose?.Lateral ?? 0))
        {
            Vector2[] corners = face.Corners;
            // A board is painted with its own picture; walls share the stone; the rest is flat colour.
            Texture2D? texture = face.Kind switch
            {
                DungeonFaceKind.Floor when face.FloorStyle >= 0 && face.FloorStyle < _dirt.Length => _dirt[face.FloorStyle],
                DungeonFaceKind.Ceiling when face.CeilingTexture is { } ceiling => _ceilings.GetValueOrDefault(ceiling),
                DungeonFaceKind.Front or DungeonFaceKind.Side => _stone[face.WallStyle],
                DungeonFaceKind.DoorFrame => PiecesOf(face.DoorFace)?.Frame,
                DungeonFaceKind.DoorLeaf => PiecesOf(face.DoorFace)?.Leaves[face.Leaf],
                DungeonFaceKind.Door or DungeonFaceKind.SideDoor => face.DoorFace is { } doorFace
                    && _letteredDoors.TryGetValue(doorFace, out RenderTarget2D? lettered) ? lettered : _doors[face.DoorStyle],
                DungeonFaceKind.SignBoard or DungeonFaceKind.SignBoardSide when face.Sign is { } cell && _signs.TryGetValue(cell, out RenderTarget2D? picture) => picture,
                DungeonFaceKind.Torch or DungeonFaceKind.TorchSide => FlameOf(face.TorchSeed),
                DungeonFaceKind.Glow or DungeonFaceKind.GlowSide => _glow,
                DungeonFaceKind.ExitCylinder => _exitLettering,
                DungeonFaceKind.ExitGlow or DungeonFaceKind.ExitWallGlow or DungeonFaceKind.ExitCeilingGlow => _exitHalo,
                _ => null,
            };
            bool wall = texture is not null;
            Color surface = wall ? (face.Kind is DungeonFaceKind.Floor or DungeonFaceKind.Ceiling ? Color.White : ColorOf(face.Kind)) : Color.Lerp(ColorOf(face.Kind), settings.FogColor, face.Fog);
            // A Darkness cell is black except where a torch's light reaches it.
            if (face.Dark)
                surface = new Color(surface.ToVector3() * face.Light) { A = surface.A };
            if (face.Light > 0)
            {
                surface = Lit(surface, face.Light);
                _animated = true;
            }
            else if (face.Kind is DungeonFaceKind.Torch or DungeonFaceKind.TorchSide or DungeonFaceKind.Glow or DungeonFaceKind.GlowSide)
            {
                _animated = true;
            }

            // The glow flickers with the light on the walls.
            if (face.Kind is DungeonFaceKind.Glow or DungeonFaceKind.GlowSide)
                surface = Color.White * Math.Clamp(0.3f + 0.75f * FlickerOf(face.TorchSeed), 0, 1.2f);
            Vector4 depths;
            float startU = face.StartU, endU = 1, topV = 0, bottomV = 1;
            if (face.Uv is { } part)
                (startU, topV, endU, bottomV) = (part.X, part.Y, part.Z, part.W);
            if (wall && face.Kind is DungeonFaceKind.Floor or DungeonFaceKind.Ceiling)
            {
                // A horizontal tile spans one cell and uses the actual corner depths for perspective.
                float far = face.SurfaceDepths.X, near = face.SurfaceDepths.Y;
                float span = Math.Min(1, far - near);
                if (face.Kind == DungeonFaceKind.Ceiling)
                {
                    depths = new Vector4(near, near, far, far);
                    topV = span;
                    bottomV = 0;
                }
                else
                {
                    depths = new Vector4(far, far, near, near);
                    bottomV = span;
                }
            }
            else if (face.ExitSurface is { } exit)
            {
                depths = exit.Depths;
                endU = exit.EndU;
                surface = new Color(surface.ToVector3() * exit.Brightness) { A = surface.A };
                _exitAnimated = _exitSign.SwingDegrees > 0 || _exitSign.SpinSeconds > 0;
            }
            else
            {
                float leftDepth = wall ? focalLength * face.HeightCells / (corners[3].Y - corners[0].Y) : 1;
                float rightDepth = wall ? focalLength * face.HeightCells / (corners[2].Y - corners[1].Y) : 1;
                depths = new Vector4(leftDepth, rightDepth, rightDepth, leftDepth);
            }

            AddToBatch(texture, vertices.Count, QuadTriangles.Length);
            bool mirrorWriting = face.Kind == DungeonFaceKind.SideDoor && corners[0].X > corners[1].X
                && texture is RenderTarget2D;
            foreach (int corner in QuadTriangles)
            {
                bool left = corner is 0 or 3;
                float depth = AtCorner(depths, corner);
                var position = new Vector3(corners[corner] * depth, -depth);
                float u = left ? startU : endU;
                var uv = new Vector2(mirrorWriting ? 1 - u : u, corner < 2 ? topV : bottomV);
                vertices.Add(new VertexPositionColorTexture(position, surface, uv));
            }

            if (face.Kind is DungeonFaceKind.Torch or DungeonFaceKind.TorchSide)
                AddTorchParticles(vertices, face, (depths.X + depths.Y) / 2);
        }

        return vertices.ToArray();
    }

    /// <summary>Counts the next triangles in with the last batch if they use the same picture, or starts a new batch for them.</summary>
    /// <param name="texture">Their picture, or null for flat colour.</param>
    /// <param name="start">Where their vertices start.</param>
    /// <param name="count">How many vertices they have.</param>
    private void AddToBatch(Texture2D? texture, int start, int count)
    {
        if (_viewBatches.Count > 0 && _viewBatches[^1].Texture == texture)
        {
            var batch = _viewBatches[^1];
            _viewBatches[^1] = (texture, batch.Start, batch.Count + count);
        }
        else
        {
            _viewBatches.Add((texture, start, count));
        }
    }

    /// <summary>Gets a value stored in quad corner order.</summary>
    /// <param name="values">The four corner values.</param>
    /// <param name="corner">The corner index.</param>
    /// <returns>The value at that corner.</returns>
    private static float AtCorner(Vector4 values, int corner) => corner switch
    {
        0 => values.X,
        1 => values.Y,
        2 => values.Z,
        _ => values.W,
    };

    /// <summary>The colour of a piece of the view before it fades.</summary>
    /// <param name="kind">What the piece shows.</param>
    /// <returns>Its colour.</returns>
    private Color ColorOf(DungeonFaceKind kind)
    {
        DungeonViewSettings settings = _settings.View;
        return kind switch
        {
            DungeonFaceKind.Ceiling => settings.CeilingColor,
            DungeonFaceKind.Floor => settings.FloorColor,
            // A doorway's picture has its own colours, so it takes the same tint and light as the wall it is in.
            DungeonFaceKind.Front or DungeonFaceKind.Door or DungeonFaceKind.DoorFrame or DungeonFaceKind.DoorLeaf => settings.WallColor,
            DungeonFaceKind.Side or DungeonFaceKind.SideDoor => Color.Lerp(Color.Black, settings.WallColor, settings.SideShadeFraction),
            DungeonFaceKind.SignBoard => Color.White,
            DungeonFaceKind.SignBoardSide => Color.Lerp(Color.Black, Color.White, settings.SideShadeFraction + 0.3f),
            DungeonFaceKind.Post => settings.PostColor,
            DungeonFaceKind.Key => settings.KeyColor,
            DungeonFaceKind.Chest => settings.ChestColor,
            DungeonFaceKind.ChestTrim => settings.ChestTrimColor,
            DungeonFaceKind.ExitCylinder => Color.White,
            DungeonFaceKind.ExitCap => Color.Lerp(_exitSign.BodyColor, Color.White, 0.34f),
            DungeonFaceKind.ExitChain => new Color(155, 137, 135),
            DungeonFaceKind.ExitGlow => new Color(_exitSign.LightColor, _exitSign.HaloStrength),
            DungeonFaceKind.ExitWallGlow or DungeonFaceKind.ExitCeilingGlow => new Color(
                _exitSign.LightColor, _exitSign.SurfaceGlow * 0.42f),
            DungeonFaceKind.Torch or DungeonFaceKind.Glow or DungeonFaceKind.GlowSide => Color.White,
            DungeonFaceKind.TorchSide => Color.Lerp(Color.Black, Color.White, settings.SideShadeFraction + 0.3f),
            _ => settings.FogColor,
        };
    }

    /// <summary>Draws a panel's fill, if it has one, and its outline.</summary>
    /// <param name="area">The panel's area.</param>
    /// <param name="filled">Whether to fill it.</param>
    private void Panel(Rectangle area, bool filled = true)
    {
        if (filled)
            _rounded.Fill(_sprites, area, 6, _settings.PanelColor);
        _rounded.Outline(_sprites, area, 6, 2, _settings.PanelBorderColor);
    }

    /// <summary>Draws the level from above: walls and floors, the party's cell and a mark on the side it faces.</summary>
    private void DrawMap()
    {
        DungeonMapSettings settings = _settings.Map;
        Panel(settings.Bounds);
        (Point origin, int cell) = DungeonLayout.MapCells(settings, _floor.Width, _floor.Height);
        int line = Math.Max(1, cell / 6);
        for (int y = 0; y < _floor.Height; y++)
        {
            for (int x = 0; x < _floor.Width; x++)
            {
                var area = new Rectangle(origin.X + x * cell, origin.Y + y * cell, cell, cell);
                _rounded.Fill(_sprites, area, 0, _floor.CellAt(x, y) == DungeonCell.Rock ? settings.WallColor : settings.FloorColor);
            }
        }

        // The edges between cells: each is drawn once, from the cell on its south or east side, and the floor's
        // south and east edges from the cells beside them.
        for (int y = 0; y < _floor.Height; y++)
        {
            for (int x = 0; x < _floor.Width; x++)
            {
                int left = origin.X + x * cell, top = origin.Y + y * cell;
                DrawEdge(settings, _floor.EdgeToward(x, y, Facing.North), new Rectangle(left, top - line / 2, cell, line));
                DrawEdge(settings, _floor.EdgeToward(x, y, Facing.West), new Rectangle(left - line / 2, top, line, cell));
                if (x == _floor.Width - 1)
                    DrawEdge(settings, _floor.EdgeToward(x, y, Facing.East), new Rectangle(left + cell - line / 2, top, line, cell));
                if (y == _floor.Height - 1)
                    DrawEdge(settings, _floor.EdgeToward(x, y, Facing.South), new Rectangle(left, top + cell - line / 2, cell, line));
            }
        }

        Rectangle party = DungeonLayout.PartyMarker(origin, cell, _position.X, _position.Y);
        _rounded.Fill(_sprites, party, 0, settings.PartyColor);
        _rounded.Fill(_sprites, DungeonLayout.FacingMark(origin, cell, _position), 0, settings.FacingColor);
    }

    /// <summary>Draws one edge of the map in the colour of its kind; an open edge is not drawn.</summary>
    /// <param name="settings">The map's colours.</param>
    /// <param name="edge">What the edge is.</param>
    /// <param name="area">Where to draw it.</param>
    private void DrawEdge(DungeonMapSettings settings, DungeonEdge edge, Rectangle area)
    {
        if (edge == DungeonEdge.Open)
            return;

        Color color = edge switch
        {
            DungeonEdge.Wall => settings.WallColor,
            DungeonEdge.Door => settings.DoorColor,
            _ => settings.OneWayColor,
        };
        _rounded.Fill(_sprites, area, 0, color);
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        _opening?.Pieces.Dispose();
        foreach ((_, DoorPieces pieces) in _openDoors.Values)
            pieces.Dispose();

        _fight?.Dispose();
        foreach (RenderTarget2D sign in _signs.Values)
            sign.Dispose();
        foreach (Texture2D frame in _torchFrames)
            frame.Dispose();
        _glow.Dispose();
        _particleDot?.Dispose();
        _exitHalo.Dispose();
        _exitLettering.Dispose();
        foreach (RenderTarget2D door in _letteredDoors.Values)
            door.Dispose();
        foreach (Texture2D door in _doors.Values)
            door.Dispose();
        _sprites.Dispose();
        _rounded.Dispose();
        _font.Dispose();
        _effect.Dispose();
        _turnBlend?.Dispose();
        _clipped.Dispose();
    }
}

/// <summary>Layout arithmetic for the dungeon screen that needs nothing but numbers.</summary>
internal static class DungeonLayout
{
    /// <summary>Fits the first-person view into a window: as tall as the window and against its right edge, keeping its shape, or as wide as the window (and vertically centred) if that is narrower.</summary>
    /// <param name="window">The window's size in pixels.</param>
    /// <param name="width">The width of the view's shape.</param>
    /// <param name="height">The height of the view's shape.</param>
    /// <returns>The view's area in window pixels.</returns>
    public static Rectangle ViewArea(Point window, int width, int height)
    {
        if (window.X <= 0 || window.Y <= 0)
            return Rectangle.Empty;
        // Full height unless the window is too narrow for the shape's width, then full width.
        int viewWidth = (int)MathF.Round(window.Y * (float)width / height);
        int viewHeight = window.Y;
        if (viewWidth > window.X)
        {
            viewWidth = window.X;
            viewHeight = (int)MathF.Round(window.X * (float)height / width);
        }

        return new Rectangle(window.X - viewWidth, (window.Y - viewHeight) / 2, viewWidth, viewHeight);
    }

    /// <summary>Fits a map into the map's area: square cells as large as will fit, the map in the middle.</summary>
    /// <param name="settings">The map's settings.</param>
    /// <param name="columns">The map's width in cells.</param>
    /// <param name="rows">The map's height in cells.</param>
    /// <returns>The top-left corner of the map's first cell, and the width of a cell, in design pixels.</returns>
    public static (Point Origin, int Cell) MapCells(DungeonMapSettings settings, int columns, int rows)
    {
        int cell = Math.Max(1, Math.Min(
            (settings.Width - 2 * settings.Padding) / columns, (settings.Height - 2 * settings.Padding) / rows));
        return (new Point(
            settings.X + (settings.Width - cell * columns) / 2, settings.Y + (settings.Height - cell * rows) / 2), cell);
    }

    /// <summary>The square that marks the party's cell, a little smaller than the cell.</summary>
    /// <param name="origin">The top-left corner of the map's first cell.</param>
    /// <param name="cell">The width of a cell.</param>
    /// <param name="x">The party's column.</param>
    /// <param name="y">The party's row.</param>
    /// <returns>The marker's area.</returns>
    public static Rectangle PartyMarker(Point origin, int cell, int x, int y)
    {
        int inset = Math.Max(1, cell / 5);
        return new Rectangle(origin.X + x * cell + inset, origin.Y + y * cell + inset, cell - 2 * inset, cell - 2 * inset);
    }

    /// <summary>The small square on the edge of the party's cell that it faces, half inside the cell and half out.</summary>
    /// <param name="origin">The top-left corner of the map's first cell.</param>
    /// <param name="cell">The width of a cell.</param>
    /// <param name="position">Where the party is and which way it faces.</param>
    /// <returns>The mark's area.</returns>
    public static Rectangle FacingMark(Point origin, int cell, DungeonPosition position)
    {
        int size = Math.Max(2, cell / 3);
        int centreX = origin.X + position.X * cell + cell / 2;
        int centreY = origin.Y + position.Y * cell + cell / 2;
        (int dx, int dy) = Facings.Step(position.Facing);
        return new Rectangle(centreX + dx * (cell / 2) - size / 2, centreY + dy * (cell / 2) - size / 2, size, size);
    }
}
