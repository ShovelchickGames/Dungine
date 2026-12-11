// 261211_code
// 261211_documentation

using Microsoft.Xna.Framework;

namespace Dungine.Data;

/// <summary>
/// The map editor's tutorial, a wizard of pages that explains the editor with words and small looping animations. Everything it
/// says and shows is written in <c>Genre/DungeonCrawler/MapEditor/Tutorial.json</c>.
/// </summary>
/// <param name="Look">The size and colours of the wizard's panel.</param>
/// <param name="Text">The words of the offer and of the wizard's buttons.</param>
/// <param name="Pages">The pages, in the order they are shown.</param>
internal sealed record TutorialSettings(TutorialLook Look, TutorialText Text, TutorialPage[] Pages)
{
    /// <summary>The names a page's <c>spotlight</c> may take, each a part of the editor the wizard can point at.</summary>
    public static readonly string[] Spotlights =
    [
        "leftColumn", "miniMap", "floorBar", "floorTabs", "tabs", "tools", "undoRedo", "tiles", "grid", "rightColumn", "helpButton",
        "closeButton", "saveButton",
    ];

    /// <summary>The places the wizard's panel may be put on a page.</summary>
    public static readonly string[] Anchors = ["center", "top", "bottom"];

    /// <summary>What the steps of an animation can do.</summary>
    public static readonly string[] Steps =
    [
        "move", "click", "fill", "unfill", "edge", "unedge", "mark", "unmark", "ghost", "select", "unselect", "link", "unlink", "label",
        "tool", "clear",
    ];

    /// <summary>Checks the numbers and names the wizard cannot work without.</summary>
    /// <param name="file">The file named in an error.</param>
    /// <returns>These settings.</returns>
    /// <exception cref="InvalidDataException">A page is missing, a name is unknown or a number is out of range.</exception>
    public TutorialSettings Validate(string file)
    {
        if (Pages.Length == 0)
            throw new InvalidDataException($"{file}: \"pages\" needs at least one page.");
        if (Look.PanelWidth < 400 || Look.PanelHeight < 300 || Look.DimOpacity is < 0 or > 1 || Look.DemoHeightFraction is <= 0 or > 0.7f
            || Look.BodyTextFraction is <= 0 or > 0.1f || Look.TitleTextFraction is <= 0 or > 0.1f)
            throw new InvalidDataException($"{file}: \"look\" has a size or fraction out of range.");
        foreach (TutorialPage page in Pages)
        {
            if (page.Body.Length == 0)
                throw new InvalidDataException($"{file}: page \"{page.Id}\" needs at least one line of \"body\".");
            if (page.Spotlight is not null && !Spotlights.Contains(page.Spotlight))
                throw new InvalidDataException($"{file}: page \"{page.Id}\" has the unknown spotlight \"{page.Spotlight}\".");
            if (!Anchors.Contains(page.Anchor))
                throw new InvalidDataException($"{file}: page \"{page.Id}\" has the unknown anchor \"{page.Anchor}\".");
            page.Demo?.Validate(file, page.Id);
        }

        if (Pages.Select(page => page.Id).Distinct().Count() != Pages.Length)
            throw new InvalidDataException($"{file}: every page needs its own \"id\".");
        return this;
    }
}

/// <summary>How the wizard looks.</summary>
/// <param name="PanelWidth">The panel's width in pixels.</param>
/// <param name="PanelHeight">The panel's height in pixels.</param>
/// <param name="DimColor">The colour laid over the editor round the part pointed at.</param>
/// <param name="DimOpacity">How much of the editor that colour hides, from 0 to 1.</param>
/// <param name="SpotlightColor">The light that circles the part pointed at.</param>
/// <param name="PanelColor">The panel's fill.</param>
/// <param name="BorderColor">The panel's outline.</param>
/// <param name="TitleColor">A page's title.</param>
/// <param name="BodyColor">A page's words.</param>
/// <param name="DimTextColor">The step counter and the keys.</param>
/// <param name="TipColor">The box that holds a page's tip.</param>
/// <param name="TipTextColor">The words of a tip.</param>
/// <param name="ButtonColor">A button's fill.</param>
/// <param name="ButtonHoverColor">A button under the pointer.</param>
/// <param name="ButtonTextColor">A button's words.</param>
/// <param name="PrimaryColor">The button that goes on, and the progress bar.</param>
/// <param name="PrimaryHoverColor">That button under the pointer.</param>
/// <param name="PrimaryTextColor">Its words.</param>
/// <param name="TitleTextFraction">The title's size as a part of the window's height.</param>
/// <param name="BodyTextFraction">The words' size as a part of the window's height.</param>
/// <param name="DemoHeightFraction">The animation's height as a part of the panel's height.</param>
/// <param name="Demo">How the animations are drawn.</param>
internal sealed record TutorialLook(
    int PanelWidth, int PanelHeight, Color DimColor, float DimOpacity, Color SpotlightColor, Color PanelColor, Color BorderColor,
    Color TitleColor, Color BodyColor, Color DimTextColor, Color TipColor, Color TipTextColor, Color ButtonColor, Color ButtonHoverColor,
    Color ButtonTextColor, Color PrimaryColor, Color PrimaryHoverColor, Color PrimaryTextColor, float TitleTextFraction,
    float BodyTextFraction, float DemoHeightFraction, TutorialDemoLook Demo);

