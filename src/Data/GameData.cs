// 261211_code
// 261211_documentation

using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using Dungine.Audio;
using Dungine.Rules;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Audio;
using Microsoft.Xna.Framework.Graphics;

namespace Dungine.Data;

/// <summary>Reads the files in the AppData folder that define the game. Owns loaded textures and sounds.</summary>
/// <param name="root">The path of the AppData folder.</param>
internal sealed class GameData(string root) : IDisposable
{
    // A missing or misspelled setting is an error, so a typo cannot be silently ignored.
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        NumberHandling = JsonNumberHandling.Strict,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        RespectRequiredConstructorParameters = true,
        RespectNullableAnnotations = true,
        Converters = { new HexColorConverter(), new JsonStringEnumConverter() },
    };

    private readonly HashSet<string> _keptInSource = [];
    private readonly Dictionary<string, Texture2D> _textures = [];
    private readonly Dictionary<string, SoundEffect?> _sounds = [];
    private ModeAnnouncer? _announcer;
    private FloorRegistry? _floorRegistry;

    /// <summary>Whether debug mode is on. Clicking the shovel head on the Shovelchick Games logo turns it on until the game exits; it is not saved.</summary>
    public bool DebugMode { get; set; }

    /// <summary>Whether design mode is on. Clicking the left torch on the Powered by Dungine screen turns it on until the game exits; it is not saved.</summary>
    public bool DesignMode { get; set; }

    /// <summary>Turns debug mode on. Does nothing if it is already on.</summary>
    /// <returns><see langword="true"/> if the mode was off, so that it is announced once.</returns>
    public bool EnableDebugMode() => !DebugMode && (DebugMode = true);

    /// <summary>Turns design mode on. Does nothing if it is already on.</summary>
    /// <returns><see langword="true"/> if the mode was off, so that it is announced once.</returns>
    public bool EnableDesignMode() => !DesignMode && (DesignMode = true);

    /// <summary>The speaker of the mode announcements, made when first needed and kept until the game exits.</summary>
    public ModeAnnouncer Announcer => _announcer ??= new ModeAnnouncer(this);

    /// <summary>Resolves an AppData path for assets read directly from disk.</summary>
    /// <param name="file">The path inside AppData.</param>
    /// <returns>The absolute asset path.</returns>
    internal string AssetPath(string file) =>
        Path.GetFullPath(Path.Combine(IsKeptInSource(file) ? SourceFolderFor(file) : root, file));

    /// <summary>
    /// The source folder a kept file belongs to. Until carts are loaded as layers, the game's files (the cart) are copied
    /// over the engine's into AppData, so a kept file or folder that the cart holds is the cart's own in the source tree,
    /// and any other is the engine's.
    /// </summary>
    /// <param name="file">The path inside AppData, in a folder given to <see cref="KeepInSource"/>.</param>
    /// <returns>The source tree's <c>NonameWorld.cart</c> or <c>Engine.pak</c> folder.</returns>
    private string SourceFolderFor(string file)
    {
        string? cart = SourceRoot is null ? null : Path.Combine(Path.GetDirectoryName(SourceRoot)!, "NonameWorld.cart");
        string relative = file.Replace('\\', '/').TrimEnd('/');
        bool inCart = cart is not null && (Directory.Exists(Path.Combine(cart, relative)) || File.Exists(Path.Combine(cart, relative))
            || _keptInSource.Any(folder => (relative + "/").StartsWith(folder, StringComparison.OrdinalIgnoreCase) && Directory.Exists(Path.Combine(cart, folder))));
        return inCart ? cart! : SourceRoot!;
    }

    /// <summary>
    /// The source tree's Engine.pak folder (its NonameWorld.cart beside it holds the game's own files), when the AppData being read belongs to a build inside the game's source; otherwise null.
    /// </summary>
    public string? SourceRoot { get; } = FindSourceRoot(root);

    /// <summary>
    /// Reads and writes the files of a folder in the source tree's AppData instead of the built copy, so that what the game's
    /// own editor saves is part of the source and is what the game plays. Without a source tree nothing changes.
    /// </summary>
    /// <param name="folder">The folder inside AppData.</param>
    public void KeepInSource(string folder)
    {
        if (SourceRoot is not null)
            _keptInSource.Add(folder.Replace('\\', '/').TrimEnd('/') + "/");
    }

    /// <summary>Whether a file or folder is read and written in the source tree.</summary>
    /// <param name="file">The path inside AppData.</param>
    /// <returns><see langword="true"/> if it is in a folder given to <see cref="KeepInSource"/>.</returns>
    public bool IsKeptInSource(string file)
    {
        string path = file.Replace('\\', '/').TrimEnd('/') + "/";
        return _keptInSource.Any(folder => path.StartsWith(folder, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// Finds the source tree's Engine.pak folder from a build's AppData. A build's output, a publish included, is under the
    /// project's bin folder, and Engine.pak is beside the project folder.
    /// </summary>
    /// <param name="built">The AppData folder being read.</param>
    /// <returns>The Engine.pak folder, or null when the AppData is not inside a source tree.</returns>
    private static string? FindSourceRoot(string built)
    {
        string project = typeof(GameData).Assembly.GetName().Name + ".csproj";
        for (DirectoryInfo? folder = new DirectoryInfo(Path.GetFullPath(built)).Parent; folder?.Parent is { } above; folder = above)
        {
            if (folder.Name.Equals("bin", StringComparison.OrdinalIgnoreCase) && File.Exists(Path.Combine(above.FullName, project)))
            {
                string source = Path.Combine(above.Parent?.FullName ?? above.FullName, "Engine.pak");
                return Directory.Exists(source) ? source : null;
            }
        }

        return null;
    }

    /// <summary>The tiles and object types a floor can use, from <c>Genre/DungeonCrawler/Registry</c>, read when first needed and kept.</summary>
    /// <exception cref="InvalidDataException">The registry is wrong.</exception>
    public FloorRegistry FloorRegistry => _floorRegistry ??= FloorRegistry.Load(this);

    /// <summary>Reads a dungeon floor file of either version; the first version is converted.</summary>
    /// <param name="file">The path inside AppData.</param>
    /// <returns>The floor, as the current version, not yet checked beyond its shape.</returns>
    /// <exception cref="InvalidDataException">The file is not a floor.</exception>
    public FloorDocument LoadFloor(string file)
    {
        string path = AssetPath(file);
        try
        {
            return FloorDocument.Parse(File.ReadAllText(path), file, FloorRegistry);
        }
        catch (FileNotFoundException)
        {
            throw new InvalidDataException($"{file} is missing.");
        }
    }

    /// <summary>Reads a dungeon floor file and checks it.</summary>
    /// <param name="file">The path inside AppData.</param>
    /// <param name="limits">The most cells across or down and the highest floor number.</param>
    /// <returns>The floor.</returns>
    /// <exception cref="InvalidDataException">The file is not a valid floor.</exception>
    public DungeonFloor LoadDungeonFloor(string file, DungeonLimits? limits = null) => LoadFloor(file).Validate(file, limits, FloorRegistry);

    /// <summary>Writes a text file in AppData, replacing it if it is there, so a failed write leaves the old file whole.</summary>
    /// <param name="file">The path inside AppData.</param>
    /// <param name="text">The file's text.</param>
    /// <exception cref="IOException">The file cannot be written.</exception>
    public void WriteText(string file, string text)
    {
        string path = AssetPath(file);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        string temporary = path + ".saving";
        File.WriteAllText(temporary, text, new System.Text.UTF8Encoding(false));
        File.Move(temporary, path, overwrite: true);
    }

    /// <summary>Reads a JSON file.</summary>
    /// <typeparam name="T">The shape of the file.</typeparam>
    /// <param name="file">The path inside AppData.</param>
    /// <returns>The file's contents.</returns>
    /// <exception cref="InvalidDataException">
    /// The file is empty, or is not valid JSON for <typeparamref name="T"/>.
    /// </exception>
    public T Load<T>(string file)
    {
        string path = AssetPath(file);
        try
        {
            using FileStream stream = File.OpenRead(path);
            return JsonSerializer.Deserialize<T>(stream, Options)
                ?? throw new InvalidDataException($"{path} is empty.");
        }
        catch (JsonException error)
        {
            throw new InvalidDataException(Describe(path, error), error);
        }
    }

    /// <summary>Says which file is wrong, at which line, and why.</summary>
    /// <param name="path">The file.</param>
    /// <param name="error">What the JSON reader found.</param>
    /// <returns>The message shown to the person who has to fix it.</returns>
    private static string Describe(string path, JsonException error)
    {
        // The reader counts lines from zero, and repeats its position at the end of its message.
        string reason = error.Message;
        foreach (string position in new[] { " Path: ", " LineNumber: " })
        {
            int at = reason.IndexOf(position, StringComparison.Ordinal);
            if (at >= 0)
                reason = reason[..at];
        }

        string line = error.LineNumber is { } number ? $", line {number + 1}" : "";
        return $"{path}{line} is not valid.\n{reason}";
    }

    /// <summary>
    /// Reads every set in the set folder and the cards each mob owns as one library, so a new set or mob only
    /// needs its file.
    /// </summary>
    /// <returns>The cards of all the sets and mobs.</returns>
    /// <exception cref="InvalidDataException">
    /// Card/Library.json is wrong, there are no cards, two cards share an id, or a card names a rarity that Card/Rarities.json does not list.
    /// </exception>
    public CardSet LoadSets()
    {
        Dictionary<string, (CardDefinition Card, string File)> cards = [];
        Dictionary<string, (CardDefinition Card, string File)> byName = [];
        string[]? rarities = null;
        KeywordSettings? keywords = null;
        string[]? colors = null;
        void Add(string file, IEnumerable<CardDefinition> found)
        {
            foreach (CardDefinition card in found)
            {
                // A rarity is read from its file only when a card names one, and must be one it lists.
                if (card.Rarity is { } rarity)
                {
                    rarities ??= [.. LoadRarities().Rarities.Select(style => style.Name)];
                    if (!rarities.Contains(rarity, StringComparer.Ordinal))
                    {
                        throw new InvalidDataException(
                            $"{file}: the card \"{card.Id}\" has the rarity \"{rarity}\"; Card/Rarities.json lists {string.Join(", ", rarities)}.");
                    }
                }

                if (card.Keywords is { Length: > 0 })
                {
                    keywords ??= LoadKeywords();
                    colors ??= [.. LoadCardColors()];
                    keywords.CheckCard(card, colors, file);
                }

                if (!cards.TryAdd(card.Id, (card, file)))
                {
                    throw new InvalidDataException(
                        $"{file} repeats the card id \"{card.Id}\" already in {cards[card.Id].File}.");
                }

                // A card printed in several sets is one card: the same in everything that plays.
                if (byName.TryGetValue(card.Name, out var known))
                {
                    if (card.DifferenceFrom(known.Card) is { } difference)
                    {
                        throw new InvalidDataException(
                            $"{file}: the card \"{card.Name}\" (\"{card.Id}\") is not the same card as \"{known.Card.Id}\" in "
                            + $"{known.File}: {difference} differs. A card with the same name in more than one set must have "
                            + "the same cost, stats, type, color, subtype and effects; only art, frame and flavor text may differ.");
                    }
                }
                else
                {
                    byName[card.Name] = (card, file);
                }
            }
        }

        // A set lives in its own folder, with its art: Set/<Name>/<Name>.json.
        LibrarySettings library = LoadLibrary();
        Dictionary<string, string> codes = [];
        foreach (string folder in SetFolders(library))
        {
            string setName = Path.GetFileName(folder);
            string file = $"{library.SetFolder}/{setName}/{setName}.json";
            if (!File.Exists(Path.Combine(root, file)))
                continue;

            SetFile set = Load<SetFile>(file).Validate(file);
            if (!codes.TryAdd(set.Code, file))
            {
                throw new InvalidDataException($"{file} has the set code \"{set.Code}\", already used by {codes[set.Code]}.");
            }

            Add(file, set.Cards);
        }

        // The cards a mob owns: Actor/Mob/<Name>/<Name>.json with a "cards" list.
        foreach (string ownerFolder in library.OwnerFolders)
        {
            string owners = Path.Combine(root, ownerFolder);
            foreach (string folder in SubfoldersInOrder(owners))
            {
                string name = Path.GetFileName(folder);
                string file = $"{ownerFolder}/{name}/{name}.json";
                if (File.Exists(Path.Combine(root, file)) && Load<CharacterData>(file).Cards is { } owned)
                    Add(file, owned);
            }
        }

        return cards.Count > 0
            ? new CardSet([.. cards.Values.Select(entry => entry.Card)])
            : throw new InvalidDataException($"{root} has no cards in {string.Join(", ", [library.SetFolder, .. library.OwnerFolders])}.");
    }

    /// <summary>The folders of the sets, each holding one set and its art, in name order.</summary>
    /// <param name="library">Where the cards are kept.</param>
    /// <returns>The full paths of the set folders; none if the set folder is missing.</returns>
    private IEnumerable<string> SetFolders(LibrarySettings library) => SubfoldersInOrder(Path.Combine(root, library.SetFolder));

    /// <summary>The folders directly inside a folder, in ordinal name order, so the cards load the same way on every system.</summary>
    /// <param name="folder">The full path of the folder.</param>
    /// <returns>The full paths of its folders; none if it is missing.</returns>
    private static IEnumerable<string> SubfoldersInOrder(string folder) =>
        Directory.Exists(folder) ? Directory.GetDirectories(folder).Order(StringComparer.Ordinal) : [];

    /// <summary>The colour names that have a card frame, which a card's or character's colours must be.</summary>
    /// <returns>The colour names.</returns>
    /// <exception cref="InvalidDataException">The board or frame settings file is missing or is not valid.</exception>
    private IEnumerable<string> LoadCardColors() => Load<CardFrameSettings>(Load<BoardSettings>(BoardSettings.File).CardFrames).Frames.Keys;

    /// <summary>Reads the keywords cards may have.</summary>
    /// <returns>The keywords.</returns>
    /// <exception cref="InvalidDataException">Card/Keywords.json is missing or is not valid.</exception>
    public KeywordSettings LoadKeywords() => Load<KeywordSettings>(KeywordSettings.File).Validate(KeywordSettings.File);

    /// <summary>Reads where the game's cards are kept.</summary>
    /// <returns>The folders of the sets and of those that own cards, and the type of the cards' art.</returns>
    /// <exception cref="InvalidDataException">Card/Library.json is missing or is not valid.</exception>
    public LibrarySettings LoadLibrary() => Load<LibrarySettings>(LibrarySettings.File).Validate(LibrarySettings.File);

    /// <summary>Reads the official rarities, from the most common to the rarest, and how their set icons look.</summary>
    /// <returns>The rarities and the numbers their icons share.</returns>
    /// <exception cref="InvalidDataException">Card/Rarities.json is missing or is not a valid list of rarities.</exception>
    public RaritySettings LoadRarities() => Load<RaritySettings>(RaritySettings.File).Validate(RaritySettings.File);

    /// <summary>Reads one side's deck from the cards in all the sets, and checks it against the rules.</summary>
    /// <param name="side">The files the side uses.</param>
    /// <param name="rules">The rules giving the deck size.</param>
    /// <param name="library">The cards of all the sets, if already read with <see cref="LoadSets"/>; read here if null.</param>
    /// <returns>The cards in the deck.</returns>
    /// <exception cref="InvalidDataException">
    /// The deck is in neither or both of the character file and a deck file, or it is not a valid deck.
    /// </exception>
    public List<CardDefinition> LoadDeck(SideSettings side, GameRules rules, CardSet? library = null)
    {
        CharacterData character = Load<CharacterData>(side.Character);
        character.Validate(side.Character, LoadCardColors());
        DeckEntry[]? own = character.Deck;
        if ((own is null) == (side.Deck is null))
        {
            throw new InvalidDataException(
                $"{side.Character} needs a \"deck\", or Match.json needs a deck file for it, but not both.");
        }

        DeckList deck = own is null ? Load<DeckList>(side.Deck!) : new DeckList(own);
        return deck.Build(library ?? LoadSets(), rules.DeckSize, side.Deck ?? side.Character, rules.MaxCopies);
    }

    /// <summary>Finds the icon of every set that has one.</summary>
    /// <returns>The path inside AppData of each icon image, by the set's code.</returns>
    /// <exception cref="InvalidDataException">A set names an icon that is not in its folder.</exception>
    public Dictionary<string, string> LoadSetIcons()
    {
        Dictionary<string, string> icons = [];
        LibrarySettings library = LoadLibrary();
        foreach (string folder in SetFolders(library))
        {
            string setName = Path.GetFileName(folder);
            string file = $"{library.SetFolder}/{setName}/{setName}.json";
            if (!File.Exists(Path.Combine(root, file)))
                continue;

            SetFile set = Load<SetFile>(file);
            if (set.Icon is null)
                continue;

            string icon = $"{library.SetFolder}/{setName}/{set.Icon}";
            if (!File.Exists(Path.Combine(root, icon)))
                throw new InvalidDataException($"{file} has the icon \"{set.Icon}\", but {icon} does not exist.");
            icons[set.Code] = icon;
        }

        return icons;
    }

    /// <summary>Finds the art of every card that has some: an image named for the card's id in its set's folder.</summary>
    /// <returns>The path inside AppData of each card's art image, by the card's id.</returns>
    public Dictionary<string, string> LoadCardArt()
    {
        Dictionary<string, string> art = [];
        LibrarySettings library = LoadLibrary();
        foreach (string folder in SetFolders(library))
        {
            string setName = Path.GetFileName(folder);
            foreach (string image in Directory.GetFiles(folder, "*" + library.ArtExtension))
                art.TryAdd(Path.GetFileNameWithoutExtension(image), $"{library.SetFolder}/{setName}/{Path.GetFileName(image)}");
        }

        return art;
    }

    /// <summary>Reads how a side plays when the computer controls it.</summary>
    /// <param name="side">The files the side uses.</param>
    /// <returns>The behaviour in the side's character file.</returns>
    /// <exception cref="InvalidDataException">
    /// The file has no behaviour, or it does not rank every kind of slot once.
    /// </exception>
    public OpponentBehavior LoadBehavior(SideSettings side) =>
        (Load<CharacterData>(side.Character).Behavior
            ?? throw new InvalidDataException($"{side.Character} needs a \"behavior\" to play as the opponent."))
        .Validate(side.Character);

    /// <summary>Loads an image, or returns it if already loaded.</summary>
    /// <param name="device">The graphics device to load it on.</param>
    /// <param name="file">The path inside AppData.</param>
    /// <returns>The texture, which this loader disposes.</returns>
    /// <exception cref="InvalidDataException">The file is not an image the game can read.</exception>
    public Texture2D LoadTexture(GraphicsDevice device, string file)
    {
        if (!_textures.TryGetValue(file, out Texture2D? texture))
        {
            using FileStream stream = File.OpenRead(Path.Combine(root, file));
            try
            {
                texture = Texture2D.FromStream(device, stream, DefaultColorProcessors.PremultiplyAlpha);
            }
            catch (Exception error) when (error is InvalidOperationException or ArgumentException)
            {
                throw new InvalidDataException(
                    $"{Path.GetFullPath(Path.Combine(root, file))} is not an image the game can read.\n{error.Message}", error);
            }
            _textures.Add(file, texture);
        }

        return texture;
    }

    /// <summary>
    /// Loads an image with smaller copies of itself (mipmaps), so that it stays clean when it is drawn much
    /// smaller than it is, as a card frame is.
    /// </summary>
    /// <param name="device">The graphics device to load it on.</param>
    /// <param name="file">The path inside AppData.</param>
    /// <returns>The texture, which this loader disposes.</returns>
    /// <exception cref="InvalidDataException">The file is not an image the game can read.</exception>
    public Texture2D LoadMippedTexture(GraphicsDevice device, string file)
    {
        string key = $"{file}|mipmaps";
        if (_textures.TryGetValue(key, out Texture2D? mipped))
            return mipped;

        Texture2D source = LoadTexture(device, file);
        mipped = CreateMipped(device, source.Width, source.Height, PixelsOf(source));
        _textures.Add(key, mipped);
        return mipped;
    }

    /// <summary>Loads a set icon painted in a rarity's colours, with mipmaps, or returns it if already made.</summary>
    /// <param name="device">The graphics device to make it on.</param>
    /// <param name="file">The icon's path inside AppData.</param>
    /// <param name="rarities">The rarity settings.</param>
    /// <param name="style">The rarity to paint it for.</param>
    /// <returns>
    /// The texture, which this loader disposes. It is larger than the icon by <see cref="RarityIcon.Padding"/> on every
    /// side, to leave room for a glow.
    /// </returns>
    public Texture2D LoadRarityIcon(GraphicsDevice device, string file, RaritySettings rarities, RarityStyle style)
    {
        string key = $"{file}|rarity|{style.Name}";
        if (_textures.TryGetValue(key, out Texture2D? icon))
            return icon;

        Texture2D source = LoadTexture(device, file);
        Color[] pixels = PixelsOf(source);
        int size = source.Width;
        if (source.Height != size)
            throw new InvalidDataException($"{Path.GetFullPath(Path.Combine(root, file))} must be square to be a set icon.");

        int canvas = size + 2 * RarityIcon.Padding(size, rarities);
        icon = CreateMipped(device, canvas, canvas, RarityIcon.Paint(pixels, size, rarities, style));
        _textures.Add(key, icon);
        return icon;
    }

    /// <summary>Copies a texture's pixels.</summary>
    /// <param name="texture">The texture.</param>
    /// <returns>Its pixels, row by row from the top left.</returns>
    private static Color[] PixelsOf(Texture2D texture)
    {
        var pixels = new Color[texture.Width * texture.Height];
        texture.GetData(pixels);
        return pixels;
    }

    /// <summary>Makes a texture of the given pixels with each smaller copy of it (its mipmaps) after the first.</summary>
    /// <param name="device">The graphics device to make it on.</param>
    /// <param name="width">The width of the largest level.</param>
    /// <param name="height">The height of the largest level.</param>
    /// <param name="level">The pixels of the largest level, premultiplied, row by row from the top left.</param>
    /// <returns>The texture, which the caller owns.</returns>
    internal static Texture2D CreateMipped(GraphicsDevice device, int width, int height, Color[] level)
    {
        var mipped = new Texture2D(device, width, height, mipmap: true, SurfaceFormat.Color);
        for (int i = 0; ; i++)
        {
            mipped.SetData(i, null, level, 0, width * height);
            if (width == 1 && height == 1)
                break;

            // Each pixel of the next level is the average of up to four above it. The colours are premultiplied.
            int smallWidth = Math.Max(1, width / 2);
            int smallHeight = Math.Max(1, height / 2);
            var smaller = new Color[smallWidth * smallHeight];
            for (int y = 0; y < smallHeight; y++)
            {
                for (int x = 0; x < smallWidth; x++)
                {
                    int r = 0, g = 0, b = 0, a = 0, n = 0;
                    for (int dy = 0; dy < 2 && y * 2 + dy < height; dy++)
                    {
                        for (int dx = 0; dx < 2 && x * 2 + dx < width; dx++)
                        {
                            Color c = level[(y * 2 + dy) * width + x * 2 + dx];
                            r += c.R;
                            g += c.G;
                            b += c.B;
                            a += c.A;
                            n++;
                        }
                    }

                    smaller[y * smallWidth + x] = new Color((byte)((r + n / 2) / n), (byte)((g + n / 2) / n),
                        (byte)((b + n / 2) / n), (byte)((a + n / 2) / n));
                }
            }

            level = smaller;
            width = smallWidth;
            height = smallHeight;
        }

        return mipped;
    }

    /// <summary>Loads or reuses a WAV sound effect owned by this loader.</summary>
    /// <param name="file">The path inside AppData.</param>
    /// <returns>The loaded sound, or null if there is no audio device.</returns>
    public SoundEffect? LoadSound(string file)
    {
        if (_sounds.TryGetValue(file, out SoundEffect? sound))
            return sound;

        string path = Path.Combine(root, file);
        using FileStream stream = File.OpenRead(path);
        try
        {
            sound = SoundEffect.FromStream(stream);
        }
        catch (NoAudioHardwareException)
        {
            sound = null;
        }
        catch (Exception error) when (error is ArgumentException or InvalidOperationException or NotSupportedException)
        {
            throw new InvalidDataException(
                $"{Path.GetFullPath(path)} is not a WAV sound the game can read.\n{error.Message}", error);
        }

        _sounds.Add(file, sound);
        return sound;
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        _announcer?.Dispose();
        foreach (Texture2D texture in _textures.Values)
            texture.Dispose();
        _textures.Clear();
        foreach (SoundEffect? sound in _sounds.Values)
            sound?.Dispose();
        _sounds.Clear();
    }

    /// <summary>Reads colours written as "#RRGGBB".</summary>
    private sealed class HexColorConverter : JsonConverter<Color>
    {
        /// <inheritdoc/>
        public override Color Read(ref Utf8JsonReader reader, Type type, JsonSerializerOptions options)
        {
            string? text = reader.GetString();
            if (text is ['#', .. var digits] && digits.Length == 6
                && uint.TryParse(digits, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out uint rgb))
            {
                return new Color((int)(rgb >> 16), (int)(rgb >> 8) & 255, (int)rgb & 255);
            }

            throw new JsonException($"\"{text}\" is not a colour in the form #RRGGBB.");
        }

        /// <inheritdoc/>
        public override void Write(Utf8JsonWriter writer, Color value, JsonSerializerOptions options) =>
            writer.WriteStringValue($"#{value.R:X2}{value.G:X2}{value.B:X2}");
    }
}
