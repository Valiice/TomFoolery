# TomFoolery

[![GitHub Downloads (all assets, all releases)](https://img.shields.io/github/downloads/Valiice/TomFoolery/total?style=flat-square&color=blue)](https://github.com/Valiice/TomFoolery/releases)
[![GitHub Release](https://img.shields.io/github/v/release/Valiice/TomFoolery?include_prereleases&style=flat-square&color=green)](https://github.com/Valiice/TomFoolery/releases/latest)
[![GitHub License](https://img.shields.io/github/license/Valiice/TomFoolery?style=flat-square&color=orange)](LICENSE.md)
[![GitHub Issues](https://img.shields.io/github/issues/Valiice/TomFoolery?style=flat-square)](https://github.com/Valiice/TomFoolery/issues)
[![Download Latest Zip](https://img.shields.io/badge/Download-Latest%20Zip-blue?style=flat-square)](https://github.com/Valiice/TomFoolery/releases/latest/download/TomFoolery.zip)
[![Discord](https://img.shields.io/badge/Discord-Join-5865F2?style=flat-square&logo=discord&logoColor=white)](https://discord.gg/u3fNw7Mqrc)

Say hello to everyone running Peeping Tom.

TomFoolery is a joke plugin for busy places like Limsa. Switch it on and it targets the players around you one after another, so you show up in the Peeping Tom list of everyone nearby. Run through a crowd and it keeps finding new people.

## Installation

1. Add my custom plugin repository: [https://raw.githubusercontent.com/Valiice/DalamudPluginRepo/master/repo.json](https://github.com/Valiice/DalamudPluginRepo)
2. Search for **TomFoolery** in the Plugin Installer.
3. Install and Enable.

Not on the official repo. Alternatively, build with `dotnet build TomFoolery/TomFoolery.csproj -c Release` and load `TomFoolery/bin/Release/TomFoolery` as a dev plugin.

## Usage

1. Type `/tomfoolery` to open the window.
2. Press **Start**. Your target starts hopping from player to player, nearest first.
3. Walk or run around. Players who come into range are picked up as you go.
4. Press **Stop** when you have had enough. Your target is cleared.

`/tomfoolery on` and `/tomfoolery off` start and stop it without the window.

The window shows whether it is running, how many different players you have targeted this run and how many players nearby have not been targeted yet. The **Log** button opens a small window with the last 20 players you targeted and their home world.

Stopping and starting again does not make it forget anyone. A player you already targeted is left alone until the forget timer runs out, even across runs. The **Clear** button forgets everyone at once, so they can all be targeted again.

When everyone in range has had their turn, the plugin lets go of your target and waits for someone new to come along.

## Settings

The cog in the header opens the settings. Right-click any slider to reset it to its default.

| Setting | Default | Does |
|---------|---------|------|
| Hold time (ms) | 300 | How long each player stays targeted before moving on. Click and drag to change it in steps of 2 ms, from 16 to 2000. |
| Human-like timing | On | Makes each hold a little longer or shorter at random, so it does not tick like a clock. |
| Jitter (%) | 40 | How much the human-like timing varies the hold. At 40, a 300 ms hold lands anywhere between 180 and 420 ms. |
| Range (yalms) | 30 | How far away a player can be and still get targeted. |
| Loop | Off | Starts over as soon as everyone in range has been targeted, instead of waiting for the forget timer. |
| Forget after (min) | 10 | How long before a player you already targeted can be targeted again. Not used while Loop is on. |
| Debug trace | Off | Writes every target and what the game did with it to `trace.log` in the plugin's config folder, for troubleshooting. |
| Show Support and Discord buttons | On | Shows the Ko-fi and Discord buttons in the header. |

## When it stops by itself

- You enter combat.
- You enter a duty.
- You change zones.

Players who are in combat are skipped, because Peeping Tom ignores them by default.

## Limitations

- Very short hold times may be faster than the game passes your target on to other players, so some people may never see you. If nobody notices you, raise the hold time.
- Your own target keeps changing while it runs, so do not use it while you want to target something yourself.
- It only targets other players. NPCs, minions and mounts are ignored.

## Help and support

Questions, bug reports and ideas are welcome on Discord: [join Vali's Plugins](https://discord.gg/u3fNw7Mqrc).

The plugin is free and stays free. If you want to say thanks, you can [buy me a coffee on Ko-fi](https://ko-fi.com/valiice). A donation is only a thank-you and buys nothing extra.

## License & Copyright

Copyright © 2026 Valiice

TomFoolery is licensed under the GNU Affero General Public License v3.0; see [LICENSE](LICENSE.md) for details. You are free to use, modify, and redistribute the source code, provided derivative works keep the same license, credit this project with a link back to [https://github.com/Valiice/TomFoolery](https://github.com/Valiice/TomFoolery), and retain this copyright notice.
