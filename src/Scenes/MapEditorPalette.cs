// 261211_code
// 261211_documentation

using Dungine.Data;
using Dungine.Rules;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Dungine.Scenes;

/// <summary>The tabs of the Dungeon Crawler Map Editor's palette, left of the grid.</summary>
internal enum PaletteTab
{
    /// <summary>The registry's floor tiles: dirt, rock, stairs, pits and the rest.</summary>
    Floor,
    /// <summary>The registry's ceiling tiles.</summary>
    Ceiling,
    /// <summary>The registry's wall and door tiles, and the open edge: what lies between two cells.</summary>
    Walls,
    /// <summary>The options for the selected square: doors, lights, messages, combats and so on.</summary>
    Objects,
}

/// <summary>What a click or drag on the grid does while a tile layer's tab is shown.</summary>
internal enum PaintTool
{
    /// <summary>Selects a square, to look at it and change it with the options.</summary>
    Select,
    /// <summary>Puts the picked tile on each square clicked or dragged over.</summary>
    Paint,
    /// <summary>Puts the layer's plain tile back on each square clicked or dragged over.</summary>
    Erase,
    /// <summary>Drag out a rectangle: floor and ceiling tiles fill it, and walls and doors go round its outline.</summary>
    Rect,
    /// <summary>Paints the squares joined to the one clicked that have its tile.</summary>
    Fill,
    /// <summary>Picks up the tile of the square or side clicked as the tile to paint with.</summary>
    Pick,
}

/// <summary>Where the parts of the palette are.</summary>
/// <param name="Tabs">The tab buttons, in the order of <see cref="PaletteTab"/>.</param>
/// <param name="Tools">The tool buttons, in the order of <see cref="PaintTool"/>; empty on the tab that has none.</param>
/// <param name="Actions">The undo and redo buttons; empty on the tab that has none.</param>
/// <param name="Name">The line under the tools that names the tile pointed at or says what the tool does.</param>
/// <param name="Swatches">A swatch for each tile of the tab, in order; empty on the tab that has none.</param>
/// <param name="Below">The top of the space left under the tab buttons for the options of the tab that has them.</param>
internal sealed record PaletteLayout(Rectangle[] Tabs, Rectangle[] Tools, Rectangle[] Actions, Rectangle Name, Rectangle[] Swatches, int Below);

/// <summary>
/// The Dungeon Crawler Map Editor's palette: tabs for the tile layers of a floor, a tile for each tile the registry lists
/// for the layer, and the tools that use them. A tile added to the registry shows here with no change to the editor.
/// </summary>
internal sealed class MapEditorPalette : IDisposable
{
    private const string TextureFolder = "Genre/DungeonCrawler/Asset";

    private readonly MapEditorPaletteSettings _settings;
    private readonly Dictionary<PaletteTab, List<FloorTile>> _tiles;
    private readonly Dictionary<string, Texture2D> _textures = [];

    /// <summary>Lists the tiles of each layer and loads their pictures.</summary>
    /// <param name="device">The graphics device to load pictures on.</param>
    /// <param name="data">The loader for the AppData files.</param>
    /// <param name="registry">The registry that lists the tiles.</param>
    /// <param name="settings">The palette's settings.</param>
    public MapEditorPalette(GraphicsDevice device, GameData data, FloorRegistry registry, MapEditorPaletteSettings settings)
    {
        _settings = settings;
        _tiles = new()
        {
            [PaletteTab.Floor] = [.. registry.Tiles.Where(tile => tile.Layer == FloorLayer.Floor)],
            [PaletteTab.Ceiling] = [.. registry.Tiles.Where(tile => tile.Layer == FloorLayer.Ceiling)],
            [PaletteTab.Walls] = [.. registry.Tiles.Where(tile => tile.Layer is FloorLayer.Wall or FloorLayer.Door)],
            [PaletteTab.Objects] = [],
        };

        foreach (FloorTile tile in _tiles.Values.SelectMany(list => list).Where(tile => !string.IsNullOrWhiteSpace(tile.Texture)))
        {
            string file = $"{TextureFolder}/{tile.Texture}.png";
            if (File.Exists(data.AssetPath(file)))
                _textures[tile.Id] = data.LoadMippedTexture(device, file);
        }
    }

