# Miner Warfare Class Pack v2

Close the game. In Windows, right-click the trusted ZIP, open Properties, select Unblock if shown and apply before extraction. Merge Mods into the game folder and replace the two same-named DLLs. Remove the old Example.dll and duplicate class plugins. Keep your existing MinerWarfare.Modded.exe. If MinerMods.log shows 0x80131515, unblock the two individual DLLs through Properties.

Launch the modded EXE. Look for CLASSES ON in the normal lobby. Pick costumes, split controls and vote on the arena as usual. When all joined inputs are ready, the class screen opens automatically. Function keys stay with the game.

| Action | Keyboard | Controller |
|---|---|---|
| Cycle | A or D | Left stick or D-pad left/right |
| Confirm | Space | A |
| Return to lobby and clear readiness | Esc | B or Back |

Shared inputs choose the first miner and then the second (slots 1 and 5, 2 and 6, etc.). Everyone can pick the same class. The usual countdown starts after all choices lock. Choices persist for the session. The lobby retains costumes and arena votes.

| Class | Passive | Weapon pair |
|---|---|---|
| Heavy | Slower movement and lower jumps. Recover a quarter of nonlethal net damage per update, rounded down. | Iron Rain and Quarry Breaker |
| Scout | 50% greater acceleration and higher jumps | Quickstep and Dust Devil |
| Sniper | Slightly increased acceleration and jump impulse | Longshot and Twin Sight |
| Cleric | Six additional HP per 60 active updates up to 100 | Sunbeam and Chapel Bell |

Non-gold crate pickups roll equally between the collecting player's two variants. Gold and starting picks stay unchanged. The game still controls which crates spawn. Variants use stock art, ammo and sound. Remove ClassArmory.dll to use standard drops or both DLLs to disable the pack.

If the picker fails, check MinerMods.log for Class selection opened, Classes confirmed or Class screen error. The plugin attempts to release input and resume the standard lobby on error. Test the first match, rematch and shared controls in Windows. Automated tests use stand-ins for XNA and the game.

## Developer build

Run Install.cmd to prepare build/MinerMods.dll and the patched game. From the repository in Command Prompt, adjust GAME to the local patched EXE.

```bat
set "GAME=C:\Program Files (x86)\Steam\steamapps\common\MinerWarfare\MinerWarfare.Modded.exe"
set "CSC=%SystemRoot%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not exist ClassPack\Mods mkdir ClassPack\Mods
"%CSC%" /target:library /reference:build\MinerMods.dll /reference:"%GAME%" /out:ClassPack\Mods\MinerClasses.dll MinerClasses.cs
"%CSC%" /target:library /reference:build\MinerMods.dll /out:ClassPack\Mods\ClassArmory.dll ClassArmory.cs
```

For a headless check, compile PickerTest.cs as Miner Warfare.exe in a separate test folder with a reference to MinerMods.dll. Place the runtime DLL beside the test executable and the two plugins under Mods there. Never put the fixture executable in the actual game directory.
