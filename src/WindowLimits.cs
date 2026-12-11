// 261211_code
// 261211_documentation

using System.Reflection;
using System.Runtime.InteropServices;

namespace Dungine;

/// <summary>
/// What MonoGame does not offer, done through the SDL library it runs on: window sizing and a message box.
/// </summary>
internal static class WindowLimits
{
    private const string Sdl = "SDL2";

    /// <summary>Arranges for SDL to be found under whichever name this system uses.</summary>
    static WindowLimits() => NativeLibrary.SetDllImportResolver(typeof(WindowLimits).Assembly, Resolve);

    /// <summary>Stops the player making the window smaller than a size.</summary>
    /// <param name="window">The window's handle, from <c>Window.Handle</c>.</param>
    /// <param name="width">The least width in pixels.</param>
    /// <param name="height">The least height in pixels.</param>
    public static void SetMinimumSize(IntPtr window, int width, int height) =>
        SDL_SetWindowMinimumSize(window, width, height);

    /// <summary>Stops the player making the window larger than a size.</summary>
    /// <param name="window">The window's handle, from <c>Window.Handle</c>.</param>
    /// <param name="width">The greatest width in pixels.</param>
    /// <param name="height">The greatest height in pixels.</param>
    public static void SetMaximumSize(IntPtr window, int width, int height) =>
        SDL_SetWindowMaximumSize(window, width, height);

    /// <summary>
    /// The size of the desktop the window is on, in the same units as the window's size, without the menu bar
    /// or task bar. Falls back to the whole display, and to no limit if SDL cannot say.
    /// </summary>
    /// <param name="window">The window's handle, from <c>Window.Handle</c>.</param>
    /// <returns>The width and height in pixels.</returns>
    public static (int Width, int Height) DesktopSize(IntPtr window)
    {
        int display = Math.Max(0, SDL_GetWindowDisplayIndex(window));
        if (SDL_GetDisplayUsableBounds(display, out SdlRect area) == 0 && area.Width > 0 && area.Height > 0)
            return (area.Width, area.Height);
        if (SDL_GetDisplayBounds(display, out area) == 0 && area.Width > 0 && area.Height > 0)
            return (area.Width, area.Height);
        return (int.MaxValue, int.MaxValue);
    }

    private static SdlEventFilter? _watch;

    /// <summary>
    /// Calls a method with the new size each time the window's size changes, including while the player is
    /// still dragging its edge, when the game's own event loop is stopped by the system.
    /// </summary>
    /// <param name="resized">What to do, given the new width and height in pixels.</param>
    public static void WatchResize(Action<int, int> resized)
    {
        const int windowEvent = 0x200, sizeChanged = 6, resizedEvent = 5;
        _watch = (_, sdlEvent) =>
        {
            // SDL_WindowEvent: type, timestamp, window id, the event's kind in one byte, then two numbers.
            if (Marshal.ReadInt32(sdlEvent) == windowEvent)
            {
                byte kind = Marshal.ReadByte(sdlEvent, 12);
                if (kind is sizeChanged or resizedEvent)
                    resized(Marshal.ReadInt32(sdlEvent, 16), Marshal.ReadInt32(sdlEvent, 20));
            }

            return 0;
        };
        SDL_AddEventWatch(_watch, IntPtr.Zero);
    }

    /// <summary>Reads the client size of the window in pixels, as it is now.</summary>
    /// <param name="window">The window's handle, from <c>Window.Handle</c>.</param>
    /// <returns>The width and height in pixels.</returns>
    public static (int Width, int Height) GetSize(IntPtr window)
    {
        SDL_GetWindowSize(window, out int width, out int height);
        return (width, height);
    }

    /// <summary>Sets the client size of the window in pixels.</summary>
    /// <param name="window">The SDL window.</param>
    /// <param name="width">The width in pixels.</param>
    /// <param name="height">The height in pixels.</param>
    public static void SetSize(IntPtr window, int width, int height) => SDL_SetWindowSize(window, width, height);

    /// <summary>Shows a message in an error box of its own and waits for it to be closed.</summary>
    /// <param name="title">The box's title.</param>
    /// <param name="message">What went wrong.</param>
    public static void ShowError(string title, string message)
    {
        const uint errorIcon = 0x10;
        _ = SDL_ShowSimpleMessageBox(errorIcon, title, message, IntPtr.Zero);
    }

