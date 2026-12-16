# Strategy Expansion

## Playable Loop

Ashen Keep is the capital. Each of the seven other regions has a different commander. Select a region on the illustrated map or in the list, then choose **Đấu tướng**. Winning the duel grants ownership and 120 gold. A defeat or F10 returns to the map without granting the region.

An invasion can target any conquered province. The next raid favors the most recently captured region. Only campaign and RTS time counts. A warning on the map, a flashing marker, and a reinforcement button name the target. Respond within 120 seconds. The response timer stops when the defense starts.

Repel three waves, destroy the enemy keep, or hold the enemy camp with three soldiers for eight seconds. Successful defense awards 180 gold and 100 wood. Missing the deadline, losing the headquarters, or surrendering returns that province to enemy control. Challenge its commander to reclaim it. The capital cannot be lost.

## Playing an RTS region

The campaign shares its garrison, resources, base layout and economy across regions. **Thao diễn** starts a practice attack in a peaceful region. Practice uses the current army and resources and leaves territorial ownership unchanged.

| Action | Controls |
| --- | --- |
| Select | Click, drag a box, Shift to change selection, double-click for a role, F1 for all, F2 for idle troops |
| Command groups | Ctrl + 1–5 assigns, 1–5 selects, double-tap to focus |
| Move and attack | Right-click terrain to move or an enemy to focus. Shift queues orders. A then left-click advances while fighting. V changes formation |
| Manage units | P patrols, H holds, S stops, X retreats, Q rallies and G targets an arrow volley |
| Build and train | B opens construction. Select a barracks to recruit, right-click the ground to set its rally point. R repairs a selected building |
| Camera | Arrow keys, middle drag, edge scrolling or the minimap. Scroll to zoom. Space centers the base. F focuses the selection |

Secure a resource post for four seconds to gain three units of its resource per second. Upgrading buildings and constructing farms increases available population.

The game saves surviving troops, buildings, paid queues, research, upgrade progress and controlled posts when returning to the map. The response timer survives a save. Leaving the game during a defense restarts the waves on re-entry. Legacy campaigns retain their capital, earned Iron Gate ownership and economy. The six formerly free regions become enemy territory.

## Combat controls

Q toggles target lock, Tab cycles targets, left mouse attacks, right mouse guards, left Ctrl dodges and R triggers the equipped combat art. The gamepad east button also dodges. Opening the combat scene directly without a pending challenge starts free exploration.

## Generate The Content

Run either Unity menu:

- `SekiroLike > Build Combat Prototype Scene` rebuilds the combat scene and the strategy expansion together.
- Open `SekiroLike_StrategyCampaign` before running `SekiroLike > Build Strategy Expansion In Active Scene`. It replaces the `StrategyExpansion` root in the campaign scene.

Generated content:

- Data: `Assets/_Game/Strategy`
- Building, unit, and projectile prefabs: `Assets/_Game/Prefabs/Strategy`
- Combat particle prefabs: `Assets/_Game/Prefabs/VFX`
- Campaign flow scripts: `Assets/_Game/Scripts/Campaign`
- Visual polish source assets: `Assets/Model3D/HexagonKit` and `Assets/Model3D/TowerDefense`
- Shared atlas materials: `Assets/_Game/Materials/MAT_HexagonKit_Atlas.mat` and `Assets/_Game/Materials/MAT_TowerDefense_Atlas.mat`
- The world map displays `Assets/_Game/Strategy/Resources/CampaignAtlas.png` in IMGUI. Keep the 861 x 864 image uncompressed, point filtered and in sRGB. If the artwork changes, check the hex spacing in `CampaignAtlasGrid` and the landmark previews in `CampaignMapPanel`.
- The 19 x 17 province coordinates in `WorldMapRegion.provinceCells` supply region ownership for the illustrated hexes. Each visible hex maps to the nearest playable cell, including over the six detail obstacles. Selection and borders use the same lookup. The map camera skips the legacy 3D board.
- Click a region on the map or use the region list. Scroll to zoom at the pointer, drag or use WASD to pan, and click the zoom percentage to reset. Choosing from the list also resets the view.
- HexagonKit and TowerDefense atlas textures are imported as crisp palette textures: no mipmaps, point filtering, and uncompressed. Their generated shared materials use Unlit shaders so the colors match the demo assets instead of being desaturated by scene lighting.
- Region detail bases include prebuilt `HexBuildSlot` cells. `HexBuildingPlacementController` lets the player choose a building from the buy palette, pay with the existing `ResourceWallet`, click an empty hex slot, and place the matching prefab. New barracks/towers/producers are wired back into training, defense, resource production, and upgrade UI after placement.
- Build slot overlays are hidden while idle and only light up on hover/valid placement/blocked placement, preventing the top-down RTS view from looking blurred by a transparent grid sheet.
- Building options support 1-3 hex footprints. Town Hall reserves 3 adjacent hexes, Farm and Barracks reserve 2, and Guard Tower reserves 1. The runtime placement preview highlights the whole footprint and blocks placement if any required hex is occupied.
- The detail view still uses the 19 x 17 HexagonKit terrain. Owned regions show the full base when `showFullDetailTerrainForOwnedRegions` is enabled. Otherwise, the selected province limits the visible cells.
- `RegionDetailMapController` exposes playable slots to `HexBuildingPlacementController` and `HexRoute`. The angled RTS camera uses a ground plane for orders and placement previews.
- `StrategyExpansionAutoRunner` can rebuild the strategy scene automatically when `Temp/codex_run_strategy_builder.flag` exists. This is useful when the Unity project is already open and batchmode cannot open a second instance.

