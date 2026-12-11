// 261211_code
// 261211_documentation

using Microsoft.Xna.Framework;

namespace Dungine.Data;

/// <summary>AppData/Game/Messages.json: the questions the game asks, such as whether to leave the game.</summary>
/// <param name="Font">The font settings file for the words.</param>
/// <param name="DesignWidth">The width of the area the sizes below are written for, which scales to the window.</param>
/// <param name="DesignHeight">The height of that area.</param>
/// <param name="DimColor">The colour the screen behind the question is darkened with.</param>
/// <param name="DimOpacityFraction">How strongly, 0 to 1.</param>
/// <param name="Panel">The box the question is in.</param>
/// <param name="Message">The question's words.</param>
/// <param name="Button">The two answer buttons.</param>
/// <param name="Dialogs">The questions by name, as the flow files and the screens' own settings name them.</param>
internal sealed record DialogSettings(
    string Font, int DesignWidth, int DesignHeight, Color DimColor, float DimOpacityFraction,
    DialogPanel Panel, DialogMessage Message, DialogButton Button, Dictionary<string, DialogText> Dialogs)
{
    /// <summary>The file, inside AppData.</summary>
    public const string File = "Game/Messages.json";

    /// <summary>Checks that the design size is above zero.</summary>
    /// <param name="file">The file named in the error.</param>
    /// <returns>These settings.</returns>
    /// <exception cref="InvalidDataException">The design size is zero or less.</exception>
    public DialogSettings Validate(string file) =>
        DesignWidth > 0 && DesignHeight > 0
            ? this
            : throw new InvalidDataException($"{file}: \"designWidth\" and \"designHeight\" must be above 0.");
}

/// <summary>The box a question is in, in design pixels.</summary>
/// <param name="Width">The width.</param>
/// <param name="Height">The height.</param>
/// <param name="Color">The fill.</param>
/// <param name="BorderColor">The outline's colour.</param>
/// <param name="BorderWidth">The outline's width.</param>
/// <param name="CornerRadius">The corner radius.</param>
internal sealed record DialogPanel(int Width, int Height, Color Color, Color BorderColor, int BorderWidth, int CornerRadius);

/// <summary>A question's words, in design pixels.</summary>
/// <param name="Size">The text size.</param>
/// <param name="Color">The colour.</param>
/// <param name="Top">The space between the box's top and the first line.</param>
/// <param name="MaxWidth">The width a line is wrapped to.</param>
/// <param name="MaxLines">The most lines.</param>
internal sealed record DialogMessage(int Size, Color Color, int Top, int MaxWidth, int MaxLines);

/// <summary>The yes and no buttons, in design pixels.</summary>
/// <param name="Width">The width of each.</param>
/// <param name="Height">The height of each.</param>
/// <param name="Gap">The space between them.</param>
/// <param name="BottomMargin">The space between them and the box's bottom.</param>
/// <param name="TextSize">The size of their words.</param>
/// <param name="CornerRadius">The corner radius.</param>
/// <param name="ConfirmColor">The yes button's fill.</param>
/// <param name="ConfirmHoverColor">Its fill under the pointer.</param>
/// <param name="ConfirmTextColor">Its words.</param>
/// <param name="CancelColor">The no button's fill.</param>
/// <param name="CancelHoverColor">Its fill under the pointer.</param>
/// <param name="CancelTextColor">Its words.</param>
internal sealed record DialogButton(
    int Width, int Height, int Gap, int BottomMargin, int TextSize, int CornerRadius,
    Color ConfirmColor, Color ConfirmHoverColor, Color ConfirmTextColor,
    Color CancelColor, Color CancelHoverColor, Color CancelTextColor);

/// <summary>What the game does when a question is answered yes.</summary>
internal enum DialogAction
{
    /// <summary>The game ends.</summary>
    ExitGame,
    /// <summary>The match is given up and the title screen comes back.</summary>
    ReturnToTitle,
    /// <summary>The screen that asked is told, and acts itself (see <c>IScene.Confirmed</c>).</summary>
    TellScene
}

/// <summary>One question's words.</summary>
/// <param name="Message">The question.</param>
/// <param name="Confirm">The yes button's label.</param>
/// <param name="Cancel">The no button's label.</param>
/// <param name="OnConfirm">What the game does on yes.</param>
internal sealed record DialogText(string Message, string Confirm, string Cancel, DialogAction OnConfirm);
