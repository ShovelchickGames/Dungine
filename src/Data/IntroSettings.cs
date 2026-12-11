// 261211_code
// 261211_documentation

using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using ShovelchickGames.Startup;

namespace Dungine.Data;

/// <summary>AppData/Game/Intro/SGIntro/SGIntro.json: the older Shovelchick Games intro, which is not in the flow.</summary>
/// <param name="HoldSeconds">How long the last frame is held.</param>
/// <param name="FadeSeconds">How long the fade takes.</param>
/// <param name="FadeColor">The colour faded to.</param>
/// <param name="Ident">The animation itself.</param>
/// <param name="Music">Optional WAV cue played during the studio intro.</param>
internal sealed record StudioIntroSettings(
    float HoldSeconds, float FadeSeconds, Color FadeColor, ShovelchickIntroSettings Ident, string? Music = null);

/// <summary>AppData/Game/Intro/StudioLogo/StudioLogo.json: the studio logo and "Powered by Dungine" screens.</summary>
/// <param name="Images">The images shown in order, each as large as fits and centred; each slides off to the left as the next slides in from the right.</param>
/// <param name="HoldSeconds">How long each image stays on screen.</param>
/// <param name="SlideSeconds">How long the slide from one image to the next takes.</param>
/// <param name="Hotspots">The places on the images that can be clicked. A click anywhere else does nothing; Space, Enter and the Start button still skip.</param>
/// <param name="Announcements">What is spoken when a mode is switched on.</param>
/// <param name="BackgroundColor">The colour that fills the rest of the screen behind every image; each image's top-left pixel when left out.</param>
/// <param name="Wordmark">The studio name drawn over one image, which changes its wording and colour; none when left out.</param>
internal sealed record StudioLogoSettings(
    string[] Images, float HoldSeconds, float SlideSeconds, StudioLogoHotspot[] Hotspots, StudioLogoAnnouncements Announcements,
    Color? BackgroundColor = null, StudioLogoWordmark? Wordmark = null)
{
    /// <summary>The file, inside AppData.</summary>
    public const string File = "Game/Intro/StudioLogo/StudioLogo.json";
}

/// <summary>
/// A line of text drawn over one studio logo image. After <paramref name="StartSeconds"/> its letters morph from
/// <paramref name="From"/> to <paramref name="To"/>, the line stays centred, and the text and the image's ink fade from
/// <paramref name="InkColor"/> to <paramref name="ToColor"/>. The image is a dark drawing on white, so it has no lettering of its own.
/// </summary>
/// <param name="Image">The place of the image in the list of images.</param>
/// <param name="Font">The font settings file.</param>
/// <param name="From">The wording at first.</param>
/// <param name="To">The wording after the morph.</param>
/// <param name="Size">The text size, in pixels of the image's file.</param>
/// <param name="X">The middle of the line across, in pixels of the image's file.</param>
/// <param name="Y">The middle of the capital letters' height, in pixels of the image's file.</param>
/// <param name="InkColor">The colour of the drawing and the text at first.</param>
/// <param name="ToColor">The colour they change to.</param>
/// <param name="StartSeconds">How long after the image is shown the change begins.</param>
/// <param name="TransitionSeconds">How long the change takes.</param>
/// <param name="HoldSeconds">How long the image stays after the change is complete.</param>
internal sealed record StudioLogoWordmark(
    int Image, string Font, string From, string To, float Size, float X, float Y,
    Color InkColor, Color ToColor, float StartSeconds, float TransitionSeconds, float HoldSeconds);

/// <summary>The announcer's lines said when a mode is switched on from a hotspot, by their names in <c>Game/Audio/Voice/CheatCode.json</c>.</summary>
/// <param name="Debug">Said when debug mode is switched on.</param>
/// <param name="Design">Said when design mode is switched on.</param>
internal sealed record StudioLogoAnnouncements(string Debug, string Design);