    /// <summary>Lets the window be as large as the system allows again, after <see cref="SetMaximumSize"/>.</summary>
    /// <param name="window">The window's handle, from <c>Window.Handle</c>.</param>
    public static void LiftMaximumSize(IntPtr window) => SDL_SetWindowMaximumSize(window, 100000, 100000);

    private static volatile bool _closeAsked;
    private static bool _windowClosing;
    private static SdlEventFilter? _pressWatch;
    private static volatile bool _leftPressed;

    /// <summary>
    /// Remembers each press of the left mouse button. The button's state is only looked at once an update, so a press
    /// that is over before then, as a tap on a trackpad can be, would otherwise be lost.
    /// </summary>
    public static void WatchLeftPresses()
    {
        _pressWatch = (_, sdlEvent) =>
        {
            // SDL_MouseButtonEvent: the type is first and the button is the byte after four 32-bit fields.
            if (IsLeftPress(Marshal.ReadInt32(sdlEvent), Marshal.ReadByte(sdlEvent, 16)))
                _leftPressed = true;
            return 1;
        };
        SDL_AddEventWatch(_pressWatch, IntPtr.Zero);
    }

    /// <summary>Says whether an event is the left mouse button going down.</summary>
    /// <param name="type">The SDL event's type.</param>
    /// <param name="button">The button of a mouse button event.</param>
    /// <returns><see langword="true"/> if it is.</returns>
    internal static bool IsLeftPress(int type, byte button) => type == 0x401 && button == 1;

    /// <summary>Takes the press of the left button seen since the last call.</summary>
    /// <returns><see langword="true"/> if there was one.</returns>
    public static bool TakeLeftPress()
    {
        bool pressed = _leftPressed;
        _leftPressed = false;
        return pressed;
    }

    private static SdlEventFilter? _quitFilter;

    /// <summary>
    /// Keeps the window's Close button, and Alt+F4, from ending the game at once: the request is held, for the game
    /// to answer, such as with a question, and then see with <see cref="TakeCloseRequest"/>. On macOS, Quit in the menu
    /// bar (and Command-Q, and Quit in the Dock) is not held, so it ends the game with no question.
    /// </summary>
    public static void HoldCloseRequests()
    {
        const int quit = 0x100, windowEvent = 0x200, closeKind = 14;
        bool isMac = OperatingSystem.IsMacOS();
        _quitFilter = (_, sdlEvent) =>
        {
            int type = Marshal.ReadInt32(sdlEvent);
            bool isClose = type == windowEvent && Marshal.ReadByte(sdlEvent, 12) == closeKind;
            if (type != quit && !isClose)
                return 1;

            // The Close button is a close event for the window, and then a quit event once the last window is closed;
            // the game stops on either. A quit event with no close before it is the macOS Quit command.
            if (!HoldsRequest(isClose, _windowClosing, isMac))
                return 1;

            _windowClosing = isClose;
            _closeAsked = true;
            // Returning zero drops the event, so the game does not stop.
            return 0;
        };
        SDL_SetEventFilter(_quitFilter, IntPtr.Zero);
    }

    /// <summary>Says whether a request to close is held for the game to answer, or let through to end it.</summary>
    /// <param name="isClose">Whether it is the window's close event; otherwise it is a quit event.</param>
    /// <param name="afterClose">Whether a close event of the window came just before.</param>
    /// <param name="isMac">Whether the game runs on macOS.</param>
    /// <returns><see langword="false"/> only for the macOS Quit command: a quit event on its own.</returns>
    internal static bool HoldsRequest(bool isClose, bool afterClose, bool isMac) => isClose || afterClose || !isMac;

    /// <summary>Tells whether the player has asked to close the window since the last time, and forgets it.</summary>
    /// <returns><see langword="true"/> if the Close button was pressed.</returns>
    public static bool TakeCloseRequest()
    {
        bool asked = _closeAsked;
        _closeAsked = false;
        _windowClosing = false;
        return asked;
    }

