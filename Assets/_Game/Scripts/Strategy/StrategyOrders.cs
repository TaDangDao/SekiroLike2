using System.Collections.Generic;
using SekiroLike.Campaign;
using SekiroLike.Core;
using SekiroLike.Combat;
using UnityEngine;
using static SekiroLike.UI.GameHud;

namespace SekiroLike.Strategy
{
    public partial class StrategyCommandUI
    {
        enum RtsCommandCursor
        {
            Default,
            AttackMove,
            Patrol,
            ArrowVolley
        }

        const int ControlGroupCount = 5;
        readonly List<ArmyUnitAI> selection = new List<ArmyUnitAI>();
        readonly List<ArmyUnitAI>[] controlGroups = new List<ArmyUnitAI>[ControlGroupCount];
        readonly StrategyTechState tech = new StrategyTechState();

        BattlefieldObjectives objectives;
        CampaignGameFlowController flow;
        StrategyRtsCameraController pan;
        HexBuildingPlacementController placement;
        HexBuildSlot[] navigationSlots;
        Camera view;
        RaidSpawner raids;
        BuildingController current;
        Vector3 home;
        Vector3 gate;
        Vector3 marker;
        Color markerColor = Gold;
        Vector2 press;
        bool selecting;
        bool minimapDragging;
        float markerUntil;
        string notice;
        float noticeUntil;
        StrategyPalette palette;

        RtsCommandCursor commandCursor;
        float lastUnitClickTime;
        ArmyUnitAI lastClickedUnit;
        int lastGroupTap = -1;
        float lastGroupTapTime;

        float rallyCooldownUntil;
        float volleyCooldownUntil;
        float volleyEffectUntil;
        Vector3 volleyPoint;

        float gameSpeed = 1f;
        bool started;
        UnitHealthOverlay healthOverlay;
        int tab;
        int cycleRoleIndex;
        int formation;
        string FormationName => formation == 0 ? "Khối" : formation == 1 ? "Hàng" : "Mũi nhọn";

        bool inBattle;
        bool confirmRetreat;
        bool Won => !inBattle;

        void BeginSkirmish()
        {
            if (inBattle) return;
            inBattle = true;
            objectives.ResetSiege();
            raids.enabled = true;
            raids.unitsPerWave = flow.Defending ? 4 + flow.DefenseTier : 3;
            raids.archerFrequency = flow.Defending && flow.Invader == "Thiết Ưng" ? 2 : 3;
            raids.Regroup();
            if (deployment.ActiveUnitCount == 0) Reinforce();
            Notify(flow.Defending ? flow.Invader + " tiến vào " + flow.RegionName : "Thao diễn phòng thủ   ·   Đẩy lùi 3 đợt quân");
        }

        void Reinforce()
        {
            for (int i = 0; i < 5; i++) barracks[0].Spawn(i < 2 ? 0 : i == 2 ? 1 : 2);
        }

        void EndSkirmish(bool held)
        {
            inBattle = false;
            confirmRetreat = false;
            raids.StandDown();
            raids.enabled = false;
            SetGameSpeed(1);
            RestoreGarrison();
            foreach (var soldier in deployment.Units) if (soldier != null && soldier.Alive) soldier.Stop();
            if (flow.Defending) flow.ResolveDefense(held);
            else Notify(held ? "Đã đẩy lùi cuộc tập kích" : "Đã rút khỏi thao diễn");
        }


        // Permanent facilities are rebuilt between encounters. Player-built structures stay destroyed.
        void RestoreGarrison()
        {
            foreach (var facility in flow.buildings)
                if (facility != null && !facility.IsAlive) facility.ResetStructure();
        }

        void OnDestroy()
        {
            Time.timeScale = 1f;
            palette?.Dispose();
            objectives?.Dispose();
            if (selectionRing != null) Destroy(selectionRing);
        }

