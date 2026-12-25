# Miner Warfare Legacy • 2012 Class Pack

This branch's legacy directory targets the ModDB MW1.0.5 installer only. It uses the original 2012 game and content, with no Steam, ClickOnce, or external Mods folder. The upstream Steam project on main remains separate.

Launch MinerWarfare-Legacy-v9.exe on Windows with .NET Framework 4.x and the Microsoft XNA Framework 4.0 runtime installed. Each launch extracts a private run directory in %LOCALAPPDATA%\MinerWarfareLegacy, waits for the game to exit and removes that directory after a normal run. Legacy.log stays in the parent folder. Settings or files created in the temporary game directory will not persist. The --extract switch keeps a fresh run directory for troubleshooting without launching the game.

Choose Windowed, Fullscreen or Borderless windowed at launch, then Play. Display.txt remembers the selection under %LOCALAPPDATA%\MinerWarfareLegacy. Both fullscreen modes use the monitor resolution and a centered 16:9 point-sampled 1280×720 scene. Mouse coordinates are mapped to the visible play area. The health bar checkbox defaults off and persists across launches. A cyan chevron flashes for 36 updates when the Scout cooldown ends. Reopen the launcher to change modes or use Open log. The log records launcher and game startup, display mode, screen changes, readiness, picker events, class assignments, drops and errors. Look for StartScreen or VictoryScreen with lobby=True. These are LobbyScreen subclasses with private fields on the base class.

Ready up in the regular lobby. Cycle with A/D or the left stick, confirm with Space or controller A, and return with Esc or B. Pick twice for a split input. For the original four specialists, a weapon chest keeps the original roll 75% of the time. The other 25% splits evenly between the class variants in the same tier. Weapons.csv records the tuning in class, tier, template, name, projectiles, spread half-angle, recovery ticks, capacity, speed and tactic order. Host.cs contains the corresponding runtime values. Press jump again while airborne as Scout. The second jump resets vertical speed and preserves horizontal movement. Class gear draws over each player's original color. Gold pickups remain on the original branch. The legacy lobby has no Steam costume picker.

## Class Pack 9

The launcher remembers Expanded roster in ExpandedRoster.on. It defaults off. Classic keeps the previous classes and weapon pools with two shared changes. Jackpot replaces Moon Cheese with a 48 base damage blast and a half-second stun on nearby opponents within nine tiles. Sniper automatically uses the piercing laser at 55% opacity.

Expanded adds six classes and 62 weapons. Shift.cs contains the live definitions and effects. Shift.json supplies field guide copy. IDs 51–92 are class items, 93–107 are shared primaries, and 108–112 are shared belts. Weapon chests retain the previous slot roll and Wildcard keeps exclusive drops. Random includes all 13 choices. Hold and release Last Word or Capacitor to charge, release then tap Switchyard to turn, and use Recall Beacon twice to plant and return.

Expanded replaces 4% of non-gold chests with purple buff chests. Each chooses a missing buff first, refreshing one when all three are active. Haste gives 30% more acceleration and speed, Armor absorbs one third of damage rounded down, and Regen grants 5 HP per second. Separate icons show remaining time for 720 active ticks. Respawning clears buffs. Each map replaces 1–10 distinct destructible dirt tiles with 90 HP diamond tiles. Each drops ten coins in place of the normal random single coin roll.

Run the fixture once normally and again with MW_EXPANDED=1. The latter exercises all 62 attack paths and six passives, rare chest rewards, expiry, and diamond yields. Real match timing, collision response and rendering still require a Windows playtest.

## Class Pack 8

Cycle right from Cleric for Default. Default keeps regular stats and loot. The four specialist classes keep the 25% class drop chance and show their gear on the gold tally.

Heavy keeps armor, has 150 HP and deals 7 base damage with the pickaxe instead of 5. Bore Charge and Blast Hammer are primary impact launchers. Scout gets an air jump at 18.2 units/s upward, with 300 active player updates between air jumps. Respawn resets the cooldown. Cleric regenerates 39 bonus HP per 300 active updates using a fractional accumulator. Dawn Pulse and Supernova fire evenly spaced 16- and 32-ray rings. These and the Sniper's Twin Sight and Split Lens use the piercing ammo flag and deal zero terrain damage. Exit Steam if desktop mapping duplicates mouse input.

Run guide.py payload with Python, Pillow, ReportLab and DejaVu fonts after building. The art compiler requires Pillow. The two additional portraits are in art/class5.png and art/class6.png.

## v8 balance and display

Select Random (left of Heavy) to roll once on confirmation from all enabled choices including Default. Sniper automatically gets a translucent dotted laser on piercing weapons and Tunnel Borer. The shared screen makes the line visible to everyone. Weapon and belt art now uses premultiplied alpha.

