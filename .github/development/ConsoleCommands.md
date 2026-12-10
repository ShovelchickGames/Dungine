# Console commands

## Windows

```
cls && echo "CLEANING..." && dotnet clean && cls && echo "BUILDING..." && dotnet build && cls && echo "TESTING..." && dotnet test && cls && echo "PUBLISHING..." && dotnet publish Dungine.csproj -c Release -r win-x64 --self-contained
```

## MacOS

Execute this from `src/`

```text
clear && 
rm -rf bin/Release/net11.0/osx-arm64/publish/ &&
clear &&
echo "CLEANING..." &&
dotnet clean &&
clear &&
echo "BUILDING..." &&
dotnet build &&
clear &&
echo "TESTING..." &&
dotnet test &&
clear &&
echo "PUBLISHING..." &&
dotnet publish Dungine.csproj -c Release -r osx-arm64 --self-contained &&
clear &&
./bin/Release/net11.0/osx-arm64/publish/Dungine
```

## Depreciated

### MacOS remove and publish

Execute this from `src/`

```text
clear && 
rm -rf bin/Release/net11.0/osx-arm64/publish/ &&
clear &&
echo "CLEANING..." &&
dotnet clean &&
clear &&
echo "BUILDING..." &&
dotnet build &&
clear &&
echo "TESTING..." &&
dotnet test &&
clear &&
echo "PUBLISHING..." &&
dotnet publish Dungine.csproj -c Release -r osx-arm64 --self-contained
```

### MacOS remove, publish, and run

Run this from `src/`

```text
clear && 
rm -rf bin/Release/net11.0/osx-arm64/publish/ &&
clear &&
echo "CLEANING..." &&
dotnet clean &&
clear &&
echo "BUILDING..." &&
dotnet build &&
clear &&
echo "TESTING..." &&
dotnet test &&
clear &&
echo "PUBLISHING..." &&
dotnet publish Dungine.csproj -c Release -r osx-arm64 --self-contained &&
clear &&
./bin/Release/net11.0/osx-arm64/publish/Dungine
```

### Enable modes and play

Execute this from `publish`

```text
clear && cd AppData && touch debug.mode && touch design.mode && cd .. && ./Dungine
```

### Play

Execute this from `src/`

```text
clear && cd - && cd - && ./bin/Release/net11.0/osx-arm64/publish/Dungine
```