        // The campaign runs this while the RTS root is inactive. Open can interrupt at any yield.
        internal System.Collections.IEnumerator WarmBattlefield(CampaignGameFlowController campaign)
        {
            yield return null;
            if (started || campaign.Mode == CampaignMode.Combat) yield break;
            var valley = Resources.LoadAsync<GameObject>("Baked/Valley");
            var entrance = Resources.LoadAsync<GameObject>("Baked/Gate");
            yield return valley;
            yield return entrance;
            if (started || campaign.Mode == CampaignMode.Combat) yield break;
            PrepareBoard(campaign);
            foreach (var building in buildings)
            {
                yield return null;
                if (started || campaign.Mode == CampaignMode.Combat) yield break;
                StrategyPalette.Preload(building);
            }

            var pools = barracks[0].unitPools;
            for (int i = 0; i < pools.Length && i < 3; i++)
            for (int count = 1; count <= (i == 1 ? 1 : 2); count++)
            {
                yield return null;
                if (started || campaign.Mode == CampaignMode.Combat) yield break;
                if (pools[i]) pools[i].WarmOne(count);
            }
        }

        void PrepareBoard(CampaignGameFlowController campaign)
        {
            if (palette != null) return;
            palette = new StrategyPalette();
            palette.Prepare(campaign.regionDetailMap, buildings[0].transform.position, siege.transform.position);
        }

        public void Open(CampaignGameFlowController campaign)
        {
            flow = campaign;
            visible = true;
            placement = flow.buildingPlacement;
            pan = flow.regionDetailCameraController;
            view = flow.regionDetailCamera;
            raids = flow.regionDetailRoot.GetComponentInChildren<RaidSpawner>();
            home = buildings[0].transform.position;
            gate = siege.transform.position;

            for (int i = 0; i < ControlGroupCount; i++)
            {
                controlGroups[i] ??= new List<ArmyUnitAI>();
            }

            if (navigationSlots != placement.slots)
            {
                navigationSlots = placement.slots;
                RefreshNavigation();
            }

            if (!started)
            {
                started = true;
                PrepareBoard(campaign);
                foreach (var b in buildings)
                {
                    if (b != null) b.canBeDemolished = false;
                    if (b == null) continue;
                    palette.Prepare(b);
                    b.OnDestroyed -= HandleBuildingDestroyed;
                    b.OnDestroyed += HandleBuildingDestroyed;
                }

                if (raids.enemyStructures != null)
                {
                    foreach (var s in raids.enemyStructures)
                    {
                        if (s == null) continue;
                        palette.Prepare(s);
                        s.OnDestroyed -= HandleEnemyStructureDestroyed;
                        s.OnDestroyed += HandleEnemyStructureDestroyed;
                    }
                }

                deployment.rallyPoint.position = home + new Vector3(9f, 0f, -4f);
                objectives = new BattlefieldObjectives(home, flow.regionDetailRoot.transform);

                raids.attackTarget.position = home + Vector3.left * 3f;
                if (!RestoreBattlefield(flow.savePrefix + ".battlefield"))
                {
                    Reinforce();
                }
            }

            if (!healthOverlay) healthOverlay = UnitHealthOverlay.Create(transform, view, deployment.Units, raids.Enemies);
            healthOverlay.enabled = true;
            palette.SetRegion(flow.RegionId);
            foreach (var b in barracks) SyncBarracksTech(b);
            foreach (var unit in deployment.Units) unit.Navigation = deployment.Navigation;
            foreach (var unit in raids.Enemies) unit.Navigation = deployment.Navigation;
            raids.StandDown();
            raids.enabled = false;
            inBattle = confirmRetreat = false;
            if (flow.Defending) BeginSkirmish();
            SetGameSpeed(1f);
            pan.Focus(home + new Vector3(-2f, 0f, -2f), 19f);
            SelectAll();
        }

        public void Close()
        {
            if (inBattle && raids != null)
            {
                raids.StandDown();
                raids.enabled = false;
                RestoreGarrison();
                inBattle = false;
            }
            visible = false;
            if (healthOverlay) healthOverlay.enabled = false;
            selecting = false;
            minimapDragging = false;
            commandCursor = RtsCommandCursor.Default;
            SetGameSpeed(1f);
            placement?.Choose(null);
        }

