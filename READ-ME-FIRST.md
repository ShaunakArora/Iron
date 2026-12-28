# Ironveil · The Four Paths
## 2.0 · Way of the Ronin

This is a complete source-project copy for development and testing. Keep your previous folder intact. The archive contains private game assets, so share compiled builds only after checking the rights listed in CREDITS.md.

### Start in Unity

1. Extract the ZIP to a short new path such as `C:\Games\Ironveil20`. Keep the .meta files beside their assets. Open Unity Hub, choose **Add project from disk**, then select **Ironveil**, the directory that contains Assets, Packages and ProjectSettings.
2. Open with **6000.7.1f1**, the editor recorded in ProjectVersion.txt. Allow the first package resolution and import to complete. Open **Assets/Ironveil/World/MainMenu.unity**. The project already contains its scenes. No scene generator, package installer, server or Play Mode bootstrap is required to inspect them.
3. In the **Ironveil** menu, run **Verify 2.0 regions and Ronin**, then **Production preflight** with MainMenu open. A local-only multiplayer notice is expected until a public host is configured. Run **Check offline combat** before trying Versus.
4. Press Play. In **Story**, finish the opening explanation. Speak with Ren to start the school route, or open **M → Explore → Ride to the Five Reaches** outdoors between activities. The travel option is hidden while carrying tea or running the timed course. The direct **FourPathsValley.unity** entry skips the main menu.
5. For scene editing, use **Ironveil → Open shared world prefab** or open one numbered scene in **World/Provinces**. Select its Highlands object to sculpt the Terrain. Open a stage in **World/Stages** to move the court, lanterns or scenery. These additive scenes use the main scene's camera and director during play. Start the game from either entry scene with the other scenes closed.

### First five minutes

The auction of the river school is days away. A missing deed could save it. Ren sends Ronin to recover four manuscripts. Ronin remains the sole protagonist in every chapter. The ferry witnesses, Nan's sealed letter and the Black Reed patrols tell different parts of the flood story.

- **Q** opens the quest drawer in the valley. Select a mission to follow it. **M** opens the map. **V** opens inventory. **E** interacts with the two-line prompt. **X** sends guiding wind along the route. The Controls menu lets you reassign keyboard actions.
- **Five Reaches** begins on horseback at C1 facing a gate. Ride through its centre to recover the first of 25 seals. Follow the next bearing or use **X**. **M** shows the atlas. **Shift** speeds up, **Space** jumps, **E** dismounts, calls or mounts. Right-drag to look around. Close the atlas and use **Esc**, **Tab** or **Return to valley** to return. Each new seal pays six coins. The last pays 100. Seal progress persists locally. Re-entry starts at C1.
- **M → Patrols** tracks a Black Reed opponent. During combat, use **H** or the stance button to match the hint. Matching doubles pressure from strikes. A filled posture bar staggers the opponent. Tap **R** just before contact to deflect, then punch for a counter. Hold guard for a weaker block. **B** uses an available remedy.
- **Local versus** lets you choose two weapon loadouts and cycle the stage before starting, or create a two-to-four-player tournament with one pair fighting at a time. The four new courts each have four larger lanterns. Jump beside one to vault toward the centre. Each is consumed for the match and comes back on a rematch.
- **Training** includes four bot difficulty levels and weapon sparring in Blade Terrace. **Ronin loadout** previews weapons and animations. **Settings** switches between Steady and Cinematic camera options. **Credits** includes source and license buttons when links are available.

| Action | Player 1 | Player 2 | Gamepad in arena |
|---|---|---|---|
| Move | WASD | Arrows | Left stick or D-pad |
| Punch, kick | F, G | J, K | West, north |
| Jump, throw | Space, H | O, L | South, east |
| Guard, dodge | R, Left Shift | I, Right Shift | LB, RB |
| Signature, weapon | T, Q | U, P | LT, RT |

Try two punches then a kick, or jump and kick. In a duel the quest key becomes **Weapon**. Weapon arts normally spend 50 focus. At 100 focus in offline duels they consume the full meter for 12 additional damage on contact and an impact cut in Cinematic mode. A miss spends the meter too. Online matches use the server's separate rules. Gamepads control arena fighters. Menu navigation and story still use the original inputs.

### Online testing

Story, Training and Local versus run offline. For a same-PC online test, install Python 3.12 and run **Start-Ironveil.cmd**. It creates an isolated environment and installs the pinned aiohttp dependency on first use. Start one Editor client and one Windows Development Build on this PC. Create a private room and enter the invitation code on the second client, or choose Quick match on both.

The player never edits a URL. The bundled server listens on the local computer at port 8777 by default. An Editor or development client resolves its own loopback address. A phone's loopback will not reach your PC. For other devices, deploy the server behind TLS and set **Hosted** in **Assets/Ironveil/Scripts/OnlineAddress.cs** to your own valid public WSS endpoint ending in /ws before rebuilding. No public endpoint or account was supplied. Native release clients with no host stay offline. HTTPS Web builds can use the serving origin's /ws route. Use the same protocol 7 server for all clients.

Connection loss allows two automatic retries. A private peer can rejoin the room if the other player remains. Quick match requeues. Disconnects reset round state. The displayed round trip includes snapshot scheduling. There is no persistent match recovery or public ranked service.

### What's in this folder

- **PROJECT-AUDIT.md** maps the supplied files, editable scene grid, HUD, code modules, open art slots and feature limits.
- **CLEANUP.txt** lists removed source files and replaced hall objects by their original IDs.
- **CREDITS.md** mirrors the in-game attributions. Set your developer and studio fields in **Assets/Ironveil/Resources/Credits.json**.
- **QA.md** separates completed file and server checks from Editor, rendering, device and release work. Unity was unavailable on the build host. Treat this as an unverified Unity source candidate.


## 2.0 quick start
- Open MainMenu and select Ronin loadout to pick a weapon. Every story chapter uses the same Ronin. Supporting quest NPCs remain; the guardian and versus opponent use the same hero base with a cooler tint.
- Training opens BladeTerrace, a rectangular, editable stage. Left/right movement, jump, guard, dodge, regular combos, Style blade strike and focus-consuming Weapon attack are available. Training is first to one round and supports rematch.
- In the valley, go to the stable and use the interaction binding to mount the new Andrey horse; run to blend walk, trot and gallop.
- The Ronin GLB is a posed mesh, not authored for animation. The skin weights and horse gait are adapted, not production motion capture; inspect deformation on the target device.
- In Unity use Ironveil > Open Blade Terrace (training) to edit its layout. This additive scene needs MainMenu as the play entry.
