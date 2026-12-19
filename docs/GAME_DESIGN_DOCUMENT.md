# Private arena rules

Choose **Create custom** or open **Rules** as the host. Invite 2–16 consenting players into the same private room. Each player uses their own temporary [badge](MOBILE.md). Everyone confirms readiness in a clear space and can exit at any time. No location tracking or prescribed movement is needed. Offline practice uses on-screen targets.

| Mode | How to win | What happens at zero HP |
|---|---|---|
| Team Deathmatch | Score one team point per opposing elimination. The default target is 30. | Timed respawn |
| Search and Destroy | Win rounds by elimination or controlling one of two virtual sites. First to four rounds by default. | Out until the next round |
| Free-for-All | Every other player is an opponent. Reach the individual elimination target or lead at timeout. | Timed respawn |
| Gun Game | Get one elimination with each of five arcade emitters. The first player through all five wins. | Timed respawn at the same stage |
| Medic | Team scoring with up to 25 HP of support per successful tag on an injured teammate. | Timed respawn |
| Energy Hunt | Collect a personal token at the start and every ten seconds after collecting. A token gives one team point and up to three energy. | Timed respawn |

## Recovery and camera

The server starts each player at 100 HP and 10 energy. One standard hit costs the shooter one energy and removes 25 HP from the recipient. The standard cooldown is 350 ms. Recharge refills energy and locks actions for 1.5 seconds.

Living players recover 10 HP five seconds after the last hit, then 10 HP every second up to 100. For example, 75 HP becomes 85, 95 and 100 at five, six and seven seconds. A new hit restarts the delay. A player at zero cannot heal or fire.

The phone stops camera capture and clears the lock when the player is out. Timed respawn defaults to **120 seconds**. The host can choose 10–180 seconds. Try 10 seconds for a quick two-player test. The countdown ends if the match finishes first. A normal respawn gives full HP and energy and three seconds of protection by default. Resuming camera play requires a fresh lock. **My badge** keeps capture off until the player taps **Back**.

A local pause stops local play while the server clock continues. Host pause freezes match clocks, recovery, cooldowns, protection and objective actions.

## Search and Destroy

Red attacks first. Each player has one life per round. Each round lasts 90 seconds by default. The host can set 30–180 seconds and a target of 1–7 round wins.

- Attackers can tap **Plant A** or **Plant B**. The action takes three seconds. Both sites are virtual buttons that work from anywhere in the approved space.
- Once planted, the site has its own 30-second countdown. Defenders can tap **Defuse** on that site. It takes four seconds. An action must finish before the deadline.
- One player at a time can operate a site. During the action they cannot tag or recharge. A hit, disconnect, withdrawal to spectator or **Cancel** interrupts the action.
- Attackers win if all defenders are out or the planted timer expires. Defenders win by defusing, holding until the unplanted round clock expires or eliminating all attackers before the plant. A completed plant stays active even if all attackers are out.
- A five-second break switches off all cameras between rounds. The teams swap roles and participants start the new round at full health. Reconnecting during the same round never grants an extra life.

## Solo progression

Free-for-All and Gun Game use individual scores. Team switching is disabled. The HUD shows personal eliminations and the best score. If time expires, the highest individual score wins. A tied lead is a draw even when the server picks an MVP.

| Gun Game stage | Damage | Time between shots |
|---|---:|---:|
| Pulse | 25 | 350 ms |
| Ripple | 20 | 230 ms |
| Prism | 34 | 500 ms |
| Nova | 50 | 850 ms |
| Spark | 15 | 190 ms |

Each advancement refills energy. Health never falls below zero. Players earn 20 XP per completed match, 50 additional XP for a win and one XP per tag up to 100. Every 250 XP advances a level. No competitive ranking is enabled.