        void RefreshNavigation()
        {
            if (navigationSlots == null) return;
            var route = new HexRoute(navigationSlots);
            if (deployment != null) deployment.Navigation = route;
            if (raids != null) raids.Navigation = route;
            if (deployment != null)
            {
                foreach (var u in deployment.Units)
                {
                    if (u != null) u.Navigation = route;
                }
            }

            if (raids != null)
            {
                foreach (var u in raids.Enemies)
                {
                    if (u != null) u.Navigation = route;
                }
            }
        }

        void HandleBuildingDestroyed(BuildingController destroyed)
        {
            if (current == destroyed)
            {
                current = null;
                tab = 0;
            }

            if (destroyed != null && destroyed.ownerTeam == Team.Player)
            {
                Notify(NameOf(destroyed.definition.kind) + " đã bị phá hủy!");
            }

            RefreshNavigation();
        }

        void HandleEnemyStructureDestroyed(BuildingController destroyed)
        {
            if (destroyed == raids.enemyKeep)
            {
                Notify("Pháo đài Iron Gate đã sụp đổ!");
            }
            else if (destroyed != null)
            {
                Notify("Đã phá hủy " + NameOf(destroyed.definition.kind) + " địch!");
            }
        }

        void SyncBarracksTech(BarracksTrainer trainer)
        {
            if (trainer == null) return;
            trainer.TechDamageMultiplier = tech.DamageMultiplier;
            trainer.TechHealthMultiplier = tech.HealthMultiplier;
            trainer.TechTrainSpeedMultiplier = tech.TrainingSpeedMultiplier;
            if (trainer.projectilePool == null && placement != null)
            {
                trainer.projectilePool = placement.projectilePool;
            }
        }

        void SetGameSpeed(float speed)
        {
            gameSpeed = speed;
            Time.timeScale = visible ? speed : 1f;
        }

        void Update()
        {
            if (!visible || !started) return;
            palette.SetDistance(view.orthographicSize);
            selection.RemoveAll(unit => unit == null || !unit.Alive);
            for (int i = 0; i < ControlGroupCount; i++)
            {
                controlGroups[i]?.RemoveAll(unit => unit == null || !unit.Alive);
            }

            if (pan != null)
            {
                pan.SuppressEdgeScroll = selecting || minimapDragging;
            }

            if (tech.Tick(Time.deltaTime, out StrategyTechKind finishedTech))
            {
                foreach (var b in barracks) SyncBarracksTech(b);
                foreach (var u in deployment.Units)
                {
                    if (u != null && u.Alive) u.RefreshTechMultipliers(tech.DamageMultiplier, tech.HealthMultiplier);
                }

                Notify("Hoàn tất nghiên cứu: " + StrategyTechState.NameOf(finishedTech) + " cấp " + tech.GetLevel(finishedTech));
            }

            if (raids.Integrity <= 0 && inBattle)
            {
                EndSkirmish(false);
                return;
            }
            bool captured = objectives.Tick(Time.deltaTime, deployment.Units, raids.Enemies, wallet, gate,
                siege.requiredArmySize, Won, raids.enemyKeep);
            if (inBattle && (raids.Repelled || captured)) EndSkirmish(true);
        }

        void Notify(string message)
        {
            notice = message;
            noticeUntil = Time.unscaledTime + 2.8f;
        }

        void SelectAll()
        {
            selection.Clear();
            foreach (var unit in deployment.Units)
                if (unit != null && unit.Alive) selection.Add(unit);
            current = null;
            tab = 0;
            commandCursor = RtsCommandCursor.Default;
            placement.Choose(null);
        }

        void SelectIdle()
        {
            selection.Clear();
            foreach (var unit in deployment.Units)
            {
                if (unit != null && unit.Alive && !unit.HasOrder && unit.CurrentTarget == null)
                {
                    selection.Add(unit);
                }
            }

            current = null;
            tab = 0;
            Notify(selection.Count > 0 ? "Đã chọn " + selection.Count + " quân đang rảnh" : "Không có quân rảnh");
        }

