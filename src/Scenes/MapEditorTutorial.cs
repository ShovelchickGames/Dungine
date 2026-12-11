// 261211_code
// 261211_documentation

using Dungine.Data;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace Dungine.Scenes;

/// <summary>Where the parts of the wizard's panel are, for one page.</summary>
/// <param name="Panel">The panel.</param>
/// <param name="Title">The page's heading.</param>
/// <param name="Counter">The "step n of m" text.</param>
/// <param name="Progress">The bar that fills as the pages are passed.</param>
/// <param name="Demo">The animation's area, empty when the page has none.</param>
/// <param name="Body">The space for the words and the tip.</param>
/// <param name="Back">The button to the page before.</param>
/// <param name="Next">The button to the page after.</param>
/// <param name="Skip">The button that leaves the tutorial.</param>
internal readonly record struct TutorialLayout(
    Rectangle Panel, Rectangle Title, Rectangle Counter, Rectangle Progress, Rectangle Demo, Rectangle Body, Rectangle Back,
    Rectangle Next, Rectangle Skip);

/// <summary>
/// The map editor's tutorial: first a question, asked the first time the editor opens, then a wizard of pages. A page has a
/// heading, words, a looping animation of the editor's tools at work and, often, a light on the part of the editor it is about.
/// While it is open it takes every click and key, so the editor underneath is only looked at, never changed.
/// </summary>
internal sealed class MapEditorTutorial
{
    private const int Pad = 22;
    private const int Corner = 10;

    private readonly TutorialSettings _settings;
    private Mode _mode = Mode.Closed;
    private int _page;
    private double _time;
    private KeyboardState _keysBefore = Keyboard.GetState();

    /// <summary>Remembers the tutorial's pages and looks.</summary>
    /// <param name="settings">What the tutorial says and shows.</param>
    public MapEditorTutorial(TutorialSettings settings) => _settings = settings;

    private enum Mode
    {
        Closed,
        Offer,
        Page,
    }

    /// <summary>Whether the question or a page is on screen.</summary>
    public bool IsActive => _mode != Mode.Closed;

    /// <summary>The words on the editor's button that opens the tutorial.</summary>
    public string HelpWords => _settings.Text.Help;

    /// <summary>The page on screen, counted from 0.</summary>
    public int Page => _page;

    /// <summary>Asks whether the player wants the tutorial.</summary>
    public void Offer()
    {
        _mode = Mode.Offer;
        _time = 0;
    }

    /// <summary>Opens the wizard on its first page.</summary>
    public void Open()
    {
        _mode = Mode.Page;
        _page = 0;
        _time = 0;
    }

    /// <summary>Shuts the question or the wizard.</summary>
    public void Close() => _mode = Mode.Closed;

    /// <summary>Moves to another page, or leaves after the last, as the buttons and keys do.</summary>
    /// <param name="step">1 for the page after, -1 for the page before.</param>
    public void Turn(int step)
    {
        int next = _page + step;
        if (next >= _settings.Pages.Length)
        {
            Close();
            return;
        }

        _page = Math.Max(0, next);
        _time = 0;
    }

