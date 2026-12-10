// 261210_code
// 261210_documentation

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
internal sealed class DungeonScene : IScene
{
    /// <summary>The crawler UI settings path inside AppData.</summary>
    internal const string SettingsFile = "DungeonCrawler/UI/DungeonCrawlerUI.json";

    // The two triangles that make up a four-cornered piece of the view.
    private static readonly int[] QuadTriangles = [0, 1, 2, 0, 2, 3];

    private readonly GraphicsDevice _device;
    private readonly DungeonSettings _settings;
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
    private DungeonPosition _drawnPosition;
    private Rectangle _drawnArea;
    private VertexPositionColorTexture[] _viewTriangles = [];
    private readonly List<(Texture2D? Texture, int Start, int Count)> _viewBatches = [];
    private readonly Texture2D[] _stone;
    private readonly Texture2D[] _dirt;
    private readonly Dictionary<string, Texture2D> _ceilings;
    private readonly Texture2D[] _torchFrames;
    private readonly Dictionary<DungeonDoorStyle, Texture2D> _doors;
    private readonly Texture2D _glow;
    private readonly Texture2D _exitHalo;
    private readonly DungeonExitSignSettings _exitSign;
    private readonly RenderTarget2D _exitLettering;
    private double _time;
    private int _drawnTick;
    private bool _animated;
    private bool _exitAnimated;
    private int _drawnExitTick;
    private float _flicker = 1;
    private readonly Dictionary<(int X, int Y), RenderTarget2D> _signs = [];
    private KeyboardState _keyboardBefore;
    private GamePadState _gamePadBefore;
    private bool _inputSeen;
    // The card game being played over the dungeon, and what a loss goes back to.
    private GameBoardScene? _fight;
    private readonly Texture2D? _zombieHandOverride;
    private SideSettings? _emergingOpponent;
    private float _emergenceTime;
    private EmergingZombie[] _emergingZombies = [];
    private Texture2D[] _generatedArms = [];
    private Texture2D[] _zombieTorsos = [];
    private const float EmergenceSeconds = 2.65f;

    private readonly record struct EmergingZombie(float Across, float Depth, float Delay, float Height, bool Mirrored);
    private (int Floor, DungeonPosition From) _fightStart;
    // The combat squares won on each floor, which do not fight again while the party stays in the dungeon.
    private readonly Dictionary<int, HashSet<DungeonPoint>> _beaten = [];

    /// <summary>The width in pixels of the torch picture; it is twice as tall.</summary>
    private const int TorchPictureWidth = 96;
    private const int DoorPictureSize = 512;

    /// <summary>How many heights, and how many leans, of flame are painted.</summary>
    private const int FlameSteps = 5;

    /// <summary>How many times a second the flames and the light on the walls change.</summary>
    private const int FlickerRate = 15;

    // A wandering value between -1 and 1 that never quite repeats: a few waves of different speeds added.
    private static float Wander(double t) => (float)((Math.Sin(t * 2.1) + 0.7 * Math.Sin(t * 3.7 + 1.3)
        + 0.5 * Math.Sin(t * 6.3 + 2.9) + 0.3 * Math.Sin(t * 11.3 + 0.4) + 0.2 * Math.Sin(t * 19.1)) / 2.7);

    // The picture of the flame of the torch in a cell at this moment; each torch has its own time.
    private Texture2D FlameOf((int X, int Y) cell)
    {
        double phase = (cell.X * 7.31 + cell.Y * 13.17) % 100;
        double t = _drawnTick / (double)FlickerRate + phase;
        int rise = (int)MathF.Round((Wander(t * 1.4) * 0.5f + 0.5f) * (FlameSteps - 1));
        int sway = (int)MathF.Round((Wander(t * 1.1 + 40) * 0.5f + 0.5f) * (FlameSteps - 1));
        return _torchFrames[Math.Clamp(rise, 0, FlameSteps - 1) * FlameSteps + Math.Clamp(sway, 0, FlameSteps - 1)];
    }

