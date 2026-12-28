# Ironveil 1.9 · Project audit

## Scene map

All paths below start at **Assets/Ironveil**. The build has two entry scenes, 25 terrain scenes, and four additive arenas. **World/MainMenu.unity** is first. **World/FourPathsValley.unity** is the direct story entry. Both reference **World/World.prefab**. In Prefab Mode expand **Four Paths → Terrain and villages**. The hierarchy exposes the campaign scenery, course, entrances, NPCs, stable, manuscripts, landmarks and room transforms. Buildings and interior sets are authored separately. The main director supplies the camera and light for additive play.

**World/Provinces** contains the following .unity files. Each cell gives the scene stem followed by the number of serialized prefab instances. The .asset file with the same stem holds its native TerrainData. These counts total 6,228 and exclude Terrain components.

| North to south | A | B | C | D | E |
|---|---|---|---|---|---|
| 5 · Crown of Snow | Reach40 · 180 | Reach41 · 187 | Reach42 · 174 | Reach43 · 185 | Reach44 · 187 |
| 4 · Cedar March | Reach30 · 272 | Reach31 · 256 | Reach32 · 264 | Reach33 · 266 | Reach34 · 267 |
| 3 · Red Pass | Reach20 · 271 | Reach21 · 256 | Reach22 · 266 | Reach23 · 271 | Reach24 · 268 |
| 2 · Ginkgo Road | Reach10 · 260 | Reach11 · 266 | Reach12 · 271 | Reach13 · 270 | Reach14 · 258 |
| 1 · South Lanterns | Reach00 · 264 | Reach01 · 261 | Reach02 · 267 | Reach03 · 272 | Reach04 · 269 |

- The terrain spans −2,675 to +2,675 metres on each horizontal axis. A through E and 1 through 5 start at −2,675, −1,605, −535, 535 and 1,605 m. Tiles measure 1,070 × 1,070 m. The 5,350 m square covers 28.6225 km² of terrain footprint. Individual props, steep areas and outer margins reduce traversable space.
- Each tile has 513 × 513 height samples, 450 m vertical scale, 512 × 512 surface weights, four painted layers, TerrainCollider and instanced terrain drawing. Layer assets are Meadow, Woodland, Shale and Drift. The 25 files are authored offline. Runtime code opens saved scenes, samples ground, tracks movement and rebases loaded roots. A 280 m default margin requests up to four active tiles. Loading and unloading are asynchronous.
- The separate campaign valley retains the original mesh ground, paths and collision grid. Its missions and interior transitions stay there. The five exploration rows use different vegetation, elevations and materials. They form a continuous expedition with 25 gates and five short narrative fragments. This is an early, sparsely populated landscape. It does not replicate the requested three regional area allocations, an island coastline or a second full story campaign.
- Keep each gate at scene root with the name **Pass ReachRC**. Guidance uses its transform when loaded and the tile centre otherwise. After sculpting, move the gate, lanterns and neighbouring props to the surface. Enable adjacent tiles together in Edit Mode to maintain borders. Keep terrain origins and rotations fixed. Selected obstacle prefabs include **SceneBarrier** with editable horizontal extents. Several small props and decorative trees are non-blocking.
- The camera, NPC schedules, actor pose adapters, weather, quest conditions, save logic, and some village navigation offsets remain scripted. City silhouettes and parts of the old village are still combined meshes. Change **Resources/PathsCollision.bytes** through a matching collision-authoring workflow if you reshape the original valley. Terrain edits in the new regions use the live TerrainData.

### Versus grounds

| Scene under World/Stages | Placed instances | Set dressing |
|---|---:|---|
| EmberCrossing.unity | 59 | Gate procession, cypress and dark stone |
| ScarletCourt.unity | 57 | Pagoda, blossom trees and turf |
| FrostCrown.unity | 56 | Snow, pines and a ronin monument |
| SaltCliffs.unity | 54 | Coastal rock court with a steep shoulder |

