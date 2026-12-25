# SquireInfo

A [GameHelper2](https://github.com/Gordin/GameHelper2) plugin that shows how your **Squire** companion is doing in PoE2: its life, real skill damage, rage, souls and stolen modifiers.

![The small window, drawn with sample data](docs/window.png)

**Small window**

- **Life**, and energy shield and ward if it has any.
- **Linked / Not linked:** whether a link skill is on it. You can turn this off if your build doesn't use links.
- **Skills:** average hit and attacks per second, or the cooldown for skills that have one. These are the game's own numbers, and they change with every buff.
- **Rage**, with an estimate of when it runs out while it is draining.
- **Souls** (Soul Eater) and the time until the next one is lost.
- **Mods** stolen from rare monsters, and when the first and the last of them expire.

Rage, souls and mods only show up when the Squire has some. The basic attack is hidden by default.

**Details window** (the **Details** button): hit ranges, every buff with its own timer, and every stat of the Squire and of each skill, with a search box. It also works while the game is paused.

Drag the small window to move it. **Lock it** in the settings lets clicks go through it to the game.

**Display only.** The plugin never clicks, types or sends anything to the game.

## Good to know

- It only shows your own Squire, not a party member's, and only while it is near you.
- Skill names come from the game's internal names, so some look a little odd.
- "Linked" also counts a link from a party member.

## Install

Needs GameHelper2 **3.0.12 or later**.

### From GameHelper (updates from there too)

1. Open **Settings → Plugins → Add from GitHub** and enter `https://github.com/APXEOLOG/GameHelper2-SquireInfo`.
2. Confirm the installation, then enable **SquireInfo** in the plugin list.

### By hand

1. Download `SquireInfo.zip` from [Releases](https://github.com/APXEOLOG/GameHelper2-SquireInfo/releases) and extract it into `Plugins\SquireInfo`.
2. Click **Reload all plugins** (or restart GameHelper) and enable **SquireInfo**.

Settings are kept in `Plugins\SquireInfo\config`.

## Build

Clone into `GameHelper2\Plugins\SquireInfo` and run `dotnet build Plugins\SquireInfo\SquireInfo.csproj -c Release`. The zip and `plugin.json` end up in `bin\PluginRelease`.

## License

The code is under the [MIT](LICENSE) license. The icons are from Path of Exile 2 and belong to Grinding Gear Games. This plugin isn't made or endorsed by them.