    /// <summary>Where the parts of the panel are for the current page.</summary>
    /// <param name="window">The window's area.</param>
    /// <returns>The layout.</returns>
    public TutorialLayout Layout(Rectangle window)
    {
        TutorialLook look = _settings.Look;
        bool offer = _mode == Mode.Offer;
        TutorialPage? page = offer ? null : _settings.Pages[_page];
        int width = Math.Min(look.PanelWidth, window.Width - 32);
        int height = Math.Min(offer ? look.PanelHeight / 2 : look.PanelHeight, window.Height - 32);
        int y = offer || page!.Anchor == "center" ? (window.Height - height) / 2 : page.Anchor == "top" ? 16 : window.Height - height - 16;
        var panel = new Rectangle((window.Width - width) / 2, y, width, height);
        int inner = panel.Width - 2 * Pad;
        int titleHeight = (int)(window.Height * look.TitleTextFraction * 1.5f);
        var title = new Rectangle(panel.X + Pad, panel.Y + Pad, inner * 7 / 10, titleHeight);
        var counter = new Rectangle(title.Right, title.Y, inner - title.Width, titleHeight);
        var progress = new Rectangle(panel.X + Pad, title.Bottom + 6, inner, 4);
        int top = progress.Bottom + 12;
        int buttonHeight = Math.Max(30, (int)(window.Height * 0.045f));
        int buttonsTop = panel.Bottom - Pad - buttonHeight;
        Rectangle demo = Rectangle.Empty;
        if (page?.Demo is not null)
        {
            demo = new Rectangle(panel.X + Pad, top, inner, (int)(panel.Height * look.DemoHeightFraction));
            top = demo.Bottom + 12;
        }

        var body = new Rectangle(panel.X + Pad, top, inner, Math.Max(1, buttonsTop - 10 - top));
        int buttonWidth = Math.Max(110, inner / 5);
        var next = new Rectangle(panel.Right - Pad - buttonWidth, buttonsTop, buttonWidth, buttonHeight);
        var back = new Rectangle(next.X - 10 - buttonWidth, buttonsTop, buttonWidth, buttonHeight);
        var skip = new Rectangle(panel.X + Pad, buttonsTop, buttonWidth * 3 / 2, buttonHeight);
        return new TutorialLayout(panel, title, counter, progress, demo, body, back, next, skip);
    }

    /// <summary>Takes the clicks and keys of one update.</summary>
    /// <param name="elapsed">The time since the last update.</param>
    /// <param name="input">What the player did.</param>
    /// <param name="window">The window's area.</param>
    public void Update(TimeSpan elapsed, SceneInput input, Rectangle window)
    {
        _time += elapsed.TotalSeconds;
        KeyboardState keys = Keyboard.GetState();
        bool Pressed(Keys key) => keys.IsKeyDown(key) && _keysBefore.IsKeyUp(key);
        TutorialLayout layout = Layout(window);
        try
        {
            if (_mode == Mode.Offer)
            {
                if (input.QuitPressed || (input.Clicked && layout.Back.Contains(input.Pointer)))
                    Close();
                else if (Pressed(Keys.Enter) || (input.Clicked && layout.Next.Contains(input.Pointer)))
                    Open();
                return;
            }

            if (input.QuitPressed || (input.Clicked && layout.Skip.Contains(input.Pointer)))
                Close();
            else if (Pressed(Keys.Right) || Pressed(Keys.Enter) || Pressed(Keys.Space) || (input.Clicked && layout.Next.Contains(input.Pointer)))
                Turn(1);
            else if ((Pressed(Keys.Left) && _page > 0) || (input.Clicked && _page > 0 && layout.Back.Contains(input.Pointer)))
                Turn(-1);
        }
        finally
        {
            _keysBefore = keys;
        }
    }