    // Lights a colour with the torches' light: warmer and brighter by how much light there is.
    private Color Lit(Color color, float light)
    {
        Vector3 warm = Vector3.Lerp(Vector3.One, new Vector3(1.9f, 1.4f, 0.8f), Math.Min(1, light * _flicker));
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
        _limits = DungeonLimits.Load(data);
        // The floors are the source's own where there is a source, as in the editor.
        data.KeepInSource(Path.GetDirectoryName(_settings.Floor)!);
        FloorLibrary.EnsureFirst(data, _settings.Floor, _settings.BlankFloor);
        _floor = data.LoadDungeonFloor(_settings.Floor, _limits);
        if (resume is { } back)
        {
            string folder = Path.GetDirectoryName(_settings.Floor)!.Replace('\\', '/');
            string file = $"{folder}/{FloorLibrary.FileName(back.Floor)}";
            // The floor may have been removed in the editor; then the party starts where the settings say.
            if (File.Exists(data.AssetPath(file)))
                _floor = data.LoadDungeonFloor(file, _limits);
            else
                resume = null;
        }

        _floorNumber = _floor.Number;
        _position = new DungeonPosition(_floor.Start.X, _floor.Start.Y, _floor.Start.Facing);
        // Back from the editor, to the same square, unless the edits made it rock or took it off the floor.
        if (resume is { } spot && spot.Position.X < _floor.Width && spot.Position.Y < _floor.Height
            && _floor.CellAt(spot.Position.X, spot.Position.Y) != DungeonCell.Rock)
            _position = spot.Position;
        if (_settings.Combat.ZombieHandTexture is { } handFile)
            _zombieHandOverride = data.LoadTexture(device, handFile);
        _sprites = new SpriteBatch(device);
        _rounded = new RoundedShapes(device);
        _font = new UiFont(device, data, _settings.Font);
        Texture2D primaryStone = data.LoadMippedTexture(device, _settings.View.StoneTexture);
        _stone = _settings.View.StoneVariants is { } variants
            ? [primaryStone, .. variants.Select(file => data.LoadMippedTexture(device, file))]
            : [primaryStone, primaryStone, primaryStone, primaryStone];
        _dirt = _settings.View.DirtFloorTextures is { } dirtFiles ? [.. dirtFiles.Select(file => data.LoadMippedTexture(device, file))] : [];
        _ceilings = data.FloorRegistry.CeilingTiles.Select(tile => tile.Texture!).Distinct()
            .ToDictionary(name => name, name => data.LoadMippedTexture(device, $"DungeonCrawler/Asset/{name}.png"));
        // The torch's flame in every height and lean it flickers through; the view picks one for each torch each moment.
        _torchFrames = new Texture2D[FlameSteps * FlameSteps];
        for (int rise = 0; rise < FlameSteps; rise++)
        {
            for (int sway = 0; sway < FlameSteps; sway++)
            {
                var frame = new Texture2D(device, TorchPictureWidth, 2 * TorchPictureWidth);
                frame.SetData(TorchArt.Paint(TorchPictureWidth, 2 * TorchPictureWidth, rise / (FlameSteps - 1f), sway / (FlameSteps - 1f)));
                _torchFrames[rise * FlameSteps + sway] = frame;
            }
        }

        DungeonViewSettings view = _settings.View;
        Texture2D oak = data.LoadTexture(device, view.OakDoorTexture);
        Texture2D steel = data.LoadTexture(device, view.SteelDoorTexture);
        _doors = new()
        {
            [DungeonDoorStyle.Arched] = GameData.CreateMipped(device, DoorPictureSize, DoorPictureSize,
                DoorArt.Paint(DoorPictureSize, view.DoorColor, view.DoorIronColor, view.DoorFrameColor)),
            [DungeonDoorStyle.Oak] = DoorArt.FitToWall(device, oak),
            [DungeonDoorStyle.Steel] = DoorArt.FitToWall(device, steel),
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
    }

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

    /// <summary>
    /// Paints the board of every message on the floor: old wood (<see cref="WornWood"/>), the message in the board's
    /// size (<see cref="DungeonSign"/>) and a bolt in each corner. Each is kept as a picture the view draws on a wall or a signpost.
    /// </summary>
    private void PrepareSigns()
    {
        foreach (RenderTarget2D old in _signs.Values)
            old.Dispose();
        _signs.Clear();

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

    /// <summary>The question Esc and the window's Close button ask here, a name in Game/Dialog.json.</summary>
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
        if (_emergingOpponent is { } opponent)
        {
            _emergenceTime += (float)elapsed.TotalSeconds;
            if (_emergenceTime >= EmergenceSeconds)
            {
                OpenFight(opponent);
                _emergingOpponent = null;
                _emergingZombies = [];
                DisposeGeneratedArms();
            }
            return this;
        }

        if (_openEditor is not null && input.Clicked)
        {
            Rectangle area = ViewArea;
            int side = (int)MathF.Round(_settings.View.EditorCorner * area.Height / (float)_settings.View.Height);
            if (EditorCorner(area, side).Contains(input.Pointer))
                return _openEditor();
        }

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
                Move(move);
            // A combat square stops movement as soon as its encounter begins.
            if (_fight is not null || _emergingOpponent is not null)
                break;
        }

        _keyboardBefore = keyboard;
        _gamePadBefore = gamePad;
        return _leaving ? _leave() : this;
    }