Each court has a hand-shaped mesh surface, a 6.45 m flat centre, a 20-lantern perimeter and four large **Vault lantern** prefabs. Change trigger distance and impulse on **VaultLantern**. The lantern deactivates on use and resets on rematch. The first court uses a torii-lit approach. A burning bridge model is absent. The original rooftop stays available. Stage choice applies to local Versus and bot fights. Story trials keep the mountain view and online uses the original arena.

## Real asset and HUD map

| Supplied content | Where to inspect | Use and adaptation |
|---|---|---|
| Torii gate, pagoda, ronin, display | ProductionArt/Prefabs and World/World.prefab | School gate, courier checkpoint, tower, trial displays, patrol markers and memorials. The unrigged ronin is a statue. |
| Pagoda and stone scan | Wayside hall, Cloud sanctuary, Shrine interior, Flagstone floor | Split upper and lower tiers, interior-facing surfaces and displacement-derived stone flooring replace 582 primitive pieces across the tea house, temple and hermitage. |
| Overcast Soil, Industrial Sunset, Snow Field 2 | ProductionArt/Textures and Game Director sky fields | Three resampled 2K linear EXR panoramas drive EdgeHorizon with mist, weather and elevation blending. |
| Grass006, Snow015, Rock Wall 15, Forest Leaves 02 | ProductionArt/Materials and World/Provinces | Painted terrain layers, arena surfaces and original valley floor. |
| Polyeler vegetation, Poly Haven cliff, moss and fern | Assets/Polyeler, ProductionArt/Prefabs | Saved tree clusters, rock outcrops, herbs and ground detail. The village has 12 river lights. Reduced Waylight meshes serve the new regions. |
| Assassin and male character | World/Cast/EdgeTide.prefab and EdgeEmber variants | Existing reweighted Tide outfit and adapted Ember head. Remaining cast and 13 NPCs retain the project skeleton. |
| Half Face Samurai Mask | World/Cast/EdgeVale1.prefab | Mounted under the head on Shadow ronin. Check clearance when the jaw opens. |
| Katana, tanto, kunai, naginata | Game Director → Weapon Prefabs | In order, Tide, Ember, Rook, Vale. WeaponArt follows the hand. The kunai and naginata use converted surfaces. |
| Henry S horse and Andrey horse | World/World.prefab and ProductionArt/Prefabs/Courser.prefab | Henry S is the riding mesh. Andrey is a static stable model because its upload lacked animation takes. The valley keeps the independently authored deer. |
| EEJANAI motions | Resources/CombatMotion.asset | Fourteen action bindings use 12 distinct imported clips. A Humanoid driver adapts them to existing rigs. Some moves, body reactions, riding, expressions and clothing motion retain game pose code. |
| Combat and HUD | Resources/StrikeBook.asset and Scripts | Nineteen strike rows with startup, active frames, recovery, reach, hitstun and blockstun. Local simulation runs at 60 Hz. Timed field guards and a stance hint accompany posture. Hit checks use range, height and facing. |
| Existing HUD | FrontDoor, Clubhouse, EdgeUI, FerryUI, MissionGuide, PlayerReview | Existing IMGUI and bindings retained. Safe-area scaling, dark panels, gold round pips, jade and red health, delayed damage bars, combo hints, fading objectives, text prompts and the region atlas are integrated. |
| Audio | Resources, Progression and ReedFerry | Project impact and bell, river ambience and eight victory lines with jaw envelopes. |

### Credits and open slots

**CREDITS.md** carries all 35 menu entries with the supplied authors, available URLs, adaptation notes and licenses. The first entry reads the developer and optional studio fields. No studio has been inferred. The source URL fields for KOBAANNI.'s mask and kaiqueroque's kunai remain empty. Check attribution links, underlying design rights for the named weapons, audio rights and package entitlements before distribution.

