# SekiroLike

Unity 6 prototype for a Sekiro-inspired combat game.

Main documentation:

- Setup guide: `Docs/PROJECT_SETUP.md`
- Codebase guide: `Docs/CODEBASE_GUIDE.md`
- Strategy expansion: `Docs/STRATEGY_EXPANSION.md`
- Graphics settings, environment baking and profiling in Vietnamese — [Hiệu năng](Docs/PERFORMANCE.md)
- [Đấu boss, Issen và né phản xạ](Docs/DUEL_COMBAT.md)
- [Chỉnh cảnh phim và chữ kết trận](Docs/DUEL_CUTSCENES.md)

Quick start:

1. Open this folder in Unity `6000.0.51f1`.
2. Wait for script compilation.
3. Open `Assets/_Game/Scenes/SekiroLike_StrategyCampaign.unity`.
4. Press Play and choose the graphics tier on the main menu.
5. Start or continue the campaign. Select an owned province for RTS or challenge a commander to enter a duel.

Important gameplay systems:

- main menu, continue/new game flow, campaign world map, and region selection
- three-level building upgrades, economy, unit training, raids, and tower defense
- enemy region challenge into a Sekiro boss duel and territory capture
- pooled prefab combat particles for hit, block, deflect, parry, and deathblow feedback
- posture and deathblow combat
- parry and deflect
- lock-on
- grapple traversal
- swimming
- item inventory
- skill tree
- weapon swapping
- boss phases
- fast travel points
- abyss death volumes
- three-area map progression with underground return route
