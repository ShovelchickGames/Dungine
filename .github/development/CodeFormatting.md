# Code formatting

## `if...` blocks

### Always use brackets

Example:

```csharp
if (_nativeFullScreen)
{
    _fullScreen = false;
    _nativeFullScreen = false;
    _playWindowSize = Window.ClientBounds.Size;
}
else
{
    ToggleFullScreen();
}
```

### There is always a blank line before a block

Example:

```csharp
bool wasFullScreen = _fullScreen;

if (_fullScreen)
{
    ToggleFullScreen();
   _beforeOwnWindow = (Window.ClientBounds.Size, wasFullScreen);
}
```

## `return` statements

### There is always a blank like before a the statement

Example:

```csharp
_playWindowSize = size;

return size;
```

## Operator alignment

### Operators should be aligned when in a block

Example:

```csharp
_data     = new GameData(AppDataFolder.Locate());
_settings = _data.Load<GameSettings>("Game/Game.json").Validate("Game/Game.json");
_input    = _data.Load<InputSettings>("Game/Input.json");
_graphics = new GraphicsDeviceManager(this)
```

## Variable declarations

### There is a blank line between variable declarations and other code

Example:

```csharp
_graphics.PreferredBackBufferWidth  = size.X;
_graphics.PreferredBackBufferHeight = size.Y;

_graphics.ApplyChanges();
WindowLimits.CenterInUsableArea(Window.Handle, size.X, size.Y);
```