    /// <summary>The tiles of a tab, in the registry's order.</summary>
    /// <param name="tab">The tab.</param>
    /// <returns>The tiles; none for the objects tab.</returns>
    public IReadOnlyList<FloorTile> TilesOf(PaletteTab tab) => _tiles[tab];

    /// <summary>The picture a tile is painted with.</summary>
    /// <param name="tile">The tile.</param>
    /// <returns>The picture, or <see langword="null"/> if the tile has none or its file is missing.</returns>
    public Texture2D? TextureOf(FloorTile tile) => _textures.GetValueOrDefault(tile.Id);

    /// <summary>The words that name a tile: its id without the layer in front, such as "Stairs Down" for <c>floor.stairs.down</c>.</summary>
    /// <param name="tile">The tile.</param>
    /// <returns>The name.</returns>
    public static string NameOf(FloorTile tile)
    {
        string[] parts = tile.Id.Split('.');
        IEnumerable<string> words = parts.Length > 1 ? parts.Skip(1) : parts;
        return string.Join(' ', words.Select(word => word.Length == 0 ? word : char.ToUpperInvariant(word[0]) + word[1..]));
    }

    /// <summary>Lays the palette out at the top of an area.</summary>
    /// <param name="area">The space for the palette and the options below it.</param>
    /// <param name="tab">The tab shown.</param>
    /// <param name="tiles">The number of tiles the tab shows.</param>
    /// <param name="rowHeight">The height of a tab or tool button.</param>
    /// <returns>Where each part is.</returns>
    public PaletteLayout Layout(Rectangle area, PaletteTab tab, int tiles, int rowHeight)
    {
        const int gap = 3;
        int tabWidth = Math.Max(1, (area.Width - gap * (_settings.Tabs.Length - 1)) / _settings.Tabs.Length);
        Rectangle[] tabs = [.. Enumerable.Range(0, _settings.Tabs.Length).Select(i =>
            new Rectangle(area.X + i * (tabWidth + gap), area.Y, tabWidth, rowHeight))];
        int below = area.Y + rowHeight + 8;
        if (tab == PaletteTab.Objects)
            return new PaletteLayout(tabs, [], [], Rectangle.Empty, [], below);

        const int perRow = 3;
        int toolWidth = Math.Max(1, (area.Width - gap * (perRow - 1)) / perRow);
        Rectangle[] tools = [.. Enumerable.Range(0, _settings.Tools.Length).Select(i =>
            new Rectangle(area.X + i % perRow * (toolWidth + gap), below + i / perRow * (rowHeight + gap), toolWidth, rowHeight))];
        int actionTop = tools[^1].Bottom + gap + 3;
        int actionWidth = Math.Max(1, (area.Width - gap * (_settings.Actions.Length - 1)) / _settings.Actions.Length);
        Rectangle[] actions = [.. Enumerable.Range(0, _settings.Actions.Length).Select(i =>
            new Rectangle(area.X + i * (actionWidth + gap), actionTop, actionWidth, rowHeight))];
        var name = new Rectangle(area.X, actions[0].Bottom + 4, area.Width, rowHeight);
        int side = _settings.SwatchSide, space = _settings.SwatchGap;
        int across = Math.Max(1, (area.Width + space) / (side + space));
        Rectangle[] swatches = [.. Enumerable.Range(0, tiles).Select(i =>
            new Rectangle(area.X + i % across * (side + space), name.Bottom + 4 + i / across * (side + space), side, side))];
        return new PaletteLayout(tabs, tools, actions, name, swatches, name.Bottom + 4);
    }