/// <summary>How the animations are drawn: a small graph-paper grid with a pointer on it.</summary>
/// <param name="PaperColor">The grid's background.</param>
/// <param name="LineColor">The grid's lines.</param>
/// <param name="FrameColor">The animation's outline.</param>
/// <param name="WallColor">A wall.</param>
/// <param name="WallWidthFraction">A wall's thickness as a part of a cell.</param>
/// <param name="SelectColor">The light round a selected square.</param>
/// <param name="GhostColor">The preview of a rectangle being dragged out.</param>
/// <param name="LinkColor">The line between the two ends of a warp, or from a key to its door.</param>
/// <param name="PointerColor">The pointer's fill.</param>
/// <param name="PointerOutlineColor">The pointer's outline.</param>
/// <param name="ClickColor">The ring that spreads where the pointer clicks.</param>
/// <param name="ClickSeconds">How long that ring takes to spread and fade.</param>
/// <param name="ToolChipColor">The label of the tool in use, at the animation's top left.</param>
/// <param name="ToolChipTextColor">That label's words.</param>
/// <param name="LabelColor">The strip that narrates what is happening, at the animation's bottom.</param>
/// <param name="LabelTextColor">The narration's words.</param>
/// <param name="MarkTextColor">The letters drawn on a square.</param>
internal sealed record TutorialDemoLook(
    Color PaperColor, Color LineColor, Color FrameColor, Color WallColor, float WallWidthFraction, Color SelectColor, Color GhostColor,
    Color LinkColor, Color PointerColor, Color PointerOutlineColor, Color ClickColor, float ClickSeconds, Color ToolChipColor,
    Color ToolChipTextColor, Color LabelColor, Color LabelTextColor, Color MarkTextColor);

/// <summary>The words of the offer and of the wizard's buttons.</summary>
/// <param name="OfferTitle">The heading of the question asked the first time the editor opens.</param>
/// <param name="OfferBody">The question's lines.</param>
/// <param name="Yes">The button that starts the tutorial.</param>
/// <param name="No">The button that declines it.</param>
/// <param name="Back">The button to the page before.</param>
/// <param name="Next">The button to the page after.</param>
/// <param name="Done">The button on the last page.</param>
/// <param name="Skip">The button that leaves the tutorial.</param>
/// <param name="Step">The counter; <c>{0}</c> stands for the page and <c>{1}</c> for how many there are.</param>
/// <param name="Help">The editor's button that opens the tutorial again.</param>
/// <param name="Keys">The line that tells which keys move through the pages.</param>
/// <param name="Tip">The label on a page's tip.</param>
internal sealed record TutorialText(
    string OfferTitle, string[] OfferBody, string Yes, string No, string Back, string Next, string Done, string Skip, string Step,
    string Help, string Keys, string Tip);

/// <summary>One page of the wizard.</summary>
/// <param name="Id">The page's name, which no other page has.</param>
/// <param name="Title">The page's heading.</param>
/// <param name="Body">The page's paragraphs.</param>
/// <param name="Tip">A short hint set apart under the words, if the page has one.</param>
/// <param name="Spotlight">The part of the editor the page points at (one of <see cref="TutorialSettings.Spotlights"/>), if any.</param>
/// <param name="Anchor">Where the panel sits: <c>center</c>, <c>top</c> or <c>bottom</c>, so that it keeps off what is pointed at.</param>
/// <param name="Demo">The animation under the heading, if the page has one.</param>
internal sealed record TutorialPage(
    string Id, string Title, string[] Body, string Anchor, string? Tip = null, string? Spotlight = null, TutorialDemo? Demo = null);