    /// <summary>
    /// The size of the desktop the window is on, less the window's own title bar and borders, so that a window
    /// of that client size fits the desktop without the task bar or menu bar. Falls back to the whole desktop
    /// size if SDL cannot say how big the borders are.
    /// </summary>
    /// <param name="window">The window's handle, from <c>Window.Handle</c>.</param>
    /// <returns>The width and height in pixels a window's client area can be at most.</returns>
    public static (int Width, int Height) DesktopClientSize(IntPtr window)
    {
        (int width, int height) = DesktopSize(window);
        if (SDL_GetWindowBordersSize(window, out int top, out int left, out int bottom, out int right) == 0
            && width != int.MaxValue)
        {
            return (width - left - right, height - top - bottom);
        }

        return (width, height);
    }

    /// <summary>Tells whether the player has maximized the window.</summary>
    /// <param name="window">The window's handle, from <c>Window.Handle</c>.</param>
    /// <returns><see langword="true"/> while the window is maximized.</returns>
    public static bool IsMaximized(IntPtr window)
    {
        const uint maximized = 0x80;
        return (SDL_GetWindowFlags(window) & maximized) != 0;
    }

    /// <summary>The window's SDL flags, for diagnostics.</summary>
    /// <param name="window">The window's handle, from <c>Window.Handle</c>.</param>
    /// <returns>The flags.</returns>
    public static uint Flags(IntPtr window) => SDL_GetWindowFlags(window);

    /// <summary>Tells whether the window is full screen, by the game's own request or the system's (such as macOS's).</summary>
    /// <param name="window">The window's handle, from <c>Window.Handle</c>.</param>
    /// <returns><see langword="true"/> while the window is full screen.</returns>
    public static bool IsFullScreen(IntPtr window)
    {
        const uint fullScreen = 0x1;
        return (SDL_GetWindowFlags(window) & fullScreen) != 0;
    }

    /// <summary>Brings a maximized window back to a normal one, which can then be given a size and a place.</summary>
    /// <param name="window">The window's handle, from <c>Window.Handle</c>.</param>
    public static void Restore(IntPtr window) => SDL_RestoreWindow(window);

    /// <summary>Puts a window in the middle of the desktop it is on.</summary>
    /// <param name="window">The window's handle, from <c>Window.Handle</c>.</param>
    public static void Center(IntPtr window)
    {
        const int centeredOnDisplay = 0x2FFF0000;
        int at = centeredOnDisplay | Math.Max(0, SDL_GetWindowDisplayIndex(window));
        SDL_SetWindowPosition(window, at, at);
    }

    /// <summary>
    /// Puts a window of a size in the middle of the part of its desktop that the task bar, menu bar and Dock leave free.
    /// </summary>
    /// <param name="window">The window's handle, from <c>Window.Handle</c>.</param>
    /// <param name="width">The window's client width.</param>
    /// <param name="height">The window's client height.</param>
    public static void CenterInUsableArea(IntPtr window, int width, int height)
    {
        if (SDL_GetDisplayUsableBounds(Math.Max(0, SDL_GetWindowDisplayIndex(window)), out SdlRect area) != 0)
        {
            Center(window);
            return;
        }

        // The position is the client area's, so the title bar needs room above it.
        int titleBar = SDL_GetWindowBordersSize(window, out int top, out _, out _, out _) == 0 ? top : 0;
        SDL_SetWindowPosition(window, area.X + Math.Max(0, (area.Width - width) / 2),
            area.Y + Math.Max(titleBar, (area.Height - height) / 2));
    }

    private static SubclassProc? _aspectLock;

    /// <summary>On Windows, whether the window's ratio is held while it is dragged; a free window, such as the town's, lets it go.</summary>
    public static bool AspectLocked { get; set; } = true;

