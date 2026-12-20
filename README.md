<h1><img src="readme-assets/logo.png" height="32"> LuauThingy</h1>

Native Luau Bindings for .NET

## Features

- **NativeAOT Compatible**. This library supports trimming and NativeAOT.
- **Static Linking**. Static Linking with NativeAOT can be enabled by putting `<LuauThingyStaticLinked>true</LuauThingyStaticLinked>` to your .csproj. (luau-analyze static linking not yet supported)
- **Safe**. All calls are protected through a small C++ bridge. Making sure Luau error doesn't crash the C# process.
- (optional) **Luau Analysis** is available.

## Platform Support

|Platform|Supported|Tested|
|--|--|--|
|Windows x64|✅|✅|
|Windows ARM|✅|✅|
|macOS x64|✅|✅|
|macOS ARM (Apple Silicon)|✅|✅|
|Linux x64|✅|✅|
|Linux ARM|✅|✅|
|Android x64|✅|-|
|Android ARM|✅|-|
|iOS|⏳|-|

<small>✅ - Supported ⏳ - Planned</small>