# Compiling EarTrumpet Next

## Requirements
* Windows 10 version 2004 or later, or Windows 11
* [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
* [Git for Windows](https://git-scm.com/download/win)
* Optional: [Visual Studio 2022](https://visualstudio.microsoft.com/vs/community/) (or newer) with the
  `.NET desktop development` workload

## Step-by-step
1. Clone the repository, with its history (the version is computed from it by GitVersion):
   `git clone https://github.com/OLD-THE-CAT/EarTrumpetNext.git`
2. Build and publish it for your platform (`x64`, `arm64` or `x86`):
   ```powershell
   dotnet publish EarTrumpet\EarTrumpet.csproj /p:PublishProfile=x64 /p:Platform=x64
   ```
3. Run `.artifacts\base\x64\EarTrumpet.exe`.

For development, open `EarTrumpet.sln` in Visual Studio and build the `EarTrumpet` project (or run
`dotnet build EarTrumpet\EarTrumpet.csproj -c Release -p:Platform=x64`, which builds into `Build\`).

`EarTrumpet.Package` and `Packaging\` are the original EarTrumpet's Microsoft Store and Chocolatey packaging; EarTrumpet
Next doesn't use them.

## Screenshots
The welcome window gallery (`EarTrumpet\Assets\Welcome\<en|ru>\<1-6>.jpg`, also shown in the README) is made of
screenshots of made-up devices and apps. Two environment variables help to take new ones:
* `EARTRUMPET_DEMO=1` shows demo devices and apps (`EarTrumpet\DataModel\Audio\Demo\DemoAudio.cs`) instead of the real
  ones. Nothing is changed in Windows: their volumes only live in the app.
* `EARTRUMPET_LANGUAGE=ru` or `en` picks the language regardless of Settings > Appearance > Language.

```powershell
$env:EARTRUMPET_DEMO = '1'; $env:EARTRUMPET_LANGUAGE = 'en'; .\.artifacts\base\x64\EarTrumpet.exe
```

## Releases
Releases are built by [.github/workflows/build.yml](.github/workflows/build.yml): pushing a tag like `v3.0.0` publishes
the x64 and ARM64 zips as a GitHub release, with that version's section of [CHANGELOG.md](CHANGELOG.md) as the notes.