    /// <summary>Draws the light on a part of the editor, the panel and what is in it.</summary>
    /// <param name="sprites">A sprite batch that has begun.</param>
    /// <param name="rounded">The shapes.</param>
    /// <param name="font">The words' font.</param>
    /// <param name="art">The rectangles.</param>
    /// <param name="window">The window's area.</param>
    /// <param name="pointer">The mouse position.</param>
    /// <param name="regions">Finds the area of a part of the editor by its name, or null.</param>
    /// <param name="glow">Where in its cycle the light round the part pointed at is, from 0 to 1.</param>
    public void Draw(SpriteBatch sprites, RoundedShapes rounded, UiFont font, MapEditorArt art, Rectangle window, Point pointer,
        Func<string, Rectangle?> regions, float glow)
    {
        if (_mode == Mode.Closed)
            return;

        TutorialLook look = _settings.Look;
        TutorialPage? page = _mode == Mode.Page ? _settings.Pages[_page] : null;
        Rectangle? lit = page?.Spotlight is { } name ? regions(name) : null;
        DrawDim(sprites, art, window, lit, look);
        if (lit is { } area)
        {
            area.Inflate(6, 6);
            float pulse = 0.55f + 0.45f * MathF.Sin(glow * MathHelper.TwoPi);
            rounded.Outline(sprites, area, 6, 4, look.SpotlightColor * pulse);
        }

        TutorialLayout layout = Layout(window);
        rounded.Fill(sprites, layout.Panel, Corner, look.PanelColor);
        rounded.Outline(sprites, layout.Panel, Corner, 2, look.BorderColor);
        float titleSize = window.Height * look.TitleTextFraction;
        float bodySize = window.Height * look.BodyTextFraction;
        float smallSize = bodySize * 0.8f;
        TutorialText text = _settings.Text;
        if (page is null)
        {
            DrawOffer(sprites, rounded, font, layout, pointer, titleSize, bodySize);
            return;
        }

        font.DrawLeft(sprites, page.Title, new Vector2(layout.Title.X, layout.Title.Y), titleSize, look.TitleColor, layout.Title.Width);
        string counter = text.Step.Replace("{0}", (_page + 1).ToString()).Replace("{1}", _settings.Pages.Length.ToString());
        float counterWidth = font.Width(counter, smallSize);
        font.DrawLeft(sprites, counter, new Vector2(layout.Counter.Right - counterWidth, layout.Counter.Y + titleSize * 0.15f), smallSize,
            look.DimTextColor);
        art.Rect(sprites, layout.Progress, look.BorderColor);
        art.Rect(sprites, new Rectangle(layout.Progress.X, layout.Progress.Y, layout.Progress.Width * (_page + 1) / _settings.Pages.Length,
            layout.Progress.Height), look.PrimaryColor);
        if (page.Demo is not null)
            DrawDemo(sprites, rounded, font, art, layout.Demo, page.Demo, look.Demo, (float)bodySize);

        DrawBody(sprites, rounded, font, layout.Body, page, look, bodySize);
        if (_page > 0)
            DrawButton(sprites, rounded, font, layout.Back, text.Back, pointer, look.ButtonColor, look.ButtonHoverColor, look.ButtonTextColor);
        bool last = _page == _settings.Pages.Length - 1;
        DrawButton(sprites, rounded, font, layout.Next, last ? text.Done : text.Next, pointer, look.PrimaryColor, look.PrimaryHoverColor,
            look.PrimaryTextColor);
        DrawButton(sprites, rounded, font, layout.Skip, text.Skip, pointer, look.ButtonColor, look.ButtonHoverColor, look.ButtonTextColor);
        float keysSize = smallSize * 0.9f;
        int keysLeft = layout.Skip.Right + 10;
        int keysRight = (_page > 0 ? layout.Back.X : layout.Next.X) - 10;
        font.DrawMiddle(sprites, text.Keys, new Vector2((keysLeft + keysRight) / 2f, layout.Next.Center.Y), keysSize, look.DimTextColor,
            Math.Max(1, keysRight - keysLeft));
    }

    /// <summary>Dims the window, leaving a hole round the part a page points at.</summary>
    /// <param name="sprites">A sprite batch that has begun.</param>
    /// <param name="art">The map editor's art.</param>
    /// <param name="window">The window's area.</param>
    /// <param name="lit">The part left lit, or <see langword="null"/> to dim it all.</param>
    /// <param name="look">The colours and sizes to draw with.</param>
    private static void DrawDim(SpriteBatch sprites, MapEditorArt art, Rectangle window, Rectangle? lit, TutorialLook look)
    {
        Color dim = look.DimColor * look.DimOpacity;
        if (lit is not { } hole)
        {
            art.Rect(sprites, window, dim);
            return;
        }

        hole.Inflate(6, 6);
        hole = Rectangle.Intersect(hole, window);
        art.Rect(sprites, new Rectangle(0, 0, window.Width, hole.Y), dim);
        art.Rect(sprites, new Rectangle(0, hole.Bottom, window.Width, window.Height - hole.Bottom), dim);
        art.Rect(sprites, new Rectangle(0, hole.Y, hole.X, hole.Height), dim);
        art.Rect(sprites, new Rectangle(hole.Right, hole.Y, window.Width - hole.Right, hole.Height), dim);
    }

