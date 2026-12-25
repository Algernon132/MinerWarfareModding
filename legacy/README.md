# Miner Warfare Legacy • 2012 Class Pack

This branch's legacy directory targets the ModDB MW1.0.5 installer only. It uses the original 2012 game and content, with no Steam, ClickOnce, or external Mods folder. The upstream Steam project on main remains separate.

Launch MinerWarfare-Legacy-v3.exe on Windows with .NET Framework 4.x and the Microsoft XNA Framework 4.0 runtime installed. Each launch extracts a private run directory in %LOCALAPPDATA%\MinerWarfareLegacy, waits for the game to exit and removes that directory after a normal run. Legacy.log stays in the parent folder. Settings or files created in the temporary game directory will not persist. The --extract switch keeps a fresh run directory for troubleshooting without launching the game.

Choose Windowed, Fullscreen or Borderless windowed at launch, then Play. Display.txt remembers the selection under %LOCALAPPDATA%\MinerWarfareLegacy. Borderless uses the monitor bounds with the original game resolution. Reopen the launcher to change modes or use Open log. The log records launcher and game startup, display mode, screen changes, readiness, picker events, class assignments, drops and errors. Look for StartScreen or VictoryScreen with lobby=True. These are LobbyScreen subclasses with private fields on the base class.

Ready up in the regular lobby. Cycle with A/D or the left stick, confirm with Space or controller A, and return with Esc or B. Pick twice for a split input. A weapon chest keeps the original roll 75% of the time. The other 25% splits evenly between the two class variants in the same tier. Weapons.csv records the tuning in class, tier, template, name, projectiles, spread half-angle, recovery ticks, capacity, speed and tactic order. Host.cs contains the corresponding runtime values. Press jump again while airborne as Scout. The second jump resets vertical speed and preserves horizontal movement. Class gear draws over each player's original color. Gold pickups remain on the original branch. The legacy lobby has no Steam costume picker.

## Rebuild

Work in an empty scratch directory. Use the legacy sources only. Supply your own installer, Python 3, a .NET Framework C# compiler and Mono.Cecil 0.11.5 net40. Do not commit extracted game files.

1. Open the self-extracting installer as a ZIP. Copy the files beneath Application Files/Miner Warfare_1_0_0_2 into payload, preserving the Content hierarchy and removing the .deploy suffix. Skip ClickOnce metadata.
2. Run these commands with the compiler and Python on PATH and Mono.Cecil.dll beside the sources. Patch.exe only accepts the original game hash and rewrites the scratch copy.

```bat
csc /target:library /out:LegacyClasses.dll /reference:"payload\Miner Warfare.exe" Classes.cs Host.cs Display.cs /r:System.Drawing.dll /r:System.Windows.Forms.dll
csc /out:Patch.exe /reference:LegacyClasses.dll /reference:Mono.Cecil.dll Patch.cs
Patch.exe payload
copy LegacyClasses.dll payload\
copy art\class*.png payload\
python pack.py payload
csc /platform:x86 /target:winexe /win32icon:payload\Game.ico /resource:game.gz,game.gz /out:MinerWarfare-Legacy-v3.exe Launch.cs Display.cs /r:System.Drawing.dll /r:System.Windows.Forms.dll
```

Compile Test.cs separately as Miner Warfare.exe in a test directory with a reference to LegacyClasses.dll and that DLL alongside it. It uses simulated lobby, player, and graphics types. Real XNA rendering, audio and input require testing on Windows.