    /// <summary>Draws the palette.</summary>
    /// <param name="sprites">A sprite batch that has begun.</param>
    /// <param name="layout">Where the parts are.</param>
    /// <param name="tab">The tab shown.</param>
    /// <param name="tool">The tool in use.</param>
    /// <param name="brush">The tile picked on the tab, if one is.</param>
    /// <param name="pointer">The pointer, to light what it is over.</param>
    /// <param name="look">The colours, fonts and shapes to draw with.</param>
    /// <param name="canUndo">Whether there is a step to undo.</param>
    /// <param name="canRedo">Whether there is a step to redo.</param>
    public void Draw(SpriteBatch sprites, PaletteLayout layout, PaletteTab tab, PaintTool tool, FloorTile? brush, Point pointer, PaletteLook look,
        bool canUndo, bool canRedo)
    {
        for (int i = 0; i < layout.Tabs.Length; i++)
            DrawButton(sprites, layout.Tabs[i], _settings.Tabs[i], i == (int)tab, pointer, look);

        if (tab == PaletteTab.Objects)
            return;

        for (int i = 0; i < layout.Tools.Length; i++)
            DrawButton(sprites, layout.Tools[i], _settings.Tools[i], i == (int)tool, pointer, look);

        for (int i = 0; i < layout.Actions.Length; i++)
            DrawButton(sprites, layout.Actions[i], _settings.Actions[i], false, pointer, look, i == 0 ? canUndo : canRedo);

        IReadOnlyList<FloorTile> tiles = _tiles[tab];
        int hovered = Array.FindIndex(layout.Swatches, swatch => swatch.Contains(pointer));
        string layer = _settings.LayerNames[(int)tab];
        string name = brush is null ? "" : NameOf(brush).ToUpperInvariant();
        string words = hovered >= 0 ? NameOf(tiles[hovered]).ToUpperInvariant() : tool switch
        {
            PaintTool.Paint or PaintTool.Rect or PaintTool.Fill when brush is null => _settings.PickTile,
            PaintTool.Paint => _settings.Painting.Replace("{0}", name),
            PaintTool.Rect => (tab == PaletteTab.Walls ? _settings.Rooming : _settings.Rectangling).Replace("{0}", name),
            PaintTool.Fill => tab == PaletteTab.Walls ? _settings.FillNotForWalls : _settings.Filling.Replace("{0}", name),
            PaintTool.Erase => _settings.Erasing.Replace("{0}", layer),
            PaintTool.Pick => _settings.Picking,
            _ => _settings.Selecting,
        };
        float size = layout.Name.Height * look.TextFraction;
        look.Font.DrawLeft(sprites, words, new Vector2(layout.Name.X + 2, layout.Name.Center.Y - size * look.Font.LineHeightFraction / 2), size,
            look.TextColor, layout.Name.Width - 4);

        for (int i = 0; i < tiles.Count; i++)
        {
            Rectangle swatch = layout.Swatches[i];
            DrawSwatch(sprites, swatch, tiles[i], look);
            if (brush?.Id == tiles[i].Id && tool is PaintTool.Paint or PaintTool.Rect or PaintTool.Fill)
                look.Rounded.Outline(sprites, swatch, 0, 3, look.GlowColor);
            else if (i == hovered)
                look.Rounded.Outline(sprites, swatch, 0, 3, look.HoverColor);
            look.Rounded.Outline(sprites, swatch, 0, look.BorderWidth, look.BorderColor);
        }
    }

    /// <summary>Draws a tile's picture, or, where it has none, what the grid shows for it.</summary>
    /// <param name="sprites">A sprite batch that has begun.</param>
    /// <param name="area">Where to draw.</param>
    /// <param name="tile">The tile.</param>
    /// <param name="look">The colours and shapes to draw with.</param>
    public void DrawSwatch(SpriteBatch sprites, Rectangle area, FloorTile tile, PaletteLook look)
    {
        if (TextureOf(tile) is { } picture)
        {
            sprites.Draw(picture, area, Color.White);
            return;
        }

        look.Art.Rect(sprites, area, look.PaperColor);
        if (tile.Layer == FloorLayer.Floor)
            look.Art.DrawSwatchTile(sprites, area, ToEditorTile(tile.Cell));
        else if (tile.Layer == FloorLayer.Door)
            look.Art.DrawSwatchEdge(sprites, area, tile.Edge, false);
        else if (tile.Layer == FloorLayer.Wall)
            look.Font.DrawMiddle(sprites, tile.Edge == DungeonEdge.Open ? "-" : "#", area.Center.ToVector2(), area.Height * 0.5f, look.GridLineColor, area.Width);
        else
            look.Font.DrawMiddle(sprites, tile.Id == FloorRegistry.NoCeilingId ? "-" : NameOf(tile)[..1], area.Center.ToVector2(),
                area.Height * 0.5f, look.GridLineColor, area.Width);
    }