Cleric gets 20% extra base damage on every damaging weapon, including general weapons and melee. Junker’s eight signature items get 20% more damage. Both bonuses round to whole damage. The Cleric upward speed cap is multiplied by sqrt(1.2) for approximately 20% extra jump height. Black Hole and Time Out double their effect area. Time Out stuns for 84 ticks. Jackpot replaces Moon Cheese. U Turn, Skip Beat and Paper Storm move at 75% speed for 75% nominal range with the same flight time. Paper Storm has 8 uses and Clockwork has 10.

## New gear and rules

General tier 1 adds Epee and Taser. Tier 2 adds Spear and Taser. These use zero projectiles and the normal clip and recovery paths. Melee and stun check the first unobstructed target along the aim direction. Taser lasts 120 active updates.

Junker has 85 health and takes 80% blast damage. Each tier has 1.5 times the belt probability of the original four specialists including both standard and class drops. Independently, 25% of Junker rolls are personal. Both personal belts can appear at any tier. Wildcard rolls only from its own tier, equally split among three primaries and one belt. Both classes retain the starting pickaxe. Gold is unaffected. See Arcade.cs and Weapons.csv for the complete list. The first 28 weapon indices are unchanged. The first four specialists retain their original class odds.

The match uses H1, S4, N2 and C2 at their preview offsets. The lobby keeps its high-resolution portraits. Plug in a DualSense over USB or pair it through Windows Bluetooth before launch. Cross confirms and jumps, Circle goes back, the left stick moves, the right stick aims, R2 fires and R1 uses explosives. The keyboard and mouse use right-click for explosives. Use one input path per pad. If a remapper creates a duplicate player, close it before launching. Look for “DualSense detected” in Legacy.log. Adaptive triggers, touchpad and motion controls are outside this input mapping.

For the original four specialists, each tier-two weapon chest has a 1 in 12 chance of granting the class explosive, 1 in 12 for each of the other two class weapons and 75% for the regular loot pool. Explosives replace the belt item. Damage falls off with distance and can hit the thrower.

| Class | Item | Count | Effect |
| --- | --- | --- | --- |
| Heavy | Seam Splitter | 3 | 9-tile radius, up to 70 block damage and 35 player damage |
| Scout | Throwing Knives | 6 | Straight flight, sticks after a short arming delay, 3-tile radius and 32 damage |
| Sniper | Sticky Bomb | 1 | Throw, then press again to detonate even in flight. Replacing the belt item cancels the charge. 7-tile radius and 155 damage |
| Cleric | Holy Hand Grenade | 2 | 72-tick fuse, 6-tile radius, 136 player damage and 68 terrain damage |

Crosswind now fires seven shots every 12 recovery ticks with a 44-shot clip. Holy Hand Grenade uses separate belt and animated projectile textures generated by knife.py. The tally draws class gear eight logical pixels lower than v5.

## Rebuild

Use the 32-bit SDL2.dll from pygame-2.6.1-cp311-cp311-win32.whl (pygame/SDL2.dll, SDL 2.28.4, SHA256 ad50411d1ef8ac77e1679419dd105fcf91a3f2916144be46308b25008bf00bc6). SDL is distributed under the zlib license at https://www.libsdl.org/license.php. The wheel can be opened as a ZIP. Do not ship PadFixture.c or its test library.


Work in an empty scratch directory. Use the legacy sources only. Supply your own installer, Python 3, a .NET Framework C# compiler and Mono.Cecil 0.11.5 net40. Do not commit extracted game files.

1. Open the self-extracting installer as a ZIP. Copy the files beneath Application Files/Miner Warfare_1_0_0_2 into payload, preserving the Content hierarchy and removing the .deploy suffix. Skip ClickOnce metadata.
2. Run these commands with the compiler and Python on PATH and Mono.Cecil.dll beside the sources. Patch.exe only accepts the original game hash and rewrites the scratch copy.

```bat
csc /target:library /out:LegacyClasses.dll /reference:"payload\Miner Warfare.exe" Classes.cs Arcade.cs Shift.cs Host.cs Pads.cs Presentation.cs Display.cs /r:System.Drawing.dll /r:System.Windows.Forms.dll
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
python art7.py payload
python pack.py payload
csc /platform:x86 /target:winexe /win32icon:payload\Game.ico /resource:game.gz,game.gz /out:MinerWarfare-Legacy-v9.exe Launch.cs Display.cs /r:System.Drawing.dll /r:System.Windows.Forms.dll
```

Compile Test.cs with a System.Drawing reference separately as Miner Warfare.exe in a test directory with a reference to LegacyClasses.dll and that DLL alongside it. It uses simulated lobby, player, and graphics types. Real XNA rendering, audio and input require testing on Windows.