        void SelectByRole(UnitRole role)
        {
            selection.Clear();
            foreach (var unit in deployment.Units)
            {
                if (unit != null && unit.Alive && unit.Role == role) selection.Add(unit);
            }

            current = null;
            tab = 0;
        }

        void CycleSelection()
        {
            if (selection.Count > 0)
            {
                UnitRole[] roles = { UnitRole.Infantry, UnitRole.Spearman, UnitRole.Archer };
                for (int step = 0; step < roles.Length; step++)
                {
                    cycleRoleIndex = (cycleRoleIndex + 1) % roles.Length;
                    int count = 0;
                    foreach (var u in deployment.Units)
                        if (u != null && u.Alive && u.Role == roles[cycleRoleIndex]) count++;
                    if (count > 0)
                    {
                        SelectByRole(roles[cycleRoleIndex]);
                        Notify("Chọn nhóm " + RoleName(roles[cycleRoleIndex]) + " (" + count + ")");
                        return;
                    }
                }
            }

            if (barracks != null && barracks.Length > 0)
            {
                for (int i = 0; i < barracks.Length; i++)
                {
                    if (barracks[i] != null && barracks[i].building != null && barracks[i].building.IsAlive)
                    {
                        SelectBuilding(barracks[i].building);
                        pan.Focus(barracks[i].transform.position);
                        return;
                    }
                }
            }
        }

        void SelectBuilding(BuildingController building)
        {
            current = building;
            if (current != null)
            {
                selection.Clear();
                tab = 2;
                commandCursor = RtsCommandCursor.Default;
            }
            else
            {
                tab = 0;
            }
        }

        void HandleControlGroupKey(int index, bool ctrl)
        {
            if (index < 0 || index >= ControlGroupCount) return;
            if (ctrl)
            {
                controlGroups[index].Clear();
                controlGroups[index].AddRange(selection);
                Notify("Đã gán nhóm [" + (index + 1) + "] (" + selection.Count + " quân)");
                return;
            }

            controlGroups[index].RemoveAll(u => u == null || !u.Alive);
            if (controlGroups[index].Count == 0)
            {
                Notify("Nhóm [" + (index + 1) + "] trống");
                return;
            }

            selection.Clear();
            selection.AddRange(controlGroups[index]);
            current = null;
            tab = 0;
            commandCursor = RtsCommandCursor.Default;

            float now = Time.unscaledTime;
            if (lastGroupTap == index && now - lastGroupTapTime < 0.35f)
            {
                FocusSelection();
            }

            lastGroupTap = index;
            lastGroupTapTime = now;
        }

        void FocusSelection()
        {
            if (selection.Count > 0)
            {
                Vector3 avg = Vector3.zero;
                for (int i = 0; i < selection.Count; i++) avg += selection[i].transform.position;
                pan.Focus(avg / selection.Count);
            }
            else if (current != null)
            {
                pan.Focus(current.transform.position);
            }
            else
            {
                pan.Focus(home);
            }
        }

        Vector2 ScreenPoint(Vector3 world)
        {
            Vector3 p = view.WorldToScreenPoint(world);
            return new Vector2(p.x, Screen.height - p.y) / Scale;
        }

        Vector3 BoardPoint(Vector2 p)
        {
            Ray ray = view.ScreenPointToRay(new Vector2(p.x * Scale, Screen.height - p.y * Scale));
            new Plane(Vector3.up, home).Raycast(ray, out float distance);
            return ray.GetPoint(distance);
        }