    /// <summary>How the grid shows a kind of floor cell.</summary>
    /// <param name="cell">The kind.</param>
    /// <returns>The tile the grid draws for it.</returns>
    public static EditorTile ToEditorTile(DungeonCell cell) => cell switch
    {
        DungeonCell.UpStairs => EditorTile.StairsUp,
        DungeonCell.DownStairs => EditorTile.StairsDown,
        DungeonCell.Pit => EditorTile.Pit,
        DungeonCell.Shoot => EditorTile.Chute,
        DungeonCell.TurnTable => EditorTile.RotatorClockwise,
        DungeonCell.DarkFloor => EditorTile.Darkness,
        DungeonCell.Rock => EditorTile.Inaccessible,
        DungeonCell.Key => EditorTile.Key,
        DungeonCell.Chest => EditorTile.Chest,
        DungeonCell.Exit => EditorTile.Exit,
        _ => EditorTile.Empty,
    };

    /// <summary>Draws one of the palette's buttons, lighter under the pointer and marked when chosen.</summary>
    /// <param name="sprites">A sprite batch that has begun.</param>
    /// <param name="area">The button's area.</param>
    /// <param name="words">The words.</param>
    /// <param name="chosen">Whether it is the one chosen.</param>
    /// <param name="pointer">The pointer, in window pixels.</param>
    /// <param name="look">The colours and sizes to draw with.</param>
    /// <param name="enabled">Whether it can be pressed; a button that cannot is faded.</param>
    private void DrawButton(SpriteBatch sprites, Rectangle area, string words, bool chosen, Point pointer, PaletteLook look, bool enabled = true)
    {
        Color fill = !enabled ? look.ControlColor * 0.45f : chosen ? look.ControlSelectedColor : area.Contains(pointer) ? look.ControlHoverColor : look.ControlColor;
        look.Rounded.Fill(sprites, area, 3, fill);
        look.ControlFont.DrawMiddle(sprites, words, area.Center.ToVector2(), area.Height * look.ControlTextFraction,
            enabled ? look.ControlTextColor : look.ControlTextColor * 0.45f, area.Width - 4);
    }

    /// <summary>Frees the pictures.</summary>
    public void Dispose()
    {
        foreach (Texture2D picture in _textures.Values)
            picture.Dispose();
    }
}

/// <summary>What the palette draws with, taken from the editor's settings and fonts.</summary>
/// <param name="Art">The editor's art, which draws the plain swatches.</param>
/// <param name="Rounded">The shapes.</param>
/// <param name="Font">The font of the names and hints.</param>
/// <param name="ControlFont">The font of the buttons.</param>
/// <param name="TextFraction">A hint's text size as a part of its line's height.</param>
/// <param name="ControlTextFraction">A button's text size as a part of its height.</param>
/// <param name="TextColor">The hint.</param>
/// <param name="ControlColor">A button.</param>
/// <param name="ControlHoverColor">A button under the pointer.</param>
/// <param name="ControlSelectedColor">The chosen button.</param>
/// <param name="ControlTextColor">A button's words.</param>
/// <param name="GlowColor">The outline of the picked tile.</param>
/// <param name="HoverColor">The outline of the tile under the pointer.</param>
/// <param name="BorderColor">The border of a tile.</param>
/// <param name="BorderWidth">The border's width.</param>
/// <param name="PaperColor">What a swatch with no picture is drawn on.</param>
/// <param name="GridLineColor">The mark on a ceiling swatch with no picture.</param>
internal sealed record PaletteLook(
    MapEditorArt Art, RoundedShapes Rounded, UiFont Font, UiFont ControlFont, float TextFraction, float ControlTextFraction,
    Color TextColor, Color ControlColor, Color ControlHoverColor, Color ControlSelectedColor, Color ControlTextColor, Color GlowColor,
    Color HoverColor, Color BorderColor, int BorderWidth, Color PaperColor, Color GridLineColor);
