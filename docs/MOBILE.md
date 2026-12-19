# Unity and device bring-up

The portable client and badge tests run under .NET. Unity import, device permissions, XR rendering, addressable asset loading, signing and performance require separate validation. The project contains a scene generator. The first import creates Unity metadata and local project settings.

1. Install Unity 6 LTS 6000.0.62f1 via Unity Hub with Android Build Support, SDK, NDK and OpenJDK. Add iOS Build Support for macOS. Use a licensed editor. The default camera path needs a working rear camera. The optional XR provider additionally needs an ARCore-certified Android phone or ARKit-capable iPhone.
2. Start the backend. Open **apps/mobile-unity**. Allow Package Manager to resolve [manifest.json](../apps/mobile-unity/Packages/manifest.json). Set Active Input Handling to **Both** for IMGUI and Input System. Use .NET Standard 2.1 compatibility. Set portrait orientation.
3. Choose **AR Strike → Create arena scene**. Save the generated arena in Build Profiles as the first scene. Select Arena and set Server to the gateway URL. Editor loopback defaults to http://127.0.0.1:8088. On a phone use a trusted HTTPS hostname. A phone’s loopback does not address the development computer.
4. For the standard game, leave **Use Ar Foundation** on Arena off and disable XR initialization on startup. The rear camera supplies both the live preview and the locally decoded images. Device builds default to Camera. The editor defaults to Simulated. Offline practice never opens the camera. Choose the desired mode before readying. A denied camera never silently selects an opponent.
5. For the optional provider, turn **Use Ar Foundation** on, enable XR initialization, select the platform loader, follow XR Project Validation and add the AR Background Renderer Feature to the assigned URP renderer. Use only one camera provider at a time. This path uses the provider's camera background and central scan feedback. The ordinary camera path also projects off-center corner brackets. Verify centering against a physical print on each provider.
6. Use ARM64 IL2CPP. On Android set API 24 or the higher minimum required by the installed ARCore package and enable Internet access. Inspect the merged manifest for CAMERA and register the arstrike URI scheme if using invites. On iOS provide a camera usage description, for example “Read temporary arena badges locally during play.” Add arstrike under URL Types. Export Xcode, choose a signing team and provisioning profile, and build for a physical device. Keep keystores, certificates, Unity licenses and provisioning files outside Git.
7. In **Window → Asset Management → Addressables**, initialize settings if needed. Assign an optional addressable audio clip to Custom Chime and build Addressables content before the player. Without a clip the client synthesizes a short confirmation tone.
8. Run both Test Runner suites. On a licensed build runner use the Unity executable with `-batchmode -projectPath apps/mobile-unity -runTests -testPlatform EditMode -testResults edit.xml`. Repeat for PlayMode. Archive import logs, test XML, build reports and signed binaries only in restricted storage.

## Badges and permissions

### Before the match

1. Everyone joins the same private room with the same client revision. The server assigns each player a new 16-character hexadecimal marker. The invitation QR only joins a room. The **Badge** panel displays a different, player-specific pattern.
2. Tap the badge to save a 600 × 600 PNG in the app's persistent data directory. Retrieve it using the device's development file tools or take a screenshot of the badge panel. Print with the white margin intact or put it on a separate display. Use one print per participating player. Only use your current room's badge. Delete old exports after play. Legacy 9 × 9 badges do not work with the new scanner.
3. For a two-phone check without printing, the receiving player can select **My badge** during play. Their camera stops and their health stays visible. They can still receive hits. Tap **Back** to return to camera mode. Use separate prints when both players need simultaneous camera access.
4. Obtain everyone's agreement and choose a clear, supervised space. Walk only. Stop when unsafe. Check consent and safety, ready all participants and start from the host.

### Live capture and feedback

The game requests camera access during active play. The Android build hook adds CAMERA if needed and defers permission prompts. The iOS build hook supplies a camera purpose string when empty. Verify the merged Android manifest and exported Info.plist. If denied, enable access in system settings and press **Retry camera**. If no rear camera is available, use the badge panel or exit. No switch to the selfie camera occurs.

Center one eligible badge and wait for **LOCKED**. Tap **FIRE** once. An outgoing light pulse represents the request. Only the server response confirms a hit. A standard opposing tag costs one energy and removes 25 HP. Gun Game shows each stage’s damage on screen. The recipient gets an HP change, edge flash, sound and optional vibration. A living player regains 10 HP at five seconds without damage and every second afterward. Zero HP stops capture. The camera stays off until a timed respawn or the next Search and Destroy round. See [mode rules](GAME_DESIGN_DOCUMENT.md). In Medic mode an injured teammate receives **RESTORE** instead. Pause stops local capture, while host pause also stops match time. Exit disconnects immediately.

### What the detector checks

The black border surrounds an 8 × 8 payload carrying the entire room marker, with a one-cell white margin outside. The scanner segments dark components in the image, estimates four corners, samples a perspective-corrected grid and checks four rotations against the active roster. The normal camera path corrects the camera rotation and vertical reflection. The reticle sits at the physical screen center independently of asymmetric safe-area insets.

A shot requires two distinct observations of the same central badge. An empty or ambiguous frame cancels selection. A lock expires after 220 ms without a new observation. A tap checks the latest available image against the displayed lock. The game rechecks team, activity, shield, energy and pause state before sending a command. Acknowledgements and authoritative health snapshots drive feedback. Unknown patterns, faces and people without registered badges are never targets. No camera frames are recorded or uploaded.

A clear image of the entire badge is required. Motion blur, steep angles, glare, small prints, noise or partial occlusion can prevent detection. A copied valid badge still works. An untrusted client can fabricate observations. A server-confirmed hit verifies game rules, not physical line of sight. Never rely on this for real-world targeting.

## Release gates

Exercise permission grant, denial and revocation, unsupported AR service, screen lock, backgrounding and resume, pause during respawn, lost network, token expiry and emergency exit. Verify actual camera shutdown, orientation, overlay alignment, thermal load, CPU image format support, accessibility, contrast, target sizes, haptics and audio on both platforms. Test a complete match with two consenting users in a supervised venue. Keep physical sessions disabled until these checks pass.