    /// <summary>
    /// On Windows, keeps a window's client area at a width-to-height ratio while the player drags its edges or
    /// corners, by correcting the rectangle Windows is about to give it. Elsewhere it does nothing, and the
    /// game puts the ratio right when the drag ends.
    /// </summary>
    /// <param name="window">The window's handle, from <c>Window.Handle</c>.</param>
    /// <param name="ratioWidth">The width of the ratio.</param>
    /// <param name="ratioHeight">The height of the ratio.</param>
    public static void LockAspect(IntPtr window, int ratioWidth, int ratioHeight)
    {
        if (!OperatingSystem.IsWindows() || ratioWidth <= 0 || ratioHeight <= 0)
            return;

        // SDL's window handle is not the system's: ask SDL for the system's.
        var info = Marshal.AllocHGlobal(1024);
        try
        {
            for (int i = 0; i < 1024; i++)
                Marshal.WriteByte(info, i, 0);
            SDL_GetVersion(info);
            if (SDL_GetWindowWMInfo(window, info) == 0 || Marshal.ReadInt32(info, 4) != 1)
                return;

            IntPtr handle = Marshal.ReadIntPtr(info, 8);
            double ratio = (double)ratioWidth / ratioHeight;
            const uint sizing = 0x0214;
            _aspectLock = (hwnd, message, wParam, lParam, id, data) =>
            {
                if (message != sizing || !AspectLocked)
                    return DefSubclassProc(hwnd, message, wParam, lParam);

                // The edge being dragged: 1 left, 2 right, 3 top, 4 top left, 5 top right, 6 bottom, 7 bottom left, 8 bottom right.
                int edge = (int)wParam;
                var rect = Marshal.PtrToStructure<WinRect>(lParam);
                GetWindowRect(hwnd, out WinRect outer);
                GetClientRect(hwnd, out WinRect inner);
                int extraWidth = outer.Right - outer.Left - inner.Right;
                int extraHeight = outer.Bottom - outer.Top - inner.Bottom;
                int width = rect.Right - rect.Left - extraWidth;
                int height = rect.Bottom - rect.Top - extraHeight;
                if (edge is 3 or 6)
                {
                    // A top or bottom edge sets the height, and the width follows it to the right.
                    rect.Right = rect.Left + (int)Math.Round(height * ratio) + extraWidth;
                }
                else
                {
                    // The width leads, and the height follows, from the edge opposite the one being dragged.
                    int wanted = (int)Math.Round(width / ratio) + extraHeight;
                    if (edge is 4 or 5)
                        rect.Top = rect.Bottom - wanted;
                    else
                        rect.Bottom = rect.Top + wanted;
                }

                Marshal.StructureToPtr(rect, lParam, false);
                return (IntPtr)1;
            };
            SetWindowSubclass(handle, _aspectLock, UIntPtr.Zero, UIntPtr.Zero);
        }
        finally
        {
            Marshal.FreeHGlobal(info);
        }
    }

    /// <summary>Windows' window subclass procedure, which sees a window's messages before the window does.</summary>
    /// <param name="hwnd">The window.</param>
    /// <param name="message">The message.</param>
    /// <param name="wParam">The message's first value.</param>
    /// <param name="lParam">The message's second value.</param>
    /// <param name="id">The subclass's id.</param>
    /// <param name="data">The subclass's data.</param>
    /// <returns>The message's result.</returns>
    [UnmanagedFunctionPointer(CallingConvention.Winapi)]
    private delegate IntPtr SubclassProc(IntPtr hwnd, uint message, IntPtr wParam, IntPtr lParam, UIntPtr id, UIntPtr data);

    /// <summary>Windows' rectangle, by its edges.</summary>
    [StructLayout(LayoutKind.Sequential)]
    private struct WinRect
    {
        /// <summary>The left edge.</summary>
        public int Left;
        /// <summary>The top edge.</summary>
        public int Top;
        /// <summary>The right edge.</summary>
        public int Right;
        /// <summary>The bottom edge.</summary>
        public int Bottom;
    }

    /// <summary>Windows' call that puts a procedure in front of a window's messages.</summary>
    /// <param name="hwnd">The window.</param>
    /// <param name="proc">The procedure.</param>
    /// <param name="id">The subclass's id.</param>
    /// <param name="data">Data handed to the procedure.</param>
    /// <returns>Whether it worked.</returns>
    [DllImport("comctl32.dll")]
    private static extern bool SetWindowSubclass(IntPtr hwnd, SubclassProc proc, UIntPtr id, UIntPtr data);

    /// <summary>Windows' call that hands a message on to the window.</summary>
    /// <param name="hwnd">The window.</param>
    /// <param name="message">The message.</param>
    /// <param name="wParam">The message's first value.</param>
    /// <param name="lParam">The message's second value.</param>
    /// <returns>The message's result.</returns>
    [DllImport("comctl32.dll")]
    private static extern IntPtr DefSubclassProc(IntPtr hwnd, uint message, IntPtr wParam, IntPtr lParam);

