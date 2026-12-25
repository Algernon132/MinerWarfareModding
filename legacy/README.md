# Miner Warfare Legacy • 2012 Class Pack

This branch's legacy directory targets the ModDB MW1.0.5 installer only. It uses the original 2012 game and content, with no Steam, ClickOnce, or external Mods folder. The upstream Steam project on main remains separate.

Launch MinerWarfare-Legacy-v5.exe on Windows with .NET Framework 4.x and the Microsoft XNA Framework 4.0 runtime installed. Each launch extracts a private run directory in %LOCALAPPDATA%\MinerWarfareLegacy, waits for the game to exit and removes that directory after a normal run. Legacy.log stays in the parent folder. Settings or files created in the temporary game directory will not persist. The --extract switch keeps a fresh run directory for troubleshooting without launching the game.

Choose Windowed, Fullscreen or Borderless windowed at launch, then Play. Display.txt remembers the selection under %LOCALAPPDATA%\MinerWarfareLegacy. Borderless uses the monitor bounds with the original game resolution. Reopen the launcher to change modes or use Open log. The log records launcher and game startup, display mode, screen changes, readiness, picker events, class assignments, drops and errors. Look for StartScreen or VictoryScreen with lobby=True. These are LobbyScreen subclasses with private fields on the base class.

Ready up in the regular lobby. Cycle with A/D or the left stick, confirm with Space or controller A, and return with Esc or B. Pick twice for a split input. For specialists, a weapon chest keeps the original roll 75% of the time. The other 25% splits evenly between the class variants in the same tier. Weapons.csv records the tuning in class, tier, template, name, projectiles, spread half-angle, recovery ticks, capacity, speed and tactic order. Host.cs contains the corresponding runtime values. Press jump again while airborne as Scout. The second jump resets vertical speed and preserves horizontal movement. Class gear draws over each player's original color. Gold pickups remain on the original branch. The legacy lobby has no Steam costume picker.

## Class Pack 5

Cycle left from Heavy or right from Cleric for Default. Default keeps regular stats and loot. The four specialist classes keep the 25% class drop chance and show their gear on the gold tally.

Heavy keeps armor, has 150 HP and deals 7 base damage with the pickaxe instead of 5. Bore Charge and Blast Hammer are primary impact launchers. Scout gets a 60 impulse air jump after the 120 impulse ground jump, with 300 active player updates between air jumps. Respawn resets the cooldown. Cleric regenerates 39 bonus HP per 300 active updates using a fractional accumulator. Dawn Pulse and Supernova fire evenly spaced 16- and 32-ray rings. These and the Sniper's Twin Sight and Split Lens use the piercing ammo flag and deal zero terrain damage. Exit Steam if desktop mapping duplicates mouse input.

Run guide.py with Python, ReportLab and DejaVu fonts to regenerate the PDF.

The match uses H1, S4, N2 and C2 at their preview offsets. The lobby keeps its high-resolution portraits. Plug in a DualSense over USB or pair it through Windows Bluetooth before launch. Cross confirms and jumps, Circle goes back, the left stick moves, the right stick aims, R2 fires and R1 uses explosives. The keyboard and mouse use right-click for explosives. Use one input path per pad. If a remapper creates a duplicate player, close it before launching. Look for “DualSense detected” in Legacy.log. Adaptive triggers, touchpad and motion controls are outside this input mapping.

For specialists, each tier-two weapon chest has a 1 in 12 chance of granting the class explosive, 1 in 12 for each of the other two class weapons and 75% for the regular loot pool. Explosives replace the belt item. Damage falls off with distance and can hit the thrower.

| Class | Item | Count | Effect |
| --- | --- | --- | --- |
| Heavy | Seam Splitter | 3 | 9-tile radius, up to 70 block damage and 35 player damage |
| Scout | Throwing Knives | 6 | Straight flight, sticks after a short arming delay, 3-tile radius and 32 damage |
| Sniper | Sticky Bomb | 1 | Throw, then press again to detonate even in flight. Replacing the belt item cancels the charge. 7-tile radius and 155 damage |
| Cleric | Holy Hand Grenade | 2 | 72-tick fuse, 6-tile radius, 136 player damage and 68 terrain damage |

## Rebuild

Use the 32-bit SDL2.dll from pygame-2.6.1-cp311-cp311-win32.whl (pygame/SDL2.dll, SDL 2.28.4, SHA256 ad50411d1ef8ac77e1679419dd105fcf91a3f2916144be46308b25008bf00bc6). SDL is distributed under the zlib license at https://www.libsdl.org/license.php. The wheel can be opened as a ZIP. Do not ship PadFixture.c or its test library.


Work in an empty scratch directory. Use the legacy sources only. Supply your own installer, Python 3, a .NET Framework C# compiler and Mono.Cecil 0.11.5 net40. Do not commit extracted game files.

1. Open the self-extracting installer as a ZIP. Copy the files beneath Application Files/Miner Warfare_1_0_0_2 into payload, preserving the Content hierarchy and removing the .deploy suffix. Skip ClickOnce metadata.
2. Run these commands with the compiler and Python on PATH and Mono.Cecil.dll beside the sources. Patch.exe only accepts the original game hash and rewrites the scratch copy.

```bat
csc /target:library /out:LegacyClasses.dll /reference:"payload\Miner Warfare.exe" Classes.cs Host.cs Pads.cs Display.cs /r:System.Drawing.dll /r:System.Windows.Forms.dll
csc /out:Patch.exe /reference:LegacyClasses.dll /reference:Mono.Cecil.dll Patch.cs
Patch.exe payload
copy LegacyClasses.dll payload\
copy art\class*.png payload\
copy sprite-options\H1.png payload\
copy sprite-options\S4.png payload\
copy sprite-options\N2.png payload\
copy sprite-options\C2.png payload\
copy SDL2.dll payload\
python knife.py payload
python pack.py payload
csc /platform:x86 /target:winexe /win32icon:payload\Game.ico /resource:game.gz,game.gz /out:MinerWarfare-Legacy-v5.exe Launch.cs Display.cs /r:System.Drawing.dll /r:System.Windows.Forms.dll
```

Compile Test.cs separately as Miner Warfare.exe in a test directory with a reference to LegacyClasses.dll and that DLL alongside it. It uses simulated lobby, player, and graphics types. Real XNA rendering, audio and input require testing on Windows.
