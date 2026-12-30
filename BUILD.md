# Building Mercator Family 0.1.5.6 Beta

Use Windows with PowerShell 7.2 or later and .NET Framework 4.8. Build into a fresh output folder. The script reads the game and BepInEx files in place and writes only to the output directory.

1. Use a licensed installation of Nuclear Option Cold Front, Steam build 27525286 or 27560655, with BepInEx 5.4.23.6 x64. Install Blueprinter 2.2.1 or 2.2.2 to play.
2. Extract Microsoft.Net.Compilers.Toolset 4.8.0 from NuGet. Use its `tasks/net472` folder. The build checks the compiler, game assembly, BepInEx and Harmony against the tested hashes.
3. From the source root, set NUCLEAR_OPTION_DIR to the game directory and ROSLYN_DIR to the compiler directory and run the command.

```powershell
./Build.ps1 -GameDir $env:NUCLEAR_OPTION_DIR -CompilerDir $env:ROSLYN_DIR
```

The build writes `out/MercatorVTOL.dll` and `out/Mercator-Family.zip`. Use `-OutputDir` to select a fresh directory for each rebuild. Compare both SHA-256 values against the ones for the release. The ZIP contains the plugin under `BepInEx/plugins/MercatorVTOL/`, a player README and mod metadata. Follow the README to install. The build never launches the game. ZIP entries have a reproducible timestamp derived from the version in two-second steps. This prevents BepInEx from recycling a previous version label when an installer preserves the file time. Use a new version for every published binary.

## Inspect the distribution

After the build, run the following from the source root, setting the ZIP path to the package under review. Leave the work folder in place. The check compares the complete ZIP and DLL with the rebuild, then reads the managed resources directly from the archive.

```powershell
./Inspect-Package.ps1 -Zip ./out/Mercator-Family.zip -RebuildDir ./out | ConvertTo-Json -Depth 6
```

The expected resources are documented in [Asset provenance](ASSET_PROVENANCE.md). See [asset-inventory.json](asset-inventory.json) for reference hashes.

## Source layout

* `src/MercatorVtol` contains the five variants, flight controls, menu and procedural parts.
* `src/Receiver` contains the adapted hose and receiver code. `tools/BakeFinish.cs` generates the embedded receiver, hose and boom finishes during the build. Inspect-Package verifies the eleven colour, normal and packed mask sets.
* `tools/BakePropfan.cs` synthesizes the engine audio into `work/Propfan.pcm` during the build.
* `src/Shared/NativeMeshCopy.cs` reads native meshes in memory during play.
* `paint` includes the AC-75 bay textures and LowerMounts.bin for the two retractable mounts. It also contains the four original AC-75 texture inputs. Their procedural generator is supplied as `tools/finish.py` for reference. Regeneration requires Python, NumPy, Pillow and the locally installed Bahnschrift font. The normal build uses the committed PNGs to avoid variations between font renderers.

When porting to another game version, check the aircraft definitions, the native controls and the Mission Editor save format against that version before updating any pinned hashes. See `TESTING.md` for gameplay checks.

* paint/Madgms35.json supplies the author’s seven 35 mm elevation parts. It is embedded as AC75.Madgms35. The game assets are resolved at runtime.

* SkyPaint.png, SkyNormal.png, SkyMask.png and SkyWeather.png are baked inputs in paint/. To regenerate after an art change, run python tools/sky_finish.py with NumPy, Pillow, SciPy and the Bahnschrift font available. Colour uses sRGB. Normal and packed material data use linear sampling.
* paint/Sky20.bin contains the bearing, housing, mantlet and rotor of the Jp.T Sky Sentry. The build embeds these four geometry groups directly. No Courier add-on is required.
