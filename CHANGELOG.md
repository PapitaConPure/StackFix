### v2.6.8
* Improved Chance Doll and Sonorous Whisper IL matching for better compatibility with other mods.

### v2.6.7
* Fixed the "Log IL on Mismatch Error" setting not appearing through Risk of Options. This is literally a one-line fix btw.

### v2.6.6
* Added `PapitaConPure-PapitaConfigPack` dependency for config stuff.
* Added "Log IL on Mismatch Error" setting to new "Debug" section. Defaults to false.

### v2.6.5
* Improve config migration so that previous configs disappear.

### v2.6.4
* Moved all the "Fix X Item" toggles from the "General" section to the new "Items" section for ease of use.
* Changed Sonorous Whispers' default initial elite drop chance: 0% → 0.5%.
* Changed Sonorous Whispers' default elite drop chance per stack: 2.5% → 2%.

### v2.6.3
* Fixed Breaching Fin's "Minimum Cooldown" setting being incorrectly treated as a percentage and thus practically useless. It's now correctly used as a number of seconds.

### v2.6.2
* Increased Chance Doll default initial chance: 25% (practical 20%) → 37% (practical ~27%).
* Increased Chance Doll default chance per stack: 25% (~71% @10 stacks) → 27% (~74% @10 stacks).
* Fixed Breaching Fin doing weird things like sending golems into the extratosphere, the Moon and back home, if "Base Airborne Launches" and "Airborne Launches per Stack" are BOTH set to 0. Now, airborne launches are 1 at minimum. Mithrix would very much prefer his time alone. Maybe.

### v2.6.1
* Made it so that item fix toggles completely unapply their respective changes when disabled ("true disable") to improve compatibility.
* Improved logging yet again.
* The changes above came with a decently sized refactor. I tested the thing like a rampant schizo, but there may still be bugs!! Please report if you read this and think you found one. Thank you, I love you <3
* Made it so that the NetworkedSuffering item fix doesn't remove IL instructions. Finally! Free of Removes! Yay!! Woohoo!! Yeah!!!!! Woooo!!!!! Yeahhh!!!!!!!!
* No but like really I'm gonna be so damn sad if a bug slips through after testing for so damn long with no issues.

### v2.6.0
* Added "Stacking Type Display Format" setting to "General" section.
* Improved Risk of Options descriptions.
* Fixed Breaching Fin setting changes not updating descriptions in real time.

### v2.5.2
* Fixed an ItemQualities description replacement pattern for Breaching Fin.

### v2.5.1
* Renamed all "Cooldown Stacking Type" settings to "Cooldown Reduction Stacking Type" for consistency. If you've changed these before, you'll need to change them again. Sorry!
* Added some null checks to avoid NREs.
* Improved logging.

### v2.5.0
* Added Breaching Fin item fix.
* Added "Display Non-Vanilla Stacking Types" setting to "General" section.

### v2.4.0
* Added Luminous Shot item fix.
* Fixed Quality Mod descriptions not updating when changing settings in-game.

### v2.3.0
* Added Box of Dynamite item fix.
* Added support for Quality Mod descriptions.
* Corrected some setting inconsistencies
* Corrected a lot of description inconsistencies.
* Corrected a few README mistakes.

### v2.2.0
* Added Chronic Expansion item fix.
* Added Sonorous Whispers item fix.
* Moved Faraday Spur from Damage chests to Utility chests (configurable).
* Bumped Faraday Spur's default initial discharge damage from 300% to 360%.
* Reduced Faraday Spur's default discharge damage per stack from 200% to 0%. This means that, with default settings, it will only stack mobility and never proc bands.
* Renamed Faraday Spur's "Base Damage" and "Damage per Stack" to "Base Discharge Damage" and "Discharge Damage per Stack" respectively.
* Made Faraday Spur's discharge distance configurable (same as vanilla by default).

### v2.1.3
* Fixed Chance Doll's chance stat display through LookingGlass not taking luck into account.
* Improved mod description in Thunderstore/Risk Of Options

### v2.1.2
* Fixed Warped Echo cooldown stat display through LookingGlass.
* Added to some more Thunderstore categories.

### v2.1.1
* Fixed exception when LookingGlass is not installed due to a silly oversight.

### v2.1.0
* Added Prayer Beads item fix.
* Introduced LookingGlass support!
* Fixed Faraday Spur description incorrectly using a plus sign in: "Trigger an explosive discharge for +X% damage".
* Improved item fix exception handling.
* Actually ZIP the LICENSE file.

### v2.0.0
* <span style="color:#ff6173">[Breaking]</span> Removed RiskOfOptions integration build option (Risk Of Options integration is now always included - DO NOT CONFUSE with dropped support).
* Added Chance Doll item fix.
* Warped Echo damage reduction **Reciprocal** scaling type removed in favor of **Hyperbolic**, which is the new default choice.
* Fixed Warped Echo incorrectly using the reciprocal scaling formula when "Damage Reduction Stacking Type" is set to **Exponential**.
* Corrected a few descriptions for real now.

### v1.3.0
* Added Bolstering Lantern item fix.
* If there's a problem matching the original code of one item, only that item will fail.
* Refactor. I really need to sleep.
* Probably fixed a few descriptions idk i don't remember anymore man.

### v1.2.0
* Added Warped Echo item fix.
* Improved Risk Of Options stack settings display.
* "(...) Stacking Type" entries now only show choices that make sense.

### v1.1.0
* Added Eclipse Lite item fix.

### v1.0.1
* Fixed Faraday Spur discharge threshold description.
* Fixed Faraday Spur and Networked Suffering not getting disabled when the general "Mod enabled" setting is disabled... silly me!
* Added reference vanilla values to each configuration entry's description.

### v1.0.0
* made thing. wao.
* Added Faraday Spur item fix.
* Added Networked Suffering item fix.