    /// <summary>Draws the offer of the tutorial: its title, its words, and the buttons that refuse and accept it.</summary>
    /// <param name="sprites">A sprite batch that has begun.</param>
    /// <param name="rounded">The rounded shapes to draw with.</param>
    /// <param name="font">The font.</param>
    /// <param name="layout">Where the parts of the panel are.</param>
    /// <param name="pointer">The pointer, in window pixels.</param>
    /// <param name="titleSize">The title's text size.</param>
    /// <param name="bodySize">The words' text size.</param>
    private void DrawOffer(SpriteBatch sprites, RoundedShapes rounded, UiFont font, TutorialLayout layout, Point pointer, float titleSize,
        float bodySize)
    {
        TutorialLook look = _settings.Look;
        TutorialText text = _settings.Text;
        font.DrawLeft(sprites, text.OfferTitle, new Vector2(layout.Title.X, layout.Title.Y), titleSize, look.TitleColor, layout.Panel.Width - 2 * Pad);
        float y = layout.Title.Bottom + 18;
        foreach (string paragraph in text.OfferBody)
        {
            foreach (string line in font.Wrap(paragraph, bodySize, layout.Panel.Width - 2 * Pad, int.MaxValue))
            {
                font.DrawLeft(sprites, line, new Vector2(layout.Panel.X + Pad, y), bodySize, look.BodyColor);
                y += bodySize * font.LineHeightFraction * 1.2f;
            }

            y += bodySize * 0.5f;
        }

        // In the question, the "back" place holds the refusal and the "next" place the yes.
        DrawButton(sprites, rounded, font, layout.Back, text.No, pointer, look.ButtonColor, look.ButtonHoverColor, look.ButtonTextColor);
        DrawButton(sprites, rounded, font, layout.Next, text.Yes, pointer, look.PrimaryColor, look.PrimaryHoverColor, look.PrimaryTextColor);
    }

    /// <summary>Draws a button, lighter under the pointer.</summary>
    /// <param name="sprites">A sprite batch that has begun.</param>
    /// <param name="rounded">The rounded shapes to draw with.</param>
    /// <param name="font">The font.</param>
    /// <param name="button">The button's area.</param>
    /// <param name="words">Its words.</param>
    /// <param name="pointer">The pointer, in window pixels.</param>
    /// <param name="fill">Its colour.</param>
    /// <param name="hover">Its colour under the pointer.</param>
    /// <param name="text">The words' colour.</param>
    private static void DrawButton(SpriteBatch sprites, RoundedShapes rounded, UiFont font, Rectangle button, string words, Point pointer,
        Color fill, Color hover, Color text)
    {
        rounded.Fill(sprites, button, 6, button.Contains(pointer) ? hover : fill);
        font.DrawMiddle(sprites, words, button.Center.ToVector2(), button.Height * 0.42f, text, button.Width - 12);
    }

    /// <summary>Draws a page's words, with its tip below them.</summary>
    /// <param name="sprites">A sprite batch that has begun.</param>
    /// <param name="rounded">The rounded shapes to draw with.</param>
    /// <param name="font">The font.</param>
    /// <param name="area">The space for the words.</param>
    /// <param name="page">The page.</param>
    /// <param name="look">The colours and sizes to draw with.</param>
    /// <param name="size">The text size.</param>
    private void DrawBody(SpriteBatch sprites, RoundedShapes rounded, UiFont font, Rectangle area, TutorialPage page, TutorialLook look,
        float size)
    {
        float tipSize = size * 0.92f;
        // Shrink the words a little at a time until the paragraphs and the tip fit the space.
        for (int attempt = 0; attempt < 12; attempt++)
        {
            (List<string> lines, List<int> breaks, List<string> tipLines) = Flow(font, page, area.Width, size, tipSize);
            float lineHeight = size * font.LineHeightFraction * 1.15f;
            float tipLineHeight = tipSize * font.LineHeightFraction * 1.15f;
            float tipHeight = tipLines.Count == 0 ? 0 : tipLines.Count * tipLineHeight + 18;
            float needed = lines.Count * lineHeight + breaks.Count * size * 0.45f + (tipHeight > 0 ? tipHeight + 8 : 0);
            if (needed <= area.Height || attempt == 11)
            {
                float y = area.Y;
                for (int i = 0; i < lines.Count; i++)
                {
                    if (breaks.Contains(i) && i > 0)
                        y += size * 0.45f;
                    font.DrawLeft(sprites, lines[i], new Vector2(area.X, y), size, look.BodyColor);
                    y += lineHeight;
                }

                if (tipHeight > 0)
                {
                    var box = new Rectangle(area.X, (int)MathF.Min(area.Bottom - tipHeight, y + 8), area.Width, (int)tipHeight);
                    rounded.Fill(sprites, box, 6, look.TipColor);
                    for (int i = 0; i < tipLines.Count; i++)
                        font.DrawLeft(sprites, tipLines[i], new Vector2(box.X + 10, box.Y + 9 + i * tipLineHeight), tipSize, look.TipTextColor);
                }

                return;
            }

            size *= 0.95f;
            tipSize *= 0.95f;
        }
    }

