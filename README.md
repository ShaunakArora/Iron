# Ironveil: The Four Paths

An open-world martial arts action RPG built in Unity. You play Ronin, sent to recover four manuscripts and a missing deed before the river school is auctioned.

> Development build. It is a work in progress and has not been verified on all target platforms.

## Features

- **Story:** quests, NPCs, an inventory and field patrols in a hand-built valley
- **Open world:** 25 streamed terrain tiles with coasts, islands and mountains, explored on foot, on horseback and by ferry
- **Combat:** combos, guards, timed deflects, dodges, throws, stances and weapon arts
- **Training:** bots with four difficulty levels, plus weapon sparring in Blade Terrace
- **Local versus:** two-player duels and tournaments for two to four players
- **Online duels:** private rooms and quick match, using the included Python server

## Requirements

- Unity **6000.7.1f1** (Universal Render Pipeline)
- Python 3.12, only for online testing

## Getting started

1. Clone the repository to a short path:
   ```
   git clone https://github.com/ShaunakArora/Iron.git
   ```
2. In Unity Hub, choose **Add project from disk** and select the cloned folder.
3. Open the project with Unity 6000.7.1f1. The first import takes a while because Unity rebuilds the `Library` folder.
4. Open `Assets/Ironveil/World/MainMenu.unity` and press **Play**.

## Controls

| Action | Player 1 | Player 2 | Gamepad (arena) |
|---|---|---|---|
| Move | WASD | Arrow keys | Left stick or D-pad |
| Punch / kick | F / G | J / K | West / north |
| Jump / throw | Space / H | O / L | South / east |
| Guard / dodge | R / Left Shift | I / Right Shift | LB / RB |
| Signature / weapon | T / Q | U / P | LT / RT |

In the valley: **E** interact, **Q** quests, **M** map, **V** inventory, **X** guiding wind. Keyboard actions can be reassigned in the Controls menu.

## Online testing

On Windows, run `Start-Ironveil.cmd`. It creates a virtual environment, installs `aiohttp` and starts the server on `127.0.0.1:8777`.

To start it manually:

```
cd IronveilServer
pip install -r requirements.txt
python edge_server.py
```

Then run one Editor client and one Windows Development Build on the same PC. Create a private room and enter its code on the second client, or choose Quick match on both.

To play across devices, host the server behind TLS and set `Hosted` in `Assets/Ironveil/Scripts/OnlineAddress.cs` to your public `wss://.../ws` address.

## Project structure

| Path | Contents |
|---|---|
| `Assets/Ironveil/Scripts` | Gameplay, UI and networking code |
| `Assets/Ironveil/Editor` | Editor checks and tools |
| `Assets/Ironveil/World` | Main scenes, provinces and arena stages |
| `Assets/Ironveil/ProductionArt` | Models, materials and textures |
| `IronveilServer` | Multiplayer server and its tests |
| `Packages`, `ProjectSettings` | Unity configuration |

More detail: [READ-ME-FIRST.md](READ-ME-FIRST.md) (2.0 guide), [PROJECT-AUDIT.md](PROJECT-AUDIT.md) (1.9 scene and code map), [QA.md](QA.md) (test checklist) and [World-v2.4-Readme.txt](Assets/Ironveil/World-v2.4-Readme.txt) (latest world changes, which replace parts of the older guides).

## Credits

- **Kshitij Pandit:** developer and project owner
- **Shaunak Arora:** playtesting and gameplay feedback

Third-party models, animations, textures and fonts remain under their own licenses. See [CREDITS.md](CREDITS.md) for every attribution.
