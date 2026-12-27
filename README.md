# Battle Reams CmdPause

CmdPause is an unofficial Windows launcher that adds tactical pause and other
options to supported installations of Battle Realms. This release supports
Steam Zen Edition build 27655118 and the GOG Legacy build recognized by the launcher.

## Install

Extract the release ZIP, run `BattleRealms-CmdPause.exe`, select your edition
and game folder, and launch the game. See [Readme.txt](Readme.txt) for the full
feature and installation guide.

## Build from source

On Windows, install Python 3 and extract an x86-capable llvm-mingw toolchain.
The build uses the 32-bit .NET Framework C# compiler included with Windows.
Run this from the repository root in PowerShell:

```powershell
python build.py --toolchain 'C:/tools/llvm-mingw/bin'
```

The launcher is written to `build/BattleRealms-CmdPause.exe`. Use `--csc`
to specify another compatible .NET Framework compiler. A game installation
is needed to run the mod. The build itself uses the files in this repository.

## Credits

The Legacy graphics compatibility technique in `launcher/LegacyGraphics.cs`
is based on [UCyborg’s Legacy Direct3D Resolution Hack](https://github.com/UCyborg/LegacyD3DResolutionHack),
which is published under the [MIT No Attribution license](https://github.com/UCyborg/LegacyD3DResolutionHack/blob/master/LICENSE.txt).

## License

CmdPause source is available under the [MIT License](LICENSE).