    // The body's lines in order, the lines that start a new paragraph, and the lines of the tip.
    private (List<string> Lines, List<int> Breaks, List<string> Tip) Flow(UiFont font, TutorialPage page, int width, float size, float tipSize)
    {
        List<string> lines = [];
        List<int> breaks = [];
        foreach (string paragraph in page.Body)
        {
            breaks.Add(lines.Count);
            lines.AddRange(font.Wrap(paragraph, size, width, int.MaxValue));
        }

        List<string> tip = page.Tip is null
            ? []
            : font.Wrap($"{_settings.Text.Tip}: {page.Tip}", tipSize, width - 20, int.MaxValue);
        return (lines, breaks, tip);
    }

    /// <summary>Draws a page's animation at this moment: the grid, its squares, walls, marks and links, the pointer and the label.</summary>
    /// <param name="sprites">A sprite batch that has begun.</param>
    /// <param name="rounded">The rounded shapes to draw with.</param>
    /// <param name="font">The font.</param>
    /// <param name="art">The map editor's art.</param>
    /// <param name="area">The animation's area.</param>
    /// <param name="demo">The animation.</param>
    /// <param name="look">The colours and sizes to draw with.</param>
    /// <param name="textSize">The text size.</param>
    private void DrawDemo(SpriteBatch sprites, RoundedShapes rounded, UiFont font, MapEditorArt art, Rectangle area, TutorialDemo demo,
        TutorialDemoLook look, float textSize)
    {
        art.Rect(sprites, area, look.FrameColor);
        var inside = new Rectangle(area.X + 2, area.Y + 2, area.Width - 4, area.Height - 4);
        art.Rect(sprites, inside, look.PaperColor);
        float cell = MathF.Min((float)inside.Width / demo.Columns, (float)(inside.Height - textSize * 1.6f) / demo.Rows);
        var grid = new Rectangle((int)(inside.Center.X - cell * demo.Columns / 2), inside.Y + 2, (int)(cell * demo.Columns), (int)(cell * demo.Rows));
        TutorialDemoState state = TutorialDemoState.At(demo, _time, look.ClickSeconds);
        Rectangle Cell(int x, int y) => new(grid.X + (int)(x * cell), grid.Y + (int)(y * cell), (int)cell + 1, (int)cell + 1);
        foreach (((int x, int y), Color color) in state.Cells)
            art.Rect(sprites, Cell(x, y), color);
        for (int i = 0; i <= demo.Columns; i++)
            art.Rect(sprites, new Rectangle(grid.X + (int)(i * cell), grid.Y, 1, grid.Height), look.LineColor);
        for (int i = 0; i <= demo.Rows; i++)
            art.Rect(sprites, new Rectangle(grid.X, grid.Y + (int)(i * cell), grid.Width, 1), look.LineColor);
        foreach (DemoMark mark in state.Marks)
        {
            Rectangle at = Cell(mark.X, mark.Y);
            if (mark.Color is { } fill)
                art.Rect(sprites, at, fill);
            font.DrawMiddle(sprites, mark.Text, at.Center.ToVector2(), cell * 0.4f, look.MarkTextColor, cell * 0.9f);
        }

        int thick = Math.Max(2, (int)(cell * look.WallWidthFraction));
        foreach (DemoEdge edge in state.Edges)
        {
            Rectangle at = Cell(edge.X, edge.Y);
            Color color = edge.Color ?? look.WallColor;
            Rectangle wall = edge.Side switch
            {
                'N' => new Rectangle(at.X, at.Y - thick / 2, at.Width, thick),
                'S' => new Rectangle(at.X, at.Bottom - 1 - thick / 2, at.Width, thick),
                'W' => new Rectangle(at.X - thick / 2, at.Y, thick, at.Height),
                _ => new Rectangle(at.Right - 1 - thick / 2, at.Y, thick, at.Height),
            };
            art.Rect(sprites, wall, color);
        }

        if (state.Ghost is { } ghost)
        {
            var box = new Rectangle(grid.X + (int)(ghost.X * cell), grid.Y + (int)(ghost.Y * cell), (int)(ghost.Width * cell), (int)(ghost.Height * cell));
            art.Rect(sprites, box, look.GhostColor * 0.25f);
            rounded.Outline(sprites, box, 0, 3, look.GhostColor);
        }

        foreach ((int x, int y) in state.Selected)
            rounded.Outline(sprites, Cell(x, y), 0, 3, look.SelectColor);
        foreach ((int x, int y, int x2, int y2) in state.Links)
            DrawLink(sprites, art, Cell(x, y).Center.ToVector2(), Cell(x2, y2).Center.ToVector2(), look.LinkColor);

        if (state.ShowsPointer)
            DrawPointer(sprites, rounded, grid, cell, state, look);
        float chipSize = textSize * 0.8f;
        if (state.Tool.Length > 0)
        {
            var chip = new Rectangle(area.X + 8, area.Y + 8, (int)font.Width(state.Tool, chipSize) + 20, (int)(chipSize * 1.9f));
            rounded.Fill(sprites, chip, 5, look.ToolChipColor);
            font.DrawMiddle(sprites, state.Tool, chip.Center.ToVector2(), chipSize, look.ToolChipTextColor);
        }

        if (state.Label.Length > 0)
        {
            var strip = new Rectangle(inside.X, inside.Bottom - (int)(textSize * 1.6f), inside.Width, (int)(textSize * 1.6f));
            art.Rect(sprites, strip, look.LabelColor);
            font.DrawMiddle(sprites, state.Label, strip.Center.ToVector2(), textSize * 0.85f, look.LabelTextColor, strip.Width - 16);
        }
    }

