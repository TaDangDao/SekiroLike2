# SekiroLike Codebase Guide

## Clean Code Policy

This project uses explanatory comments for intent, parameters, state transitions, and non-obvious math.

The project intentionally does not comment every single line. Line-by-line comments usually repeat syntax, make code harder to scan, and become stale when logic changes. Instead, scripts should follow this rule:

- Comment every class with its gameplay responsibility.
- Comment every public method with what it does and when it should be called.
- Comment private methods when they contain gameplay rules, timing, movement math, combat resolution, or scene generation.
- Comment important calculations, especially movement, timing, normalized values, and damage formulas.
- Do not comment obvious assignments unless they protect a non-obvious invariant.

## Runtime Folder Responsibilities

### `Assets/_Game/Scripts/AI`

Enemy behavior.

- `BaseEnemyAI`: simple enemy chase and melee attack loop.
- `BossEnemyAI`: phase-based boss controller with melee combos, ranged strikes, and lightning reversal attacks.

### `Assets/_Game/Scripts/Camera`

Camera movement.

- `ThirdPersonCamera`: follows the player, rotates from look input, and reframes during lock-on.

### `Assets/_Game/Scripts/Combat`

Combat contact and targeting.

- `Hitbox`: temporary attack volume that sends `DamageData`.
- `Hurtbox`: receives hitbox trigger events for a `Combatant`.
- `Targetable`: exposes lock-on target points.
- `GrapplePoint`: marks valid grapple anchors and optional mantle landing points.

### `Assets/_Game/Scripts/Core`

Shared combat state and animation.

- `Combatant`: owns team, block, parry, posture-break, deathblow, and invulnerability state.
- `HealthComponent`: health, healing, forced kill, and death events.
- `PostureComponent`: posture damage, delayed recovery, and posture break events.
- `DamageData`: immutable hit payload.
- `CharacterAnimatorBridge`: decouples gameplay code from concrete Animator Controller state names.
- `Team`: team ownership enum.
- `HitResult`: combat outcome enum.

### `Assets/_Game/Scripts/Environment`

World systems.

- `WaterVolume`: swimming trigger.
- `DayNightCycle`: time-of-day lighting and fog.
- `TorchLightFlicker`: procedural point-light flicker.
- `AbyssKillVolume`: lethal fall trigger.
- `AreaTeleportTrigger`: scripted area transition.
- `BossProgressionGate`: route gate opened by boss deaths.
- `FastTravelPoint`: unlockable travel idol.
- `FastTravelSystem`: travel menu and teleport controller.

### `Assets/_Game/Scripts/Inventory`

Items and pickups.

- `ItemDefinition`: serializable item data.
- `InventoryItemStack`: item plus quantity.
- `PlayerInventory`: item ownership, selection, and item effects.
- `ItemPickup`: trigger pickup.

### `Assets/_Game/Scripts/NPC`

Dialogue and interaction.

- `NpcDialogue`: lines and story role data.
- `PlayerInteraction`: finds current talk candidate.
- `DialogueUI`: displays dialogue.

### `Assets/_Game/Scripts/Player`

Player-facing gameplay.

- `PlayerInputHandler`: reads keyboard, mouse, and gamepad input.
- `PlayerMovement`: CharacterController movement, jumping, swimming, and external scripted movement.
- `PlayerCombat`: combo attacks, parry windows, combat arts, items shortcuts, and deathblow sequence.
- `PlayerSpecialDefense`: lightning reversal.
- `GrapplingHookController`: grapple point selection and pull/mantle movement.
- `LockOnController`: target lock and target switching.

### `Assets/_Game/Scripts/Skills`

Combat art progression.

- `CombatSkillId`: stable skill ids.
- `SkillDefinition`: skill cost, timing, animation, and damage tuning.
- `PlayerSkillTree`: unlocks, skill points, and equipped combat art.

### `Assets/_Game/Scripts/UI`

Prototype UI.

- `DebugCombatUI`: health/posture bars, lock-on data, world labels, prompts.
- `PlayerProgressionUI`: inventory, skill tree, weapon display, death/reset screen.
- `TutorialPopupSystem`: story/tutorial popups and combat warnings.
- `TutorialTrigger`: one-shot tutorial trigger volume.

### `Assets/_Game/Scripts/Weapons`

Weapon equipment.

- `WeaponCategory`: weapon family enum.
- `WeaponProfile`: model, controller, socket offsets, and combat multipliers.
- `PlayerWeaponController`: equips weapon model and swaps Animator Controller.

### `Assets/_Game/Scripts/Strategy`

Prefab-first base building and conquest gameplay.

