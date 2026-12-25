# SquireInfo: notes for agents

| File | Role |
|---|---|
| `Squire.cs` | Reads the Squire (life, stats, buffs, skills) and estimates the rage drain. |
| `SquireInfoCore.cs` | Plugin lifecycle and settings. |
| `SquireInfoCore.Windows.cs` | The small window and the details window. |
| `SquireInfoCore.Icons.cs` | Loads the embedded icons. |
| `drawtest/` | Draws the small window with sample data into `drawtest.png`, without the game. |

- **Display only.** Never click, type, move the mouse or send input to the game. Memory access is read-only (`Core.Process.TryRead`).
- Draw only while `IsGameOrOverlayFocused()`: the game or one of the overlay's windows has focus.
- Must keep working when new skills are added: no per-skill icons or skill lists.
- Stat ids move with game patches, so use `StatIds` (looked up by name at run time), never `GameStats.x` directly.

## Game layout (PoE2 1.0.1, Dec 2026)

- The Squire is `Metadata/Monsters/Companions/SquirePlayerSummoned`. The player's own is in the player's `Actor.DeployedEntityRecords`.
- Active skill `+0x108`: pointer to the skill's own stat struct, laid out like the entity's (`StatsStructInternal`). It holds the game's calculated numbers (`hundred_times_average_damage_per_hit`, `hundred_times_attacks_per_second`...) and follows buffs live. GameHelper doesn't have this offset: if the skill rows vanish after a patch, look here first.
- Skill ids without the top bit are internal helpers that every creature has.
- Buffs are read raw, because GameHelper merges buffs that share a name. Each stolen rare modifier is its own `stolen_mods_buff` with its own 60 s timer.
- `soul_eater` is one buff: 4 s after the last soul, then one soul is lost every 0.5 s.
- Rage has no timer; the time shown is an estimate from how fast it drains.
- Every link skill puts a buff ending in `_link_target` on its target.