/// <summary>
/// A looping animation on a small grid: a script of steps at moments of its loop. The pointer moves between the places its
/// <c>move</c> steps name, and every other step changes what is drawn from its moment on, until the loop starts again.
/// </summary>
/// <param name="Columns">The cells across.</param>
/// <param name="Rows">The cells down.</param>
/// <param name="Seconds">How long the loop is.</param>
/// <param name="Steps">The script, in time order.</param>
/// <param name="Tool">The tool in use at the start, shown at the top left (changed by a <c>tool</c> step).</param>
internal sealed record TutorialDemo(int Columns, int Rows, double Seconds, TutorialStep[] Steps, string? Tool = null)
{
    /// <summary>Checks the grid, the loop and every step.</summary>
    /// <param name="file">The file named in an error.</param>
    /// <param name="page">The page named in an error.</param>
    /// <exception cref="InvalidDataException">A size, a moment or a step is not valid.</exception>
    public void Validate(string file, string page)
    {
        if (Columns is < 2 or > 16 || Rows is < 2 or > 12 || Seconds is <= 0 or > 60)
            throw new InvalidDataException($"{file}: the animation of page \"{page}\" has a size or length out of range.");
        double last = 0;
        foreach (TutorialStep step in Steps)
        {
            if (!TutorialSettings.Steps.Contains(step.Do))
                throw new InvalidDataException($"{file}: the animation of page \"{page}\" has the unknown step \"{step.Do}\".");
            if (step.At < last || step.At > Seconds)
                throw new InvalidDataException($"{file}: the animation of page \"{page}\" has a step at {step.At} that is out of order or past its end.");
            last = step.At;
            bool needsPlace = step.Do is "move" or "fill" or "unfill" or "edge" or "unedge" or "mark" or "unmark" or "ghost" or "select"
                or "link" or "unlink";
            if (needsPlace && (step.X is null || step.Y is null))
                throw new InvalidDataException($"{file}: a \"{step.Do}\" step of page \"{page}\" needs \"x\" and \"y\".");
            if (step.Do is "edge" or "unedge" && step.Side is not ("N" or "E" or "S" or "W"))
                throw new InvalidDataException($"{file}: an \"{step.Do}\" step of page \"{page}\" needs a \"side\" of N, E, S or W.");
            if (step.Do is "ghost" && (step.Width is null || step.Height is null))
                throw new InvalidDataException($"{file}: a \"ghost\" step of page \"{page}\" needs \"width\" and \"height\".");
            if (step.Do is "link" or "unlink" && (step.X2 is null || step.Y2 is null))
                throw new InvalidDataException($"{file}: a \"{step.Do}\" step of page \"{page}\" needs \"x2\" and \"y2\".");
            if (step.Do is "fill" or "edge" && step.Color is null)
                throw new InvalidDataException($"{file}: a \"{step.Do}\" step of page \"{page}\" needs a \"color\".");
        }
    }
}

/// <summary>One step of an animation. Squares are counted in cells from the grid's top left, and a fraction is a place inside a cell.</summary>
/// <param name="At">The moment of the loop, in seconds, the step happens.</param>
/// <param name="Do">
/// What it does: <c>move</c> (the pointer reaches the place at that moment), <c>click</c> (a ring spreads from the pointer),
/// <c>fill</c> and <c>unfill</c> (a square gets or loses a colour), <c>edge</c> and <c>unedge</c> (a side of a square gets or loses a
/// wall), <c>mark</c> and <c>unmark</c> (letters on a square), <c>ghost</c> (a rectangle's preview, which a later <c>ghost</c> moves
/// and <c>clear</c> removes), <c>select</c> and <c>unselect</c> (the light round a square), <c>link</c> and <c>unlink</c> (a line
/// between two squares), <c>label</c> (the narration, empty for none), <c>tool</c> (the tool shown) and <c>clear</c> (everything but the pointer).
/// </param>
/// <param name="X">The column, in cells; a fraction places the pointer inside the cell.</param>
/// <param name="Y">The row, in cells.</param>
/// <param name="X2">The column the end of a link is at.</param>
/// <param name="Y2">The row the end of a link is at.</param>
/// <param name="Width">The width of a ghost rectangle in cells.</param>
/// <param name="Height">The height of a ghost rectangle in cells.</param>
/// <param name="Side">The side of the square an edge is on: N, E, S or W.</param>
/// <param name="Color">The colour a square or an edge is given, or a mark's fill.</param>
/// <param name="Text">The words of a mark, the narration or the tool.</param>
internal sealed record TutorialStep(
    double At, string Do, double? X = null, double? Y = null, double? X2 = null, double? Y2 = null, double? Width = null,
    double? Height = null, string? Side = null, Color? Color = null, string? Text = null);