- `ResourceWallet`: owns gold, wood, food, and stone transactions.
- `BuildingDefinition`: ScriptableObject levels for cost, health, income, training, defense, and population.
- `BuildingController`: upgrades without runtime visual construction.
- `ResourceProducer`: grants level-scaled passive resources.
- `BarracksTrainer`: queues units and rents them from a fixed prefab pool.
- `ArmyUnitAI`: order movement and lightweight army combat.
- `ArmyDeploymentController`: rally and assault commands.
- `DefenseTower` and `DefenseProjectile`: non-allocating scans and pooled defense shots.
- `BossSiegeEncounter`: turns army arrival into a player-versus-boss duel.
- `TerritoryController`: capture rewards and expansion activation.
- `RaidSpawner`: sends pooled enemy waves at the player base.
- `StrategyCommandUI`: prototype command surface for the vertical slice.

### Prefab Pooling And Combat VFX

- `PrefabPool` owns fixed reusable unit, projectile, and VFX instances.
- `CombatVfxService` maps `HitResult` to distinct particle prefabs.
- `Hitbox` emits the resolved result after block/deflect/parry rules, so feedback matches combat outcome.

### `Assets/_Game/Scripts/Editor`

Editor-only generation.

- `PrototypeSceneBuilder`: creates the prototype scene, materials, animator controllers, map blockout, NPCs, bosses, pickups, travel points, and prefabs.
- `StrategyExpansionBuilder`: creates strategy ScriptableObjects, three-level building prefabs, pooled actors/effects, and the conquest vertical slice.

`PrototypeSceneBuilder` is intentionally editor-only. Runtime scripts should not depend on it.

## Current Technical Debt

### `PrototypeSceneBuilder` Is Too Large

This file is the main remaining non-clean part of the codebase. It contains scene layout, material creation, character creation, boss data, animation controller generation, and route setup.

Recommended future split:

- `PrototypeMaterialsBuilder`
- `PrototypeAnimatorBuilder`
- `PrototypeCharacterFactory`
- `PrototypeBossFactory`
- `PrototypeMapBuilder`
- `PrototypeInteractionBuilder`
- `PrototypePrefabSaver`

This should be done in a separate refactor pass after gameplay stabilizes, because a large split can easily break scene generation.

### IMGUI UI Is Prototype-Only

`OnGUI` is fast for prototyping but not ideal for final UI.

Recommended future direction:

- Convert `DebugCombatUI` to UI Toolkit or uGUI.
- Keep `PlayerProgressionUI` logic but move rendering to UI prefabs.
- Keep runtime systems decoupled from UI rendering.

### Data Should Become ScriptableObjects

Current data is mostly inline C# for speed.

Recommended future ScriptableObjects:

- boss patterns
- skill definitions
- weapon profiles
- item definitions
- dialogue trees
- fast travel point metadata

## Refactor Safety Rules

1. Keep public inspector fields stable unless you also update the scene builder.
2. Preserve Animator state names expected by `CharacterAnimatorBridge`.
3. Preserve trigger tag/component assumptions:
   - player detection usually uses `PlayerMovement`
   - combat detection usually uses `Combatant`
4. Do not move generated assets manually; update `PrototypeSceneBuilder` instead.
5. After refactoring, run:

```powershell
dotnet build Assembly-CSharp.csproj /p:UseSharedCompilation=false
dotnet build Assembly-CSharp-Editor.csproj /p:UseSharedCompilation=false
```

6. Then run Unity menu:

```text
SekiroLike > Build Combat Prototype Scene
```

7. Test at least:

- movement and run animation
- lock-on
- grapple across abyss
- parry/deflect
- posture break and deathblow
- inventory item use
- skill tree unlock/equip
- weapon swap
- fast travel
- abyss death
- boss gates
- Area 3 to underground teleport

## Naming Conventions

- Namespaces use `SekiroLike.<Area>`.
- MonoBehaviour classes use PascalCase.
- Public inspector fields use camelCase because Unity serializes fields directly.
- Private fields use camelCase.
- Methods use PascalCase when public and PascalCase/camelCase Unity lifecycle style according to Unity conventions.
- Stable ids use lowercase snake_case strings, for example `area_1_shrine`.

## Commenting Examples

Good:

```csharp
// distance is clamped so the player stops in front of the victim instead of overlapping the capsule.
float moveDistance = Mathf.Min(distance - stopDistance, approachSpeed * Time.deltaTime);
```

Bad:

```csharp
// Add one to i.
i++;
```

The first explains intent and a collision rule. The second repeats syntax and should not be added.