    /// <summary>Moves or turns the party, teleports it if it steps onto a teleporter, takes a stair or exit it steps onto, and starts the fight of a combat square.</summary>
    /// <param name="move">The move.</param>
    private void Move(DungeonMove move)
    {
        DungeonPosition before = _position;
        int floorBefore = _floorNumber;
        (DungeonPosition next, bool blocked) = _position.Apply(_floor, move, TakenKeys);
        _position = next;
        if (!blocked && (next.X != before.X || next.Y != before.Y))
        {
            if (_floor.WarpFrom(_position.X, _position.Y) is { } arrival)
                _position = _position with { X = arrival.X, Y = arrival.Y };
            else if (_floor.CellAt(_position.X, _position.Y) == DungeonCell.Exit)
                _leaving = true;
            else
                TakeStairs();
            if (_floor.CellAt(_position.X, _position.Y) == DungeonCell.Key)
                TakenKeysOf(_floorNumber).Add(new DungeonPoint(_position.X, _position.Y));
            if (!_leaving && _floor.CombatAt(_position.X, _position.Y) is { } combat
                && !BeatenOn(_floorNumber).Contains(new DungeonPoint(_position.X, _position.Y)))
                StartFight(combat, floorBefore, before);
            // Arriving by a stair is not walking back onto the entrance.
            else if (_floorNumber == floorBefore && _floor.OffersExit(_position.X, _position.Y))
                _asks = _settings.EntranceQuestion;
        }
    }

    private HashSet<DungeonPoint> BeatenOn(int floorNumber)
    {
        if (!_beaten.TryGetValue(floorNumber, out HashSet<DungeonPoint>? squares))
            _beaten[floorNumber] = squares = [];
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
        if (opponent.Character == $"{settings.MobsFolder}/Zombies/Zombies.json")
        {
            _emergenceTime = 0;
            _emergingZombies = GenerateEmergingZombies(Random.Shared);
            if (_zombieTorsos.Length == 0)
                _zombieTorsos = [.. "ABC".Select(style => _data.LoadTexture(_device, $"{settings.MobsFolder}/Zombies/Zombies-Torso_{style}.png"))];
            if (_zombieHandOverride is null)
            {
                _generatedArms = new Texture2D[_emergingZombies.Length];
                for (int index = 0; index < _generatedArms.Length; index++)
                {
                    var texture = new Texture2D(_device, ZombieHandArt.Width, ZombieHandArt.Height);
                    _generatedArms[index] = texture;
                    texture.SetData(ZombieHandArt.Paint(Random.Shared.Next()));
                }
            }
            _emergingOpponent = opponent;
            return;
        }

        OpenFight(opponent);
    }

