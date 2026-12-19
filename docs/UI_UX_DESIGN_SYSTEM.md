# Mobile visual system

The shared implementation lives in [Design.cs](../apps/mobile-unity/Assets/Strike/Runtime/Design.cs). Portrait content fits a 400 × 800 reference frame centered on the safe area. Use a 24-unit gutter, 8–12 unit gaps, 48-unit controls, 9-unit control corners and 12-unit feature cards. A three-unit shadow separates the active surface. Headers use bold 22–30 units, controls 13–15 and supporting text 12–17. Rich text is disabled for player input.

| Role | Hex |
|---|---|
| Canvas / panel / elevated | #060910 / #101722 / #182332 |
| Interactive / team R / team B | #00D4FF / #FF4057 / #3284FF |
| Success / warning | #21E6A5 / #FFBD45 |
| Text / secondary | #F5F7FA / #8D9BAE |

The nested prism rotates eight degrees per second. A tag flashes for 250 ms. Reduced motion removes rotation, bobbing and splash delay. Eco caps the requested frame rate at 30 and requests a new scan every 125 ms. Full mode requests 60 fps and schedules a scan every 65 ms. Both modes recheck the latest available image on a tap. Actual rates depend on fresh camera frames and CPU time. Teams have letters and names. Roster symbols have a key. Controls can swap sides. Reticle scale spans 80–130%, HUD alpha 70–100% and label scale 95–116%. Verify actual physical tap targets and truncation on short phones.

## Routes

Welcome → sign in, register, guest or offline training. Home → private quick room, configuration, code entry, profile, match history, rankings, achievements, friends and settings. Settings separates display, controls and cosmetics. Lobby → team switch, invitations, badge registration and safety confirmations. Host rules reset readiness. Countdown → live or paused → inactive and respawn → results → home. Connection loss enters retry with an explicit exit. Maintenance uses the service error message. No universal matchmaking or camera preview is required on home.
