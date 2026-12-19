# Physical verification

All rows are pending. Record device, OS, GPU, provider version, revision, lighting, elapsed time, frame-time p95 and observed result. Use only consenting participants in an approved clear space. Stop immediately when unsafe. Do not record camera frames.

| Setup | Action | Required outcome |
|---|---|---|
| Two certified Android phones | Guest and registered player join by code and QR, switch teams, revoke consent during countdown | Both views agree and start cancels |
| Four connected players | Host leaves, participant switches network and reconnects | One new host, original marker restored during grace |
| Android and ARKit phone | Grant, deny, revoke and interrupt camera access | No frame use after pause or exit, retry and simulation work |
| Two phones, bright, dim and uneven light | Register badges and compare good, absent, copied, angled and unknown patterns | No unregistered ID accepted. Log false positives and misses. A copied active alias is a known risk |
| Two phones in a private match | Eliminate, pause all, resume, verify the 120-second timer, then retry with 10 seconds | OS camera indicator off while inactive, only one point, fresh lock after shield expires |
| Two phones, all modes | Take one standard hit, wait seven seconds, repeat with damage during recovery | HP progresses 75 → 85 → 95 → 100 and the next hit restarts the delay |
| Four phones, Search and Destroy | Eliminate a player, reconnect them, plant and defuse, switch roles | No extra life. No camera for the eliminated player or during intermission. New round restores full HP |
| Solo play | Complete Free-for-All and Gun Game with three players | All rivals are selectable. Confirm stage changes, five eliminations, individual results and win credit |
| All states | Trigger emergency pause and exit during network loss, background and terminate | Local capture stops promptly, active clients recover or report failure |
| Low-end Android, short screen and notched iPhone | Exercise HUD scaling, large text, both hands, low battery and reduced motion | Controls and exit remain visible, no clipped safety text |
| Unsupported or offline device | Start training, deny AR and retry service | Practice works without permissions |
| Two phones over 30 minutes | Measure frame timing, battery, memory, audio, haptics and renewal | No unexpected disconnect. Keep ambient sound audible |

## Camera release gate

On two phones without prints, use **My badge** on the receiving device, verify the camera turns off, then swap roles. Repeat with current printed badges for simultaneous play. With three or more phones, put two eligible prints in view and confirm only the centered one takes damage. Check that a player entering the image without a badge never yields a lock. Cover or remove the print and confirm Fire disables. Check that double taps do not bypass recovery. Test portrait rotation metadata, permission denial and retry, backgrounding, device lock, camera interruption and late registration changes. Confirm each HP change on the actual receiving phone. Record the provider and run the two provider configurations separately. All physical checks are pending.
