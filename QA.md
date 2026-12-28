# 2.0 validation

Offline file checks: see final package notes. No Unity Editor is installed in this environment, so compilation, visual fidelity, animation and platform builds require local verification.

1. Open a clean extracted project with the same Unity version. Wait for import. Run Ironveil > Verify 2.0 regions and Ronin and Production preflight.
2. MainMenu: select each available discipline, preview movement and weapon; story chapter 1 to 4 must keep Ronin.
3. Training: select opponent, start, confirm no circular ring, side-on camera, A/D, jump, block, dodge, Style strike, focus weapon, win/rematch, then back to main menu.
4. Story: find horse at stable, mount, walk, sprint, turn, dismount. Inspect hoof contact and rider seating; check quests and terrain.
5. Test local versus and online room with matching protocol 7 host.
6. Build Windows and Web; test Android and iOS on actual hardware.

Known limits: static posed Ronin requires manual weight painting and retargeting for production quality; original pose includes attached equipment. Gaits are procedural, not motion-captured. Online still requires a deployed WSS service.