    /// <summary>Windows' call for a window's outer edges.</summary>
    /// <param name="hwnd">The window.</param>
    /// <param name="rect">The window's edges on the screen, frame included.</param>
    /// <returns>Whether it worked.</returns>
    [DllImport("user32.dll")]
    private static extern bool GetWindowRect(IntPtr hwnd, out WinRect rect);

    /// <summary>Windows' call for a window's drawing area.</summary>
    /// <param name="hwnd">The window.</param>
    /// <param name="rect">The drawing area's edges, from its own top left corner.</param>
    /// <returns>Whether it worked.</returns>
    [DllImport("user32.dll")]
    private static extern bool GetClientRect(IntPtr hwnd, out WinRect rect);

    /// <summary>SDL's version.</summary>
    /// <param name="version">Where SDL writes its version.</param>
    [DllImport(Sdl, CallingConvention = CallingConvention.Cdecl)]
    private static extern void SDL_GetVersion(IntPtr version);

    /// <summary>SDL's information about the system's window behind an SDL window.</summary>
    /// <param name="window">The SDL window.</param>
    /// <param name="info">Where SDL writes it, with SDL's version filled in.</param>
    /// <returns>1 if it worked.</returns>
    [DllImport(Sdl, CallingConvention = CallingConvention.Cdecl)]
    private static extern int SDL_GetWindowWMInfo(IntPtr window, IntPtr info);

    // MonoGame ships SDL under a different file name on each system.
    /// <summary>Loads SDL by its name on this system.</summary>
    /// <param name="name">The library asked for.</param>
    /// <param name="assembly">The assembly asking.</param>
    /// <param name="path">Where to search.</param>
    /// <returns>The library, or zero to leave the search to .NET.</returns>
    private static IntPtr Resolve(string name, Assembly assembly, DllImportSearchPath? path)
    {
        if (name != Sdl)
            return IntPtr.Zero;

        string file = OperatingSystem.IsWindows() ? "SDL2.dll"
            : OperatingSystem.IsMacOS() ? "libSDL2-2.0.0.dylib"
            : "libSDL2-2.0.so.0";
        return NativeLibrary.TryLoad(file, assembly, path, out IntPtr library) ? library : IntPtr.Zero;
    }

    /// <summary>SDL's smallest window size.</summary>
    /// <param name="window">The SDL window.</param>
    /// <param name="minWidth">The least width in pixels.</param>
    /// <param name="minHeight">The least height in pixels.</param>
    [DllImport(Sdl, CallingConvention = CallingConvention.Cdecl)]
    private static extern void SDL_SetWindowMinimumSize(IntPtr window, int minWidth, int minHeight);

    /// <summary>SDL's event watch, called for each event as it happens.</summary>
    /// <param name="userdata">Data given with the watch.</param>
    /// <param name="sdlEvent">The event.</param>
    /// <returns>1 to keep the event.</returns>
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int SdlEventFilter(IntPtr userdata, IntPtr sdlEvent);

    /// <summary>SDL's call that adds an event watch.</summary>
    /// <param name="filter">The watch.</param>
    /// <param name="userdata">Data handed to it.</param>
    [DllImport(Sdl, CallingConvention = CallingConvention.Cdecl)]
    private static extern void SDL_AddEventWatch(SdlEventFilter filter, IntPtr userdata);

    /// <summary>SDL's call that sets the filter every event passes before it is queued.</summary>
    /// <param name="filter">The filter.</param>
    /// <param name="userdata">Data handed to it.</param>
    [DllImport(Sdl, CallingConvention = CallingConvention.Cdecl)]
    private static extern void SDL_SetEventFilter(SdlEventFilter filter, IntPtr userdata);

    /// <summary>SDL's largest window size.</summary>
    /// <param name="window">The SDL window.</param>
    /// <param name="maxWidth">The greatest width in pixels.</param>
    /// <param name="maxHeight">The greatest height in pixels.</param>
    [DllImport(Sdl, CallingConvention = CallingConvention.Cdecl)]
    private static extern void SDL_SetWindowMaximumSize(IntPtr window, int maxWidth, int maxHeight);