    /// <summary>Draws a line of small squares from one place to another, such as from a teleporter to its partner.</summary>
    /// <param name="sprites">A sprite batch that has begun.</param>
    /// <param name="art">The map editor's art.</param>
    /// <param name="from">Where it starts.</param>
    /// <param name="to">Where it ends.</param>
    /// <param name="color">The colour.</param>
    private static void DrawLink(SpriteBatch sprites, MapEditorArt art, Vector2 from, Vector2 to, Color color)
    {
        int dots = Math.Max(1, (int)(Vector2.Distance(from, to) / 3));
        for (int i = 0; i <= dots; i++)
        {
            Vector2 at = Vector2.Lerp(from, to, (float)i / dots);
            art.Rect(sprites, new Rectangle((int)at.X - 1, (int)at.Y - 1, 3, 3), color);
        }
    }

    /// <summary>Draws the pointer, with a ring spreading out from each recent click.</summary>
    /// <param name="sprites">A sprite batch that has begun.</param>
    /// <param name="rounded">The rounded shapes to draw with.</param>
    /// <param name="grid">The animation's grid.</param>
    /// <param name="cell">The size of a cell, in pixels.</param>
    /// <param name="state">What the animation shows at this moment.</param>
    /// <param name="look">The colours and sizes to draw with.</param>
    private static void DrawPointer(SpriteBatch sprites, RoundedShapes rounded, Rectangle grid, float cell, TutorialDemoState state,
        TutorialDemoLook look)
    {
        foreach ((double age, Vector2 place) in state.Clicks)
        {
            float t = (float)(age / look.ClickSeconds);
            int radius = (int)(cell * (0.15f + 0.5f * t));
            var centre = new Vector2(grid.X + place.X * cell, grid.Y + place.Y * cell);
            var ring = new Rectangle((int)centre.X - radius, (int)centre.Y - radius, radius * 2, radius * 2);
            rounded.Outline(sprites, ring, radius, 3, look.ClickColor * (1 - t));
        }

        var at = new Vector2(grid.X + state.Pointer.X * cell, grid.Y + state.Pointer.Y * cell);
        int size = Math.Max(10, (int)(cell * 0.32f));
        var dot = new Rectangle((int)at.X - size / 2, (int)at.Y - size / 2, size, size);
        rounded.Fill(sprites, dot, size / 2, look.PointerOutlineColor);
        dot.Inflate(-2, -2);
        rounded.Fill(sprites, dot, dot.Width / 2, look.PointerColor);
    }
}