## Grid Integration

The strategy module does not own placement and can be connected to any grid implementation. The repository did not contain grid/building placement scripts when this module was added.

For a grid-placed building prefab:

1. Use one of the generated building prefabs or add `BuildingController` and `HealthComponent` to an existing prefab.
2. Put every upgrade appearance under the prefab and assign them to `levelVisuals` in level order.
3. Assign a `BuildingDefinition` asset and the faction `ResourceWallet` after placement.
4. Add the matching feature component: `ResourceProducer`, `BarracksTrainer`, or `DefenseTower`.
5. For barracks/towers, inject the prepared unit/projectile `PrefabPool` instead of constructing runtime objects.

`BuildingController.TryUpgrade()` is the public upgrade entry point, so a grid selection UI can call it without depending on the prototype IMGUI panel.

## Prefab And Pool Rules

- Building upgrades only activate a visual already stored in the prefab.
- Units, projectiles, and combat VFX come from generated prefabs.
- Pools create instances on the first request for each slot. The configured size still limits simultaneous rentals unless growth is enabled.
- Construction slots share one mesh and one material. Preview colors use a MaterialPropertyBlock. The perimeter is a single runtime mesh and the minimap caches the static terrain.
- A full Barracks pool pauses completed training until an instance becomes available, preserving the player's paid unit.
- Imported FBX set dressing is instantiated only by the editor builder and has colliders stripped so visual polish does not change runtime physics.

## Main Runtime Types

- `CampaignGameFlowController`: main menu, save/continue, mode switching, HUD, and territory completion.
- `CampaignWorldMapController`: drag pan, zoom, and region click routing for the world map camera.
- `WorldMapRegion` stores cell coordinates, ownership, the linked territory and combat challenge data. The atlas handles selection visuals.
- `BattlefieldObjectives` computes garrison progress, contested resource posts and their income independently of IMGUI.
- `CombatSceneController` initializes exploration or the selected duel. The combat scene has its own VFX pools and no strategy board.
- `ResourceWallet`: atomic resource transactions.
- `BuildingDefinition`: ScriptableObject tuning for three upgrade levels.
- `BuildingController`: upgrade state and prebuilt visual switching.
- `ResourceProducer`: level-scaled passive income.
- `BarracksTrainer`: paid queue and pooled unit deployment.
- `ArmyUnitAI` / `ArmyDeploymentController`: rally, combat, and assault orders.
- `DefenseTower` / `DefenseProjectile`: non-allocating target scans and pooled shots.
- `StrategyOrders`, `StrategyHud` and `StrategySave` implement selection, raid defense, area control, command UI and persistence on `StrategyCommandUI`.
- `BossSiegeEncounter` provides the siege location and minimum garrison. `CampaignCombatSceneBridge` handles the separate duel scene.
- `TerritoryController`: ownership, rewards, and expansion unlocks.
- `CombatVfxService`: result-aware pooled hit/block/deflect/parry/deathblow particles.
