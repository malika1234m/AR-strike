# Player experience audit

| ID and severity | Component and cause | Reproduction | Change and check | Status and residual risk |
|---|---|---|---|---|
| UI01 High | Lobby rendering resent withdrawal commands whenever flags disagreed | Withdraw while the countdown begins | Input sends a single withdrawal. The server cancels countdown. Tested with Go and two live clients | Server verified. Touch timing pending |
| UI03 Medium | Repeated style allocation, fixed default controls and unclear inactive status | Compare lobby, active and eliminated screens and resize | Central style cache, safe-area fit, roster scrolling, alternate sizing and explicit inactive state. Roslyn parsed three platform variants | Partial. Text truncation and button contrast need devices |
| MODE01 Medium | One strategy and few ways to personalize a room | Open configuration and compare results | Added Medic and Energy Hunt, optional player cards, targets, team support and score sharing. Mode tests passed | Partial. No season rewards, full timeline, voice pack or public queue |
