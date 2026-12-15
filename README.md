# TomFoolery

A joke plugin for busy places like Limsa. When you switch it on, it hard-targets the nearby players one after another, nearest first, so you show up in the lists of everyone running Peeping Tom. Run around and it keeps finding new people.

Open the window with /tomfoolery. Use /tomfoolery on and /tomfoolery off to switch targeting without the window.

The cog holds the settings. Hold time is how long each player stays targeted. Human-like timing makes each hold a bit longer or shorter at random, and the jitter slider sets by how much. Range limits how far away a player can be. Each player is targeted once and then left alone until the forget timer runs out. With loop on, it starts over as soon as everyone nearby has been targeted.

It switches itself off when you enter combat or a duty or change zones, and clears your target when it stops. Players who are in combat are skipped, since Peeping Tom ignores them by default.
