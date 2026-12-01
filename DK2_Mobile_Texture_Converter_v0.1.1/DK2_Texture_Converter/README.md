# DK2 Mobile Texture Converter

Unofficial Windows batch texture converter for Door Kickers 2 mobile modding. English UI and documentation. Source preview v0.1.1. Not affiliated with KillHouse Games.

## v0.1.1 — UI layout fix

- Conversion settings now uses an automatically sized section and rows with minimum heights, instead of an 86-pixel fixed-height section that could clip the output folder and overwrite controls.
- The output folder field expands horizontally while the Browse button and Overwrite checkbox reserve their preferred widths.
- Conversion logic is unchanged from v0.1. Windows GUI rendering and DPI behavior have not been tested for this patch in the Linux build environment.
- If upgrading an existing copy, replace `src/Main.cs`, then run `Build.cmd` before `Launch.cmd` (Launch reuses an existing EXE). Existing third-party tools can be kept.

## Quick start

1. Extract this ZIP to a writable local folder. Windows 10/11 with .NET Framework 4.8 is the intended environment.
2. Download the Windows build of Arm's ASTC Encoder from https://github.com/ARM-software/astc-encoder/releases . Extract the executable appropriate for your CPU (AVX2 for supported CPUs, SSE2 for older x64 CPUs, NEON for supported ARM64 CPUs). Place it in `tools/` or select the executable in the GUI. Keep any required accompanying files from the official archive.
3. For PC DDS input (e.g. DXT1/BC1, DXT5/BC3, BC5, BC7), download the Windows `texconv.exe` from https://github.com/microsoft/DirectXTex/releases and place it in `tools/` or select it in the GUI. Use a release appropriate for your CPU. TGA full-mip generation also requires texconv.
4. Double-click `Launch.cmd`. It builds the application on the first run with the C# compiler provided by Windows .NET Framework and then starts it. No Visual Studio or NuGet dependency is required for this route, provided the compiler is installed. You can run `Build.cmd` separately to rebuild after editing the source.
5. (Strongly recommended) In **Game DDS (optional)** select a known original mobile ASTC 8x8 UNORM DDS extracted from your own copy of the game. The converter checks the header, format and exact byte count and uses that header as a template, updating size-dependent fields.
6. Choose **Add files...** to select multiple files, or **Add folder...** to recursively queue a directory. Drag-and-drop is supported. Folder input preserves relative paths below the selected folder. Individually selected files are written directly to the output folder.
7. Choose **Encode to DDS**, quality, mipmap mode, thread count (0 = automatic), and an output folder outside your source tree. Click **Start batch**. Review the per-file status and log.
8. To reverse a mobile DDS, choose **Decode to PNG** and run a batch. Only the top mip level is exported.

The ZIP does not include the third-party executables or a prebuilt Windows EXE. They must be obtained separately. Only select executable files you trust. The GUI does not download or execute anything automatically except the explicitly selected tools when a batch starts.

## Features and defaults

- Encode PNG, TGA, BMP, JPG/JPEG, ordinary PC DDS (via texconv), and mobile ASTC 8x8 UNORM DDS (decode/re-encode; lossy).
- Decode tightly packed ASTC 8x8 UNORM DDS to PNG.
- Output: DX10-style 148-byte DDS container, ASTC 8x8 linear LDR, extension format ID 162 (historical ASTC DDS enumeration). Quality: Medium by default; adjustable from Fastest to Exhaustive.
- Mipmap modes: **Preserve source count** (default: DDS source mip count; other files get one mip), **Base level only**, **Full mip chain** (down to 1x1). Existing DDS mip *images* are regenerated from the top level, not preserved. Generic bicubic filtering is used, not specialized normal-map or alpha-coverage filtering. For UI textures, base-only often makes sense; use the actual source/game requirements.
- Thread limit is passed to astcenc (`-j`); it does not limit texconv, RAM, or GPU usage.
- Sequential jobs, individual error reporting, progress by file, cancellation of the current external tool, saved log, recursive folder input, duplicate output detection and optional overwriting. Input paths in the queue are protected against direct overwrite. Write staging reduces incomplete output on errors. Existing output is not replaced by default.
- No APK edits, no mod installation, no game files included.

## Container assumptions and validation

The previously examined 168 x 104 texture `1911_ui.dds` had a 148-byte DDS/DX10 header and 4,368 bytes of ASTC payload (21 x 13 blocks, 16 bytes/block), for a 4,516-byte total. The original binary was not available during this build. The generic header uses historical ASTC DXGI-style ID 162 (`ASTC_8X8_UNORM`), resource dimension TEXTURE2D, one array slice, and tightly packed mip levels. This ID is not a standard modern Direct3D format. A template is recommended because the game's exact flags, header conventions and mip requirements could differ. Only format 162 is accepted as ASTC input/template; other ASTC variants are rejected. A correct file size does not prove the encoded blocks are semantically correct or that the game accepts them.

The ASTC tool output is checked for magic, block dimensions, image dimensions, depth, and exact length before its 16-byte header is stripped. Output DDS length is checked again for the complete mip chain. Ordinary PC DDS files are delegated to texconv for decoding. Cubemaps, arrays, volume textures, unsupported PC formats, custom mip chains, sRGB ASTC and other block sizes are out of scope. No gamma conversion is intentionally applied by the wrapper; the source image decoder can have its own color handling. JPEG is inherently lossy. Re-encoding previously compressed textures can introduce further quality loss.

For a real compatibility test, convert a copy of one original texture, decode the resulting DDS back to PNG, compare its dimensions and appearance, and test the result in the game using a supported mod-loading workflow. Do not replace your only copy of any original asset.

## Build and test

- `Launch.cmd`: build if needed and launch.
- `Build.cmd`: rebuild the WinForms executable with the Windows .NET Framework compiler.
- `Test.cmd`: build and execute the included container self-test. Results are written to `self-test.txt`. Tests cover known 1911 dimensions/length, odd sizes, mip flags, extraction and payload checks; they use synthetic bytes, not real compressed image content.
- Alternatively, open `DK2TextureConverter.csproj` in Visual Studio with .NET 8 Windows Desktop development or use `dotnet build` on Windows with the .NET 8 SDK. The project has no NuGet package dependencies. When running this alternative output, browse to the external tools if they are not next to the built executable.

**Verification status:** Created in a Linux environment without Windows/.NET compiler, astcenc, texconv, or the original game DDS. The C# build, actual GUI and image conversion were not run here. The layout/codec source and scripts are supplied for local testing. Independent byte-layout arithmetic checks are included in `verify_layout.py` and were run during packaging. This is an unverified source preview, not a certified game-compatible release.

## External references

- Arm ASTC Encoder (Apache-2.0): https://github.com/ARM-software/astc-encoder
- DirectXTex (MIT): https://github.com/microsoft/DirectXTex
- texconv CLI documentation: https://github.com/microsoft/DirectXTex/wiki/texconv
- Historical ASTC format numbering (file magic source): https://cgit.freebsd.org/src/commit/?h=releng%2F13.0&id=ba49e6371b088bc2fe0fa286104eaa6eba8074d1

Third-party programs are not distributed in this archive and remain subject to their respective licenses. The wrapper source is MIT-licensed (see LICENSE).
