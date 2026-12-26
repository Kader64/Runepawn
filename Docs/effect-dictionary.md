# Effect dictionary

Keywords for everything that a character can put on a pawn or a player. An effect belongs to nobody: any character may use it, and it always means the same, has the same color and plays the same scene. Write it as a keyword, e.g. `**Stunned**`, in descriptions.

## Effects on a pawn

**Stunned, shield, poison and bleeding are counted in turns** of the pawn's owner, whichever pawn moves. The number shown is right from the first moment: a shield, or a stun after a charge, that a pawn gets in its owner's turn counts from the next one. They end when the pawn is captured or enters home. An effect can also have no end of its own: then only these two end it, and players see ∞ in the place of the turns.

**Speed, slowness and an extra roll are counted in moves** of the pawn by a roll. They wait as long as the pawn stands, so nobody can sit them out by moving another pawn. A pull, a charge, a teleport and leaving the start base are not such moves. An extra roll counts only the moves that gave one. In code `Status.CountsMoves` decides it.

| Effect | Id | Color | Meaning | Used by |
| --- | --- | --- | --- | --- |
| Stunned (ogłuszenie) | `stunned` | Dark gold `#e0a010` | The pawn cannot move, and its ability does not work, also a passive one. It can still be captured | Cavalry, Snowman, Cannoneer |
| Shield (osłona) | `shield` | Light blue `#6fd0ff` | The pawn cannot be captured in any way: by a move, a trap, poison, fire, a charge, a Siren, a Famine or bleeding. An enemy cannot end a move on its tile | Alchemist, Warden |
| Poison (trucizna) | `poison` | Green `#7bd957` | The pawn is captured when the counter ends. It is a normal capture, so a shield stops it. Entering home and a cure with a 6 remove it | Poisoner |
| Bleeding (krwawienie) | `bleeding` | Red `#ff3b30` | The same as poison. It is a separate effect, because it tells another story and may change later | Berserker, on itself |
| Speed (szybkość) | `speed` | White icon | The next move of the pawn is 1 tile longer. With a power, e.g. **x3**, it is that many tiles longer | Captain with x3, and see below |
| Slowed (spowolnienie) | `slowed` | Orange `#ff9a3c` | The next move of the pawn is 1 tile shorter. After a 1 the pawn cannot move, and stays slowed | Siren, Assassin |
| Extra roll (dodatkowy rzut) | `extra_roll` | Pink `#ff6ec7` | A move of the pawn gives it an extra roll, once per turn. Only this pawn can use it | Berserker, Soul Collector without an end |

An effect on a pawn works only for this pawn. The roll for leaving the start base can be used by any pawn of the player, so it is not an effect and nothing stands above the pawn (decided by Kader).

## Effects that wait for a move

They belong to the player and work on the next pawn moved by a roll. A pawn leaving the start base does not use them up.

| Effect | Id | Color | Meaning | Used by |
| --- | --- | --- | --- | --- |
| Speed (szybkość) | `speed` | As above | The pawn has speed for this move | Alchemist, Shaman |
| Shield (osłona) | `shield` | As above | The pawn gets a shield until the end of its owner's next turn | Alchemist |
| Renewal (odnowienie) | `renewal` | Violet icon | The cooldown of the pawn ends. It does nothing for a pawn without one, and does not wait for another | Alchemist. The Captain gives it at once to the pawn he chooses |

Speed and slowness are the same numbers for every character: `effects.speedSteps` and `effects.slowSteps` in [`characters.json`](../Shared/Balance/README.md). The Wolf's Scent is its own ability and not this effect (decided by Kader), so it adds up with speed.

## Rules for all effects

- **Colors have one meaning.** Gold is stun, light blue is protection, red is bleeding, green is poison, pink is an extra roll, orange is slowness. A new effect gets a color that no other has.
- **Same effect, same look.** The loop around the pawn is `status_<id>.tscn` and the icon is `effect_<id>.svg`. A character has a scene only for its ability, never for the effect that follows. Above the pawn stands the icon with the turns left, those without an end at the bottom and then the shortest effect, in columns of three, at most nine. The next ones appear when a place is free. All icons are as high as their field.
- **Stacks**, i.e. what an ability collects (souls, captures), are not an effect, but stand in the lowest row with them. All characters share the icon `effect_stacks.svg`, and a limit follows the number in a smaller size, e.g. 1/3. Without a limit there is only the number. Nothing stands above a pawn in home.
- **Only the track.** Abilities can be aimed only at pawns on the track.
- **Power:** an effect without a number has its usual strength. A stronger one has its power on the icon above the pawn and in its texts, e.g. Speed x3 (decided by Kader). In code it is `StatusEffect.Power`, and only speed and slowness use it so far.
- **The same effect again:** the stronger one stays, so neither powers nor times add up. This is the one with the higher power, and of two with the same power the one that lasts longer, and an effect without an end is the longest. Only of two poisons or two bleedings the shorter one stays, because they capture at their end (decided by Kader). A Poisoner cannot aim at a pawn that is already poisoned.
- **Immunity:** the Jester cannot be aimed at by enemy abilities, so it cannot be stunned or poisoned by them.

## Adding an effect

1. Add a row here, with a color and both names.
2. Add the id to `StatusEffects` in the contracts, and to `EffectNames.StatusLoops` when it has a loop.
3. Add a `Status` or a `WaitingEffect` in GameRules and its entry in `Rulebook`. Decide whether it counts turns or moves.
4. Add the icon and the loop, the color in `Palette.Effect`, and the texts `matchview.card.<id>`. An effect that waits also needs `matchview.event.waiting_<id>`, `matchview.event.effect_<id>` and `matchview.turn.given_<id>`.
5. Tell the bot what the effect is worth.