    private void OpenFight(SideSettings opponent) =>
        _fight = new GameBoardScene(_device, _data, encounter: new BoardEncounter(opponent, _settings.Combat.LeaveButton));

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
        if (won)
            BeatenOn(_floorNumber).Add(new DungeonPoint(_position.X, _position.Y));
        else if (_floorNumber == _fightStart.Floor)
            _position = _fightStart.From;
        fight.Dispose();
        _fight = null;
        // A key held as the board closes does not move the party.
        _inputSeen = false;
    }

    /// <inheritdoc/>
    public bool ClosesOnQuit => _fight?.ClosesOnQuit ?? false;

    // The keys the party holds on each floor, by the cells they lay on: a key is picked up by stepping onto its cell.
    private readonly Dictionary<int, HashSet<DungeonPoint>> _keys = [];

    private HashSet<DungeonPoint> TakenKeysOf(int floorNumber)
    {
        if (!_keys.TryGetValue(floorNumber, out HashSet<DungeonPoint>? keys))
            _keys[floorNumber] = keys = [];
        return keys;
    }

    /// <summary>The keys the party holds from the floor it is on.</summary>
    private HashSet<DungeonPoint> TakenKeys => TakenKeysOf(_floorNumber);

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
        string folder = Path.GetDirectoryName(_settings.Floor)!.Replace('\\', '/');
        string file = $"{folder}/{FloorLibrary.FileName(_floorNumber + (down ? 1 : -1))}";
        if (!File.Exists(_data.AssetPath(file)))
        {
            // No floor above is the way out; no floor below is a dead end.
            if (!down)
                _leaving = true;
            return;
        }

        _floor = _data.LoadDungeonFloor(file, _limits);
        PrepareSigns();
        _floorNumber = _floor.Number;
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
        _device.Clear(_settings.BackgroundColor);
        Rectangle area = ViewArea;
        // Shift the horizon up so the ground in the party's own cell comes into view.
        float lookDown = _emergingOpponent is null ? 0 : area.Height * 0.29f * SmoothStep(_emergenceTime / 0.32f);
        DrawView(area, lookDown);
        if (_emergingOpponent is not null)
            DrawZombieEmergence(area, lookDown);

        _font.SetTransform(transform);
        _rounded.SetTransform(transform);
        _sprites.Begin(samplerState: SamplerState.LinearClamp, transformMatrix: transform);
        if (_settings.ShowMap)
            DrawMap();
        _sprites.End();

        // The view's frame is in window pixels, not design pixels.
        _rounded.SetTransform(Matrix.Identity);
        _sprites.Begin(samplerState: SamplerState.LinearClamp);
        Panel(area, filled: false);
        _sprites.End();
    }

    /// <summary>Draws the first-person view, clipped to its area, with its walls fading into the distance.</summary>
    /// <param name="viewArea">The view's area in the window.</param>
    /// <param name="lookDown">How far the horizon shifts up in screen pixels.</param>
    private void DrawView(Rectangle viewArea, float lookDown)
    {
        DungeonViewSettings settings = _settings.View;
        Rectangle area = Rectangle.Intersect(viewArea, _device.Viewport.Bounds);
        if (area.Width <= 0 || area.Height <= 0)
            return;

        // Torchlight flickers, so a view with any is built again at each tick of the flame.
        int tick = (int)(_time * FlickerRate);
        int exitTick = (int)(_time * 30);
        if (area != _drawnArea || _position != _drawnPosition || (_animated && tick != _drawnTick)
            || (_exitAnimated && exitTick != _drawnExitTick))
        {
            _drawnTick = tick;
            _drawnExitTick = exitTick;
            _flicker = 0.88f + 0.2f * Wander(tick / (double)FlickerRate * 1.7 + 3) + 0.06f * Wander(tick * 0.9);
            _viewTriangles = BuildViewTriangles(area, settings);
            _drawnArea = area;
            _drawnPosition = _position;
        }

        Viewport view = _device.Viewport;
        // Recover clip-space W from the distance stored in -Z so the texture
        // interpolates in perspective, while keeping the existing screen-space layout.
        _effect.Projection = new Matrix(
            2f / view.Width, 0, 0, 0,
            0, -2f / view.Height, 0, 0,
            1, -1 - 2f * lookDown / view.Height, 0, -1,
            0, 0, 0, 0);
        _device.RasterizerState = _clipped;
        _device.ScissorRectangle = area;
        _device.DepthStencilState = DepthStencilState.None;
        foreach ((Texture2D? texture, int start, int count) in _viewBatches)
        {
            // Torches and doorways have clear surrounds: their pictures blend over the wall behind them, which is already drawn.
            _device.BlendState = texture == _glow || texture == _exitHalo ? BlendState.Additive : Array.IndexOf(_torchFrames, texture) >= 0 ? BlendState.NonPremultiplied
                : texture is not null && _doors.ContainsValue(texture) ? BlendState.AlphaBlend : BlendState.Opaque;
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

    // A cubic easing curve for the camera and the zombies.
    private static float SmoothStep(float progress)
    {
        float t = Math.Clamp(progress, 0, 1);
        return t * t * (3 - 2 * t);
    }

    private static EmergingZombie[] GenerateEmergingZombies(Random random)
    {
        var zombies = new EmergingZombie[random.Next(3, 5)];
        int[] order = Enumerable.Range(0, zombies.Length).ToArray();
        random.Shuffle(order);
        for (int index = 0; index < zombies.Length; index++)
        {
            // Give every zombie its own horizontal space, then stagger the order in which they break through.
            float across = MathHelper.Lerp(-0.31f, 0.31f, index / (float)(zombies.Length - 1));
            zombies[index] = new EmergingZombie(
                across + (random.NextSingle() - 0.5f) * 0.045f,
                0.84f + random.NextSingle() * 0.15f,
                0.29f + order[index] * 0.15f + random.NextSingle() * 0.045f,
                0.31f + random.NextSingle() * 0.075f,
                random.Next(2) == 0);
        }

        // Nearer zombies and dirt overlap farther ones.
        Array.Sort(zombies, (first, second) => second.Depth.CompareTo(first.Depth));
        return zombies;
    }

    private void DrawZombieEmergence(Rectangle area, float lookDown)
    {
        Rectangle clip = Rectangle.Intersect(area, _device.Viewport.Bounds);
        if (clip.Width <= 0 || clip.Height <= 0)
            return;

        _device.ScissorRectangle = clip;
        _rounded.SetTransform(Matrix.Identity);
        _sprites.Begin(blendState: BlendState.AlphaBlend, samplerState: SamplerState.LinearClamp, rasterizerState: _clipped);

        float light = _floor.LightAt(_position.X + 0.5f, _position.Y + 0.5f);
        Color zombieColor = Lit(new Color(201, 192, 177), light);
        for (int index = 0; index < _emergingZombies.Length; index++)
            DrawRisingZombie(_emergingZombies[index], _zombieTorsos[index % _zombieTorsos.Length],
                _zombieHandOverride ?? _generatedArms[index]);
        _sprites.End();

        void DrawRisingZombie(EmergingZombie rising, Texture2D torso, Texture2D arm)
        {
            float time = _emergenceTime - rising.Delay;
            if (time <= 0)
                return;

            // The contacts sit on the floor just inside the far edge of the current cell.
            float pixelsPerCell = area.Height / rising.Depth;
            var contact = new Vector2(area.Center.X + rising.Across * pixelsPerCell,
                area.Center.Y + 0.5f * pixelsPerCell - lookDown);
            float pixelHeight = rising.Height * pixelsPerCell;
            float progress = 0.65f * SmoothStep(time / 0.62f)
                + 0.35f * SmoothStep((time - 0.52f) / 0.52f);
            float tremor = MathF.Sin(time * 17) * (1 - progress) * pixelHeight * 0.028f;
            int visibleTexels = (int)(torso.Height * progress);

            // The ground plane clips the body at the opening as it rises to the waist.
            float loosen = SmoothStep(time / 0.17f);
            float opening = (0.12f * loosen + 0.47f * progress) * pixelHeight;
            DrawSoil(contact, opening, opening * 0.27f, new Color(32, 22, 15) * (0.9f * loosen));

            if (visibleTexels > 0)
            {
                float torsoScale = pixelHeight / torso.Height;
                float torsoWidth = torso.Width * torsoScale;
                var exposed = new Rectangle(0, 0, torso.Width, visibleTexels);
                Vector2 waist = contact + new Vector2(tremor, 0);
                _sprites.Draw(torso, waist, exposed, zombieColor, 0,
                    new Vector2(torso.Width / 2f, visibleTexels), torsoScale,
                    rising.Mirrored ? SpriteEffects.FlipHorizontally : SpriteEffects.None, 0);

                // The hands brace against the ground during the pull, then come forward in a staggered grab.
                for (int side = -1; side <= 1; side += 2)
                {
                    float shoulderY = 0.49f * pixelHeight - visibleTexels * torsoScale;
                    if (shoulderY >= 0)
                        continue;

                    float lead = (side == 1) == rising.Mirrored ? 0 : 0.18f;
                    float reach = SmoothStep((time - 1.03f - lead) / 0.51f);
                    float grasp = MathF.Sin(MathF.Max(0, time - 1.54f - lead) * 9) * reach;
                    var shoulder = waist + new Vector2(side * torsoWidth * 0.38f, shoulderY);
                    var planted = new Vector2(side * pixelHeight * 0.35f, 0);
                    var target = new Vector2(side * pixelHeight * (0.18f + grasp * 0.025f)
                        - rising.Across * pixelHeight * 0.42f, -pixelHeight * (0.35f - grasp * 0.035f));
                    Vector2 extension = waist + Vector2.Lerp(planted, target, reach) - shoulder;
                    float length = Math.Max(1, extension.Length());
                    float rotation = MathF.Atan2(extension.X, -extension.Y);
                    float width = pixelHeight / arm.Height * MathHelper.Lerp(0.39f, 0.65f, reach);
                    _sprites.Draw(arm, shoulder, null, zombieColor, rotation,
                        new Vector2(arm.Width / 2f, arm.Height), new Vector2(width, length / arm.Height),
                        side > 0 ? SpriteEffects.FlipHorizontally : SpriteEffects.None, 0);
                }
            }

            // Each clod travels from the opening into a low bank. The banks remain as the loose dirt settles.
            for (int clod = 0; clod < 12; clod++)
            {
                float age = Math.Clamp((time - clod * 0.017f) / 0.48f, 0, 1);
                if (age <= 0)
                    continue;

                int side = clod % 2 == 0 ? -1 : 1;
                float spread = (0.24f + (clod * 7 % 11) * 0.033f) * SmoothStep(age);
                float lift = (0.09f + clod % 3 * 0.028f) * 4 * age * (1 - age);
                float bank = (0.035f + clod % 4 * 0.025f) * age;
                float size = pixelHeight * (0.12f + clod % 5 * 0.027f);
                var place = contact + new Vector2(side * (spread * pixelHeight + opening * 0.22f),
                    (bank - lift) * pixelHeight);
                Color soil = Lit(Color.Lerp(new Color(67, 45, 31), new Color(128, 91, 60), clod % 5 / 4f), light);
                DrawSoil(place, size, size * MathHelper.Lerp(0.66f, 0.35f, age), soil * Math.Min(1, age * 9));
            }
        }

        void DrawSoil(Vector2 center, float width, float height, Color color)
        {
            int w = Math.Max(1, (int)width), h = Math.Max(1, (int)height);
            _rounded.Fill(_sprites, new Rectangle((int)center.X - w / 2, (int)center.Y - h / 2, w, h), h / 2, color);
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
        float wave = MathF.Sin(MathHelper.TwoPi * (float)(_time % _exitSign.SwingSeconds) / _exitSign.SwingSeconds);
        float swing = wave * MathHelper.ToRadians(_exitSign.SwingDegrees);
        float spin = _exitSign.SpinSeconds > 0 ? MathHelper.TwoPi * (float)(_time % _exitSign.SpinSeconds) / _exitSign.SpinSeconds : 0;
        foreach (DungeonFace face in DungeonViewGeometry.Build(_floor, _position, area, settings.Depth, settings.NearDistance,
            TakenKeys, _exitSign.LightRadius, swing, spin, _exitSign.UnlitBrightness))
        {
            Vector2[] corners = face.Corners;
            // A board is painted with its own picture; walls share the stone; the rest is flat colour.
            Texture2D? texture = face.Kind switch
            {
                DungeonFaceKind.Floor when face.FloorStyle >= 0 && face.FloorStyle < _dirt.Length => _dirt[face.FloorStyle],
                DungeonFaceKind.Ceiling when face.CeilingTexture is { } ceiling => _ceilings.GetValueOrDefault(ceiling),
                DungeonFaceKind.Front or DungeonFaceKind.Side => _stone[face.WallStyle],
                DungeonFaceKind.Door or DungeonFaceKind.SideDoor => _doors[face.DoorStyle],
                DungeonFaceKind.SignBoard or DungeonFaceKind.SignBoardSide when face.Sign is { } cell && _signs.TryGetValue(cell, out RenderTarget2D? picture) => picture,
                DungeonFaceKind.Torch or DungeonFaceKind.TorchSide when face.Sign is { } torch => FlameOf(torch),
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
                surface = Color.White * Math.Clamp(0.55f + 0.7f * _flicker, 0, 1.2f);
            Vector4 depths;
            float endU = 1, topV = 0, bottomV = 1;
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

            if (_viewBatches.Count > 0 && _viewBatches[^1].Texture == texture)
            {
                var batch = _viewBatches[^1];
                _viewBatches[^1] = (texture, batch.Start, batch.Count + QuadTriangles.Length);
            }
            else
            {
                _viewBatches.Add((texture, vertices.Count, QuadTriangles.Length));
            }

            foreach (int corner in QuadTriangles)
            {
                bool left = corner is 0 or 3;
                float depth = AtCorner(depths, corner);
                var position = new Vector3(corners[corner] * depth, -depth);
                var uv = new Vector2(left ? face.StartU : endU, corner < 2 ? topV : bottomV);
                vertices.Add(new VertexPositionColorTexture(position, surface, uv));
            }
        }

        return vertices.ToArray();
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
            DungeonFaceKind.Front or DungeonFaceKind.Door => settings.WallColor,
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

    private void DisposeGeneratedArms()
    {
        foreach (Texture2D texture in _generatedArms)
            texture?.Dispose();
        _generatedArms = [];
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        _fight?.Dispose();
        DisposeGeneratedArms();
        foreach (RenderTarget2D sign in _signs.Values)
            sign.Dispose();
        foreach (Texture2D frame in _torchFrames)
            frame.Dispose();
        _glow.Dispose();
        _exitHalo.Dispose();
        _exitLettering.Dispose();
        foreach (Texture2D door in _doors.Values)
            door.Dispose();
        _sprites.Dispose();
        _rounded.Dispose();
        _font.Dispose();
        _effect.Dispose();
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
        (int dx, int dy) = position.Facing switch
        {
            Facing.North => (0, -1),
            Facing.East => (1, 0),
            Facing.South => (0, 1),
            _ => (-1, 0),
        };
        return new Rectangle(centreX + dx * (cell / 2) - size / 2, centreY + dy * (cell / 2) - size / 2, size, size);
    }
}
