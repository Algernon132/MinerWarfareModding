# Miner Warfare class pack

Extract the Mods directory beside MinerWarfare.Modded.exe, merging with any existing Mods directory. Move the old Example.dll outside Mods so it cannot override movement. Keep the vanilla game files and start the modded EXE with Steam running.

Look for CLASSES LOADED   8 WEAPONS READY on the title or lobby screen. F1 through F8 cycle classes for slots 1 through 8 before a match. Choices last until you close the game. Slots 5 through 8 are second players on shared controllers. The default order repeats after slot four. Costumes and the starting pickaxe stay unchanged.

| Class | Passive | Equal-chance weapon drops |
|---|---|---|
| Heavy | Slower acceleration and lower jump. Recovers a quarter of nonlethal net HP loss per update, rounded down. | Iron Rain fires five shots rapidly. Quarry Breaker fires a slower 15-pellet blast. |
| Scout | 50% more acceleration and a stronger jump. | Quickstep fires fast pairs. Dust Devil fires a wide six-shot fan. |
| Sniper | Slightly stronger jump and acceleration. | Longshot fires one precise Gauss round. Twin Sight fires two tightly grouped rounds. |
| Cleric | Regenerates six extra HP every 60 active updates, capped at 100. | Sunbeam fires two photon shots. Chapel Bell fires four glass rounds. |

All non-gold weapon pickups roll from the collecting player's pair, regardless of tier. Vanilla crate settings still control which crates can spawn. Custom weapons reuse stock graphics, ammo and audio. They do not appear as separate lobby toggles. Gold stays gold.

If the banner is missing, check MinerMods.log for both plugin names, ClassArmory ready and menu errors. Remove ClassArmory.dll for vanilla drops with classes. Remove both DLLs to disable the pack. Restart after changing files.

## Build from source

After Install.cmd prepares build/MinerMods.dll, run from the repository root in Command Prompt.

```bat
if not exist ClassPack\Mods mkdir ClassPack\Mods
for %i in (MinerClasses ClassArmory) do "%SystemRoot%\Microsoft.NET\Framework\v4.0.30319\csc.exe" /target:library /reference:build\MinerMods.dll /out:ClassPack\Mods\%i.dll %i.cs
```

The two plugins share slot choices through AppDomain data. ClassArmory wraps the existing Farseer collision delegate and briefly substitutes a boxed WeaponData value during the synchronous pickup. It restores the original catalog entry in a finally block. Avoid combining with other mods that replace the same handler.

## Windows download blocking

If MinerMods.log shows FileLoadException 0x80131515 for the two downloaded mod DLLs, Windows has likely attached Internet-zone metadata. For the two DLLs from this class pack that you trust, open Properties in Explorer, select Unblock under General, and apply. Alternatively, run PowerShell with the exact paths to ClassArmory.dll and MinerClasses.dll and use Unblock-File on those two files. Restart the modded executable. Keep the .NET remote assembly loading restriction enabled globally. Do not unblock DLLs from untrusted sources.