- WildMesh and the supplied non-commercial deer are outside the project. The other throwing-knife upload credited to rajprajapat847 contained a flat textured image and was skipped. The unused female source and absent Crow Ascend model do not appear in the credits.
- On **Game Director**, optional **teaBowl**, **riverSeal**, **guardianMedal**, **travelSatchel**, **jadeToken**, and **silkSash** have no supplied meshes. Their quests and inventory states remain usable. No substitute primitives were inserted.
- **crow**, **fox** and **koi** are reserved Game Director references with no species behaviour attached. To use existing circular flight paths, place a licensed animated bird in the landscape and assign its Transform on **VillageCast → Birds**. Distinct rigged outfits, armor parts, native horse animation takes for the second horse, additional wildlife, stealth tools, grapple, bridge, custom finishing moves and a score would require further asset and gameplay work.
- The **Ironveil → Bind licensed character and animal models** utility is optional. Keep a backup before changing a slot. Verify skinning, idle, locomotion, camera clipping and contact visually after any replacement.

## Source modules

The 51 runtime files are in **Assets/Ironveil/Scripts**. This index groups them by function while preserving the flat layout and .meta references. Multiple files extend the same RoofDuel class. Eight check and binding files are under **Assets/Ironveil/Editor**. Server simulation and tests are in **IronveilServer**. The browser socket adapter is in **Assets/Ironveil/Plugins/WebGL**.

| Module | Source |
|---|---|
| Core and scene flow | `RoofDuel.cs`, `Progression.cs`, `LegacyWorld.cs`, `SkyDeck.cs`, `MountainCourt.cs` |
| Streaming, navigation and collision | `ReachAtlas.cs`, `SceneBarrier.cs`, `ValleyMesh.cs`, `ValleyExpedition.cs`, `FerryPaths.cs` |
| Weather, light, wind and graphics | `ValleyWeather.cs`, `FrontDoor.cs`, `ReachAtlas.cs` |
| Riding and wildlife | `ValleyAnimal.cs`, `ValleyWildlife.cs` |
| Characters, animation and fitting | `Roster.cs`, `Boxer.cs`, `FaceRig.cs`, `StreetRig.cs`, `PortraitRig.cs`, `FittingRoom.cs`, `Atelier.cs`, `ProductionMotion.cs`, `StrikeClips.cs`, `WeaponArt.cs` |
| Story, merchant and quests | `VillageCast.cs`, `ValleyBuildings.cs`, `ReedFerry.cs`, `ValleyJourney.cs`, `ValleySupplies.cs`, `MissionGuide.cs`, `CourierRoute.cs`, `TeaRun.cs` |
| Patrol fights and field AI | `BlackReed.cs`, `FieldRules.cs`, `PatrolTouch.cs`, `PatrolUI.cs` |
| Versus, combat data and bot AI | `LocalArena.cs`, `StrikeBook.cs`, `ArenaRules.cs`, `VaultLantern.cs`, `ReturnCross.cs`, `TimingDrill.cs` |
| Networking and host choice | `EdgeWire.cs`, `OnlineAddress.cs`, `RoofDuel.cs` |
| HUD, controls, menus and credits | `EdgeUI.cs`, `PlayerReview.cs`, `Clubhouse.cs`, `FerryUI.cs`, `ControlsMenu.cs`, `KeyBindings.cs`, `CreditsMenu.cs` |
| Voice, impact sounds and ambience | `RoofDuel.cs`, `Progression.cs`, `ReedFerry.cs` |

## Scope remaining

The upgrade is a development build candidate. It does not include a completed photoreal cast, production body and cloth simulation, equine foot IK or ragdoll, grappling, mounted attacks, stealth chains, group AI, full companion arcs, fully modular equipment stats, adaptive audio, cinematic finishers, per-limb hitbox authoring or the full proposed attack layout. The camera uses the project's own rigs. There is no Cinemachine setup, baked lighting, baked NavMesh, ocean system, complete post-processing suite, world HLOD or verified occlusion bake. Offline and server rule changes must be balanced separately. Public hosting, accounts, ranked play, rollback, saved mid-match recovery, co-op, store signing and platform certification remain open.


## 2.0 migration
One Ronin player prefab replaces the previous 12 fighter prefabs. Retained 12 numeric save/network slots are weapon progression ranks, not separate skins. Existing residents and story systems are preserved. The previously decorative Courser mesh is now the rideable skinned mesh; the redundant stable instance is removed. BladeTerrace is an original scene added to the build list. The uploaded static meshes were not claimed to contain animation clips.
