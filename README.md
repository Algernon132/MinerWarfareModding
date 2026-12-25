# Miner Warfare modding framework

Experimental Windows loader for the Steam XNA 4 build. The patcher reads your local executable and produces a separate x86 executable. No game files are distributed. The original Steam launch path stays intact.

## Play

1. Close the game. Download [the source ZIP](https://github.com/Algernon132/MinerWarfareModding/archive/refs/heads/main.zip) and extract it to a writable folder outside the game directory.
2. Open Steam → Miner Warfare → Manage → Browse local files. Drag **Miner Warfare.exe** from Explorer onto **Install.cmd** in the extracted folder.
3. Look for “Sample mod tests passed” and “Verified five hooks”. Keep Steam running and launch **Miner Warfare.Modded.exe** from the game folder. Check **MinerMods.log** for “MinerMods starting”.
4. For the optional demo, close the game, move **Example.dll.disabled** from the game folder into **Mods** and rename it **Example.dll**. Enable file extensions in Explorer. Relaunch the modded game and start a match. Player index 0 gets stronger horizontal acceleration and jumps. First-tier crates can roll a three-shot Flintlock variant named Scatterlock. Look for both messages in the log. The weapon uses existing art and does not add a lobby button.

Requires a working game installation, write access to its directory, Windows PowerShell 5.1, the .NET Framework 4.x compiler and internet access to NuGet. The installer downloads [Mono.Cecil 0.11.5](https://www.nuget.org/packages/Mono.Cecil/0.11.5) into build, verifies its SHA-256 and compiles locally. Cecil is only needed for patching. Keep build/Mods reserved for the sample tests.

Only load trusted DLLs. Mods run with your account's permissions. To disable a mod, move its DLL out of Mods and restart. For vanilla play use Steam normally. To uninstall, remove Miner Warfare.Modded.exe, MinerMods.dll, MinerMods.log and the example files. Preserve any other mods you want to keep. Reinstalling rebuilds the modded executable and runtime. Rebuild enabled example mods by replacing their DLL with build/Mods/Example.dll.

## Write a plugin

Copy Example.cs to a new file in the extracted source directory. Give your public Mod subclass a unique name and a public parameterless constructor. After installation, compile from Command Prompt in that directory and copy the output DLL into the game's Mods folder.

```bat
"%SystemRoot%\Microsoft.NET\Framework\v4.0.30319\csc.exe" /target:library /r:build\MinerMods.dll /out:MyMod.dll MyMod.cs
```

DLLs load in filename order. Start runs at the end of the game constructor before content initialization. Callback exceptions log and disable the offending instance for the session. Changes already made to game objects can persist.

| Override | When to use it |
| --- | --- |
| Start(game) | Set up state before XNA starts running |
| PlayerCreated(player) | Assign a class by zero-based index at the end of the four-argument Player constructor |
| CratePool(tier, weapons) | Adjust the selected list before the random roll, with tiers 0 through 3 |
| AfterUpdate(game, time) | Observe completed simulation updates |
| AfterDraw(game, time) | Observe completed draws before presentation |

Use Fields.Get and Fields.Set with exact field names and CLR types. For players, player_acc_x and player_jump_impulse are floats with constructor defaults 3 and 120. WeaponData is a struct. Fields.Variant boxes a copy of a named static template. Set its fields before adding it to the list. Use unique names and check for duplicates on each roll. The game uses the name to find a stable index in allWeapons for pickup. The host appends missing names and leaves existing entries alone. Avoid changing existing names or reordering the master list. Empty tiers can be skipped by the game before this hook runs. The example shows stat variants only. Custom projectile behavior and class selection menus need additional work.

## Timing and verification

Stock IsFixedTimeStep stays enabled. Compare AfterUpdate and AfterDraw counts against a Stopwatch in a plugin to measure pacing. For a future uncapped renderer, preserve simulation cadence, audit draw-side state changes, and interpolate transforms between simulation snapshots. Turning off fixed updates alone risks speeding up frame-based movement and cooldowns.

Patch.cs accepts only the original executable with SHA-256
`3d530d905a480ddb2a9e716d71a5ff0d0cee3022b7f6e7cf27fef5d1a682e97d`.
For a new release, inspect the target methods, branch destinations and pool local before updating the allowlist.

Tested under Mono against the supplied executable for rewriting and hook inspection. Test.cs exercises the actual plugin loader with stand-in game types. Windows installation, Steam startup, live crate pickups, match restarts and controller behavior still need in-game testing.