        static Rect Box(Vector2 a, Vector2 b)
        {
            return Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y));
        }

        void Select(Vector2 point, bool additive)
        {
            bool box = (point - press).sqrMagnitude > 36f;
            if (!additive) selection.Clear();
            current = null;
            Rect rect = Box(press, point);
            ArmyUnitAI closest = null;
            float best = 28f;
            foreach (var unit in deployment.Units)
            {
                if (unit == null || !unit.Alive) continue;
                Vector2 pos = ScreenPoint(unit.transform.position + Vector3.up);
                if (box && rect.Contains(pos) && !selection.Contains(unit)) selection.Add(unit);
                float d = Vector2.Distance(point, pos);
                if (d < best) { best = d; closest = unit; }
            }

            if (!box && closest != null)
            {
                float now = Time.unscaledTime;
                if (!additive && lastClickedUnit == closest && now - lastUnitClickTime < 0.32f)
                {
                    SelectByRole(closest.Role);
                    Notify("Chọn toàn bộ " + RoleName(closest.Role));
                    lastClickedUnit = null;
                    return;
                }

                lastClickedUnit = closest;
                lastUnitClickTime = now;
                if (additive && selection.Contains(closest)) selection.Remove(closest);
                else if (!selection.Contains(closest)) selection.Add(closest);
            }
            else if (!box)
            {
                lastClickedUnit = null;
                BuildingController picked = placement.SlotAt(BoardPoint(point))?.placedBuilding;
                if (picked == null)
                {
                    float bestBuildingDist = 44f;
                    foreach (var building in BuildingController.ActiveBuildings)
                    {
                        if (building == null || !building.isActiveAndEnabled || !building.IsAlive) continue;
                        float d = Vector2.Distance(ScreenPoint(building.transform.position + Vector3.up * 2f), point);
                        if (d < bestBuildingDist)
                        {
                            bestBuildingDist = d;
                            picked = building;
                        }
                    }
                }

                if (picked != null)
                {
                    current = picked;
                    selection.Clear();
                }
            }

            tab = current != null ? 2 : 0;
        }

        bool InsidePlayableBounds(Vector3 point)
        {
            return point.x >= pan.minBounds.x + 5f && point.x <= pan.maxBounds.x - 5f &&
                   point.z >= pan.minBounds.y + 5f && point.z <= pan.maxBounds.y - 5f;
        }

        void Send(Vector3 point, UnitOrderMode mode = UnitOrderMode.Move, Combatant focus = null, bool appendQueue = false)
        {
            if (selection.Count == 0) { Notify("Chọn quân trước khi ra lệnh"); return; }
            if (!InsidePlayableBounds(point)) return;
            Vector3 center = Vector3.zero;
            foreach (var unit in selection) center += unit.transform.position;
            Vector3 forward = point - center / selection.Count;
            forward.y = 0;
            forward = forward.sqrMagnitude > 0.1f ? forward.normalized : Vector3.forward;
            Vector3 side = Vector3.Cross(Vector3.up, forward);
            int columns = formation == 1 ? Mathf.Min(8, selection.Count) : Mathf.CeilToInt(Mathf.Sqrt(selection.Count));
            // March in ranks with ranged units behind the front line.
            int rank = 0;
            for (int row = 0; row < 2; row++)
            foreach (var soldier in selection)
            {
                if (soldier.isRanged != (row == 1)) continue;
                int width = Mathf.Min(columns, selection.Count - rank / columns * columns);
                float x = rank % columns - (width - 1) * 0.5f;
                float z = (selection.Count - 1) / columns * 0.5f - rank / columns;
                if (formation == 2)
                {
                    x = (rank + 1) / 2 * (rank % 2 == 1 ? -1 : 1);
                    z = selection.Count * 0.25f - Mathf.Abs(x);
                }
                Vector3 slotPos = focus != null ? point : point + (side * x + forward * z) * 2.35f;
                soldier.Order(slotPos, mode, focus, appendQueue);
                rank++;
            }

            marker = point;
            markerColor = mode == UnitOrderMode.AttackMove || focus != null ? Red
                : mode == UnitOrderMode.Patrol ? Jade
                : Gold;
            markerUntil = Time.unscaledTime + 1.15f;
        }

        void HandleOrders(Rect field)
        {
            Event e = Event.current;
            var point = e.mousePosition;
            if (e.type == EventType.KeyDown)
            {
                bool ctrl = e.control || e.command;
                switch (e.keyCode)
                {
                    case KeyCode.Alpha1: HandleControlGroupKey(0, ctrl); break;
                    case KeyCode.Alpha2: HandleControlGroupKey(1, ctrl); break;
                    case KeyCode.Alpha3: HandleControlGroupKey(2, ctrl); break;
                    case KeyCode.Alpha4: HandleControlGroupKey(3, ctrl); break;
                    case KeyCode.Alpha5: HandleControlGroupKey(4, ctrl); break;
                    case KeyCode.F1: SelectAll(); break;
                    case KeyCode.F2: SelectIdle(); break;
                    case KeyCode.F: FocusSelection(); break;
                    case KeyCode.Tab: CycleSelection(); break;
                    case KeyCode.Space: pan.Focus(home); break;
                    case KeyCode.Escape:
                        if (commandCursor != RtsCommandCursor.Default) commandCursor = RtsCommandCursor.Default;
                        else if (placement.Pending != null) placement.Choose(null);
                        else { tab = 0; selecting = false; }
                        break;
                    case KeyCode.V: formation = (formation + 1) % 3; Notify(FormationName); break;
                    case KeyCode.A:
                        if (selection.Count > 0)
                        {
                            commandCursor = commandCursor == RtsCommandCursor.AttackMove ? RtsCommandCursor.Default : RtsCommandCursor.AttackMove;
                            placement.Choose(null);
                        }
                        break;
                    case KeyCode.P:
                        if (selection.Count > 0)
                        {
                            commandCursor = commandCursor == RtsCommandCursor.Patrol ? RtsCommandCursor.Default : RtsCommandCursor.Patrol;
                            placement.Choose(null);
                        }
                        break;
                    case KeyCode.H: Hold(); break;
                    case KeyCode.S: StopUnits(); break;
                    case KeyCode.X: Send(deployment.rallyPoint.position, UnitOrderMode.Retreat); Notify("Rút quân về điểm tập kết"); break;
                    case KeyCode.R: TryRepairSelected(); break;
                    case KeyCode.Q: TriggerRallyCry(); break;
                    case KeyCode.G:
                        commandCursor = commandCursor == RtsCommandCursor.ArrowVolley ? RtsCommandCursor.Default : RtsCommandCursor.ArrowVolley;
                        placement.Choose(null);
                        break;
                    case KeyCode.B: tab = tab == 1 ? 0 : 1; placement.Choose(null); commandCursor = RtsCommandCursor.Default; break;
                    case KeyCode.BackQuote:
                        SetGameSpeed(gameSpeed <= 0.01f ? 1f : 0f);
                        Notify(gameSpeed <= 0.01f ? "Đã tạm dừng chiến thuật" : "Tiếp tục trận đánh");
                        break;
                    default: return;
                }

                e.Use();
            }

            bool inside = field.Contains(point) && !MiniRect.Contains(point);
            if (e.type == EventType.Repaint && placement.Pending != null)
            {
                placement.Preview(inside ? BoardPoint(point) : Vector3.one * -10000);
            }

            if (e.type == EventType.MouseDown && inside)
            {
                if (e.button == 1)
                {
                    if (placement.Pending != null) placement.Choose(null);
                    else if (commandCursor != RtsCommandCursor.Default) commandCursor = RtsCommandCursor.Default;
                    else if (current != null && current.ownerTeam == Team.Player && current.GetComponent<BarracksTrainer>() != null)
                    {
                        Vector3 rallyPos = BoardPoint(point);
                        if (InsidePlayableBounds(rallyPos))
                        {
                            current.GetComponent<BarracksTrainer>().SetRallyPoint(rallyPos);
                            marker = rallyPos;
                            markerColor = Jade;
                            markerUntil = Time.unscaledTime + 1.15f;
                            Notify("Đã đặt điểm tập kết mới");
                        }
                    }
                    else
                    {
                        ExecuteTargetOrder(point, UnitOrderMode.Move, e.shift);
                    }

                    e.Use();
                }
                else if (e.button == 0)
                {
                    if (placement.Pending != null)
                    {
                        if (!placement.PlaceAt(BoardPoint(point))) Notify("Ô không hợp lệ hoặc thiếu tài nguyên");
                        else RefreshNavigation();
                    }
                    else if (commandCursor == RtsCommandCursor.AttackMove)
                    {
                        ExecuteTargetOrder(point, UnitOrderMode.AttackMove, e.shift);
                        commandCursor = RtsCommandCursor.Default;
                    }
                    else if (commandCursor == RtsCommandCursor.Patrol)
                    {
                        ExecuteTargetOrder(point, UnitOrderMode.Patrol, e.shift);
                        commandCursor = RtsCommandCursor.Default;
                    }
                    else if (commandCursor == RtsCommandCursor.ArrowVolley)
                    {
                        if (TryCastArrowVolley(BoardPoint(point))) commandCursor = RtsCommandCursor.Default;
                    }
                    else
                    {
                        press = point;
                        selecting = true;
                    }

                    e.Use();
                }
            }

            if (selecting && e.rawType == EventType.MouseUp && e.button == 0)
            {
                selecting = false;
                if (inside) Select(point, e.shift);
            }

            if (selecting)
            {
                Rect box = Box(point, press);
                Fill(box, new Color(0.35f, 0.96f, 0.78f, 0.2f));
                Outline(box, Jade, 2f);
            }
        }

        void ExecuteTargetOrder(Vector2 screenPoint, UnitOrderMode groundMode, bool appendQueue)
        {
            Vector3 destination = BoardPoint(screenPoint);
            Combatant focus = FindEnemyAtScreenPoint(screenPoint);
            if (focus != null)
            {
                destination = focus.transform.position;
                Send(destination, UnitOrderMode.AttackTarget, focus, appendQueue);
            }
            else
            {
                Send(destination, groundMode, null, appendQueue);
            }
        }

        Combatant FindEnemyAtScreenPoint(Vector2 screenPoint)
        {
            Combatant best = null;
            float bestDist = 26f;
            foreach (var enemy in raids.Enemies)
            {
                if (enemy == null || !enemy.Alive) continue;
                float d = Vector2.Distance(screenPoint, ScreenPoint(enemy.transform.position + Vector3.up));
                if (d < bestDist)
                {
                    bestDist = d;
                    best = enemy.GetComponent<Combatant>();
                }
            }

            if (best != null) return best;

            float bestBuildingDist = 42f;
            foreach (var building in BuildingController.ActiveBuildings)
            {
                if (building == null || !building.isActiveAndEnabled || !building.IsAlive || building.ownerTeam != Team.Enemy) continue;
                float d = Vector2.Distance(screenPoint, ScreenPoint(building.transform.position + Vector3.up * 2f));
                if (d < bestBuildingDist)
                {
                    bestBuildingDist = d;
                    best = building.Combatant;
                }
            }

            return best;
        }

        void Hold()
        {
            if (selection.Count == 0) return;
            foreach (var unit in selection) unit.Order(unit.transform.position, UnitOrderMode.Hold);
            Notify("Giữ vị trí");
        }

        void StopUnits()
        {
            if (selection.Count == 0) return;
            foreach (var unit in selection) unit.Stop();
            Notify("Dừng lệnh");
        }

        void SetSelectionStance(UnitStance stance)
        {
            foreach (var unit in selection) unit.SetStance(stance);
            Notify("Thế trận: " + StanceName(stance));
        }

        void TryRepairSelected()
        {
            if (current == null || current.ownerTeam != Team.Player) return;
            if (!current.IsDamaged) { Notify("Công trình đang nguyên vẹn"); return; }
            if (!current.TryRepair()) Notify("Thiếu Gỗ/Đá để sửa chữa");
            else Notify("Đã sửa chữa " + NameOf(current.definition.kind));
        }

        void TriggerRallyCry()
        {
            if (Time.time < rallyCooldownUntil)
            {
                Notify("Hiệu lệnh hồi sau " + Mathf.CeilToInt(rallyCooldownUntil - Time.time) + "s");
                return;
            }

            int affected = 0;
            foreach (var unit in deployment.Units)
            {
                if (unit == null || !unit.Alive) continue;
                unit.ApplyRallyBuff(10f, 1.3f, 1.25f);
                unit.GetComponent<HealthComponent>()?.Heal(unit.GetComponent<HealthComponent>().maxHealth * 0.25f);
                CombatVfxService.Play(HitResult.Parried, unit.transform.position + Vector3.up, Vector3.up);
                affected++;
            }

            if (affected == 0) { Notify("Chưa có quân trên chiến trường"); return; }
            rallyCooldownUntil = Time.time + 25f;
            Notify("Hiệu lệnh xung trận! +" + affected + " quân được cường hóa");
        }

        bool TryCastArrowVolley(Vector3 point)
        {
            if (Time.time < volleyCooldownUntil)
            {
                Notify("Mưa tên hồi sau " + Mathf.CeilToInt(volleyCooldownUntil - Time.time) + "s");
                return false;
            }

            if (!InsidePlayableBounds(point)) return false;
            volleyCooldownUntil = Time.time + 28f;
            volleyPoint = point;
            volleyEffectUntil = Time.time + 1.1f;

            int hits = 0;
            const float radiusSqr = 6.5f * 6.5f;
            foreach (var enemy in raids.Enemies)
            {
                if (enemy == null || !enemy.Alive) continue;
                if ((enemy.transform.position - point).sqrMagnitude <= radiusSqr)
                {
                    var target = enemy.GetComponent<Combatant>();
                    if (target != null)
                    {
                        var dmg = new DamageData(42f, 35f, 0.35f, false, null, Vector3.down, enemy.transform.position + Vector3.up, true);
                        HitResult res = target.ReceiveHit(dmg);
                        CombatVfxService.Play(res, enemy.transform.position + Vector3.up, Vector3.up);
                        hits++;
                    }
                }
            }

            foreach (var building in BuildingController.ActiveBuildings)
            {
                if (building == null || !building.IsAlive || building.ownerTeam != Team.Enemy || building.Combatant == null) continue;
                if ((building.transform.position - point).sqrMagnitude <= radiusSqr)
                {
                    var dmg = new DamageData(45f, 0f, 0f, false, null, Vector3.down, building.transform.position + Vector3.up * 2f, true);
                    HitResult res = building.Combatant.ReceiveHit(dmg);
                    CombatVfxService.Play(res, building.transform.position + Vector3.up * 2f, Vector3.up);
                    hits++;
                }
            }

            marker = point;
            markerColor = Red;
            markerUntil = Time.unscaledTime + 1.1f;
            Notify(hits > 0 ? "Mưa tên trúng " + hits + " mục tiêu!" : "Mưa tên đã rơi xuống mục tiêu");
            return true;
        }

        static string RoleName(UnitRole role)
        {
            switch (role)
            {
                case UnitRole.Infantry: return "Kiếm Khiên";
                case UnitRole.Spearman: return "Thương Binh";
                case UnitRole.Archer: return "Cung Thủ";
                default: return role.ToString();
            }
        }

        static string StanceName(UnitStance stance)
        {
            switch (stance)
            {
                case UnitStance.Aggressive: return "Chủ động";
                case UnitStance.Defensive: return "Phòng thủ";
                case UnitStance.StandGround: return "Cố thủ";
                default: return stance.ToString();
            }
        }

        static void Outline(Rect rect, Color color, float thickness)
        {
            Fill(new Rect(rect.x, rect.y, rect.width, thickness), color);
            Fill(new Rect(rect.x, rect.yMax - thickness, rect.width, thickness), color);
            Fill(new Rect(rect.x, rect.y, thickness, rect.height), color);
            Fill(new Rect(rect.xMax - thickness, rect.y, thickness, rect.height), color);
        }
    }
}