/// <summary>A place on one of the studio logo images that does something when it is clicked.</summary>
/// <param name="Image">The place of the image in <c>images</c>, from 0.</param>
/// <param name="Action"><c>skip</c> leaves the screens, <c>next</c> goes on to the next image, <c>debug</c> turns debug mode on and <c>design</c> turns design mode on, until the game exits.</param>
/// <param name="X">The left edge, in pixels of the image's own file.</param>
/// <param name="Y">The top edge, in pixels of the image's own file.</param>
/// <param name="Width">The width, in pixels of the image's own file.</param>
/// <param name="Height">The height, in pixels of the image's own file.</param>
internal sealed record StudioLogoHotspot(int Image, string Action, int X, int Y, int Width, int Height);

/// <summary>AppData/Game/Intro/TitleScreen/TitleScreen.json</summary>
/// <param name="BackgroundColor">The screen's colour.</param>
/// <param name="TitleFont">The font file of the title.</param>
/// <param name="TitleColor">The title's colour.</param>
/// <param name="TitleHeightFraction">The title's text size as a part of the window's height.</param>
/// <param name="MaxTitleWidthFraction">The most of the window's width the title may take; a wider one is shrunk.</param>
/// <param name="MenuButtons">The row of buttons under the title.</param>
/// <param name="AppearanceSound">Optional WAV file played when the title appears.</param>
internal sealed record TitleSettings(
    Color BackgroundColor,
    string TitleFont,
    Color TitleColor,
    float TitleHeightFraction,
    float MaxTitleWidthFraction,
    MenuButtonsSettings MenuButtons,
    string? AppearanceSound = null);

/// <summary>What pressing a title-screen menu button does.</summary>
internal enum TitleAction
{
    /// <summary>Nothing yet: the button is a placeholder.</summary>
    None,

    /// <summary>Starts a new game (the New Game button): leads to the screen after the title screen in <c>Game/Flow.json</c>.</summary>
    Play,

    /// <summary>Asks to leave the game, with the question Esc asks on this screen (<c>Game/Flow.json</c>).</summary>
    Quit,
}

/// <summary>One button of the title screen's menu.</summary>
/// <param name="Text">The words on the button.</param>
/// <param name="Action">What pressing it does; left out, it does nothing yet.</param>
internal sealed record MenuButton(string Text, TitleAction Action = TitleAction.None);

/// <summary>The row of buttons on the title screen: New Game and the others, all of one size and style.</summary>
/// <param name="Font">The font file of the words.</param>
/// <param name="DelaySeconds">How long the title shows before the buttons appear.</param>
/// <param name="HeightFraction">Each button's height as a part of the window's.</param>
/// <param name="MaxSpaceFraction">The most of the space under the title the buttons' height may take.</param>
/// <param name="GapFraction">The gap between buttons as a part of a button's height.</param>
/// <param name="MaxRowWidthFraction">The most of the window's width the whole row may take.</param>
/// <param name="Fill">The buttons' colour.</param>
/// <param name="TextColor">The words' colour.</param>
/// <param name="Buttons">The buttons, from the left.</param>
internal sealed record MenuButtonsSettings(
    string Font, float DelaySeconds, float HeightFraction, float MaxSpaceFraction, float GapFraction,
    float MaxRowWidthFraction, Color Fill, Color TextColor, MenuButton[] Buttons);

/// <summary>A placeholder with a line of words and a button, used by <c>Genre/DungeonCrawler/Dudeburg/DungeonIntro.json</c>.</summary>
/// <param name="Font">The font file of the words.</param>
/// <param name="Message">The words shown in the middle of the window.</param>
/// <param name="BackgroundColor">The window's colour.</param>
/// <param name="TextColor">The colour of the words and the button's text.</param>
/// <param name="MessageHeightFraction">The words' height as a part of the window's.</param>
/// <param name="ButtonText">The words on the button at the bottom centre.</param>
/// <param name="ButtonHeightFraction">The button text's height as a part of the window's.</param>
/// <param name="ButtonBottomFraction">The gap between the button and the window's bottom as a part of the window's height.</param>
internal sealed record PlaceholderSettings(
    string Font, string Message, Color BackgroundColor, Color TextColor, float MessageHeightFraction,
    string ButtonText, float ButtonHeightFraction, float ButtonBottomFraction);