    /// <summary>SDL's call for the display a window is on.</summary>
    /// <param name="window">The SDL window.</param>
    /// <returns>The display's index, or a negative number on failure.</returns>
    [DllImport(Sdl, CallingConvention = CallingConvention.Cdecl)]
    private static extern int SDL_GetWindowDisplayIndex(IntPtr window);

    /// <summary>SDL's call for the usable part of a display.</summary>
    /// <param name="displayIndex">The display.</param>
    /// <param name="rect">The part of the display not taken by the task bar, menu bar or dock.</param>
    /// <returns>0 if it worked.</returns>
    [DllImport(Sdl, CallingConvention = CallingConvention.Cdecl)]
    private static extern int SDL_GetDisplayUsableBounds(int displayIndex, out SdlRect rect);

    /// <summary>SDL's call for a display's whole area.</summary>
    /// <param name="displayIndex">The display.</param>
    /// <param name="rect">The whole display.</param>
    /// <returns>0 if it worked.</returns>
    [DllImport(Sdl, CallingConvention = CallingConvention.Cdecl)]
    private static extern int SDL_GetDisplayBounds(int displayIndex, out SdlRect rect);

    /// <summary>SDL's rectangle.</summary>
    [StructLayout(LayoutKind.Sequential)]
    private readonly record struct SdlRect(int X, int Y, int Width, int Height);

    /// <summary>SDL's call that sets a window's client size.</summary>
    /// <param name="window">The SDL window.</param>
    /// <param name="width">The width in pixels.</param>
    /// <param name="height">The height in pixels.</param>
    [DllImport(Sdl, CallingConvention = CallingConvention.Cdecl)]
    private static extern void SDL_SetWindowSize(IntPtr window, int width, int height);

    /// <summary>SDL's call for a window's client size.</summary>
    /// <param name="window">The SDL window.</param>
    /// <param name="width">The width in pixels.</param>
    /// <param name="height">The height in pixels.</param>
    [DllImport(Sdl, CallingConvention = CallingConvention.Cdecl)]
    private static extern void SDL_GetWindowSize(IntPtr window, out int width, out int height);

    /// <summary>SDL's call for the size of a window's frame.</summary>
    /// <param name="window">The SDL window.</param>
    /// <param name="top">The top border, title bar included, in pixels.</param>
    /// <param name="left">The left border in pixels.</param>
    /// <param name="bottom">The bottom border in pixels.</param>
    /// <param name="right">The right border in pixels.</param>
    /// <returns>0 if it worked.</returns>
    [DllImport(Sdl, CallingConvention = CallingConvention.Cdecl)]
    private static extern int SDL_GetWindowBordersSize(IntPtr window, out int top, out int left, out int bottom, out int right);

    /// <summary>SDL's call for a window's state.</summary>
    /// <param name="window">The SDL window.</param>
    /// <returns>The flags, such as full screen and maximized.</returns>
    [DllImport(Sdl, CallingConvention = CallingConvention.Cdecl)]
    private static extern uint SDL_GetWindowFlags(IntPtr window);

    /// <summary>SDL's call that brings a maximized or minimized window back to normal.</summary>
    /// <param name="window">The SDL window.</param>
    [DllImport(Sdl, CallingConvention = CallingConvention.Cdecl)]
    private static extern void SDL_RestoreWindow(IntPtr window);

    /// <summary>SDL's call that moves a window.</summary>
    /// <param name="window">The SDL window.</param>
    /// <param name="x">The left edge in screen pixels.</param>
    /// <param name="y">The top edge in screen pixels.</param>
    [DllImport(Sdl, CallingConvention = CallingConvention.Cdecl)]
    private static extern void SDL_SetWindowPosition(IntPtr window, int x, int y);

    /// <summary>SDL's message box with an OK button.</summary>
    /// <param name="flags">Which icon to show.</param>
    /// <param name="title">The box's title.</param>
    /// <param name="message">The words in the box.</param>
    /// <param name="window">The window that owns it, or zero for none.</param>
    /// <returns>Zero if the box was shown.</returns>
    [DllImport(Sdl, CallingConvention = CallingConvention.Cdecl)]
    private static extern int SDL_ShowSimpleMessageBox(
        uint flags,
        [MarshalAs(UnmanagedType.LPUTF8Str)] string title,
        [MarshalAs(UnmanagedType.LPUTF8Str)] string message,
        IntPtr window);
}
