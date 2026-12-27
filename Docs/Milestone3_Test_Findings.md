# Arpeggio: bugs found during testing

Date: 27 December 2026. Tested version: 1.0 (`b6892fc`) and the fixes made on top of it.
For the testing parts of Milestone 3 and the final report.

## How the bugs were found

- **Player report:** a friend of a team member played version 1.0 and saw that the hat stayed in the cat's hand.
- **Random input test:** an automated script presses random buttons and checks rules that must always hold, for example "the hat is on the head when no button is held" or "the cat is never invisible for long".
- **Code review:** reading the scripts that control time, menus and damage.

The random input test and the code review were done with an AI assistant. They are automated checks, not playtests with people. Only finding 1 comes from a player.

## Findings

| # | What went wrong | Found by | Cause | Fix |
|---|---|---|---|---|
| 1 | The hat stayed in the cat's hand after defending | Player report, then reproduced by the random input test | The hat was only put back on the head if the cat had already glided once in that scene | Every frame now starts with the hat on the head |
| 2 | The hat stayed open like a parachute while the map was open or the screen faded | Random input test | The gliding state was not cleared when play stopped | Gliding only counts while the game is being played |
| 3 | The cat could stay invisible while a menu or the map was open | Random input test | The hurt flicker stopped on a hidden frame | The cat is always shown when play stops |
| 4 | The cat disappeared for too long when hurt during slow motion | Random input test | The flicker followed the slowed game time | The flicker now follows real time |
| 5 | The cat hung in the air when a talk or a skill card opened during a jump | Random input test | Movement stopped completely during dialogue | The cat now lands first, and talks can only be started from the ground |
| 6 | The game could continue behind the pause menu | Code review | The end of slow motion set the game speed back to normal, even while paused | Slow motion now respects the pause menu |
| 7 | The final film could start under the pause menu right after the last hit on the boss | Random input test | The boss's fall was counted in real time, also during a pause | The fall now waits until the pause menu is closed |

Precaution, not an observed bug: the cat can no longer take damage after the boss is defeated.

Changed scripts: `CharacterMotion`, `SamuraiCatController`, `SamuraiCatGlide`, `GameFeelManager`, `GameManager`, `WarlordBossController`.

## Checks after the fixes

| Check | Result |
|---|---|
| Random input, 17 sessions, about 46 minutes in total, fixes added along the way | Findings 4, 5 and 7 appeared in this round. After the last fixes, 3 sessions (about 7 minutes) found nothing new |
| Random input with a gamepad (valley and boss, included above) | Worked with the gamepad; finding 7 came from one of these sessions |
| Shield rules against each enemy type and arrows | As designed |
| Full valley walk by a scripted bot | Reached the boss with 5 of 5 notes and no falls. Done before fixes 4, 5 and 7 |
| Final song, boss and final film in one run by a script | Completed. Done before fixes 4, 5 and 7 |
| Boss duel by a scripted bot | With the shield 2 wins of 2, without the shield 1 win of 3 |
| Windows build | Opened and ran for 25 seconds without errors |

## Not tested

- The fixed version has not been played by a person yet.
- Nobody has checked the sound and music by ear in this round.
- The boss results come from very few duels, so they are only a first hint about difficulty.
