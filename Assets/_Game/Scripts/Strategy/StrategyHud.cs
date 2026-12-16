using System.Collections.Generic;
using SekiroLike.Core;
using UnityEngine;
using static SekiroLike.UI.GameHud;

namespace SekiroLike.Strategy
{
    public partial class StrategyCommandUI
    {
        static readonly string[] ResourcesVi = { "Vàng", "Gỗ", "Lương", "Đá" };
        static readonly string[] ResourcesShort = { "V", "G", "L", "Đ" };
        static Rect MiniRect => new Rect(14, Height - 208, 244, 194);
        readonly int[] incomePerMinute = new int[4];
        readonly List<int> queueBuffer = new List<int>(8);

        static string NameOf(BuildingKind kind)
        {
            switch (kind)
            {
                case BuildingKind.TownHall: return "Đại bản doanh";
                case BuildingKind.Barracks: return "Doanh trại";
                case BuildingKind.GuardTower: return "Tháp canh";
                case BuildingKind.Farm: return "Nông trại";
                case BuildingKind.LumberMill: return "Xưởng gỗ";
                case BuildingKind.Quarry: return "Mỏ đá";
                case BuildingKind.Wall: return "Tường thành";
                default: return kind.ToString();
            }
        }

        readonly Dictionary<(int, int, int, int), string> prices = new Dictionary<(int, int, int, int), string>();

        string Cost(ResourceAmount[] costs)
        {
            if (costs == null || costs.Length == 0) return string.Empty;
            int gold = 0, food = 0, wood = 0, stone = 0;
            foreach (var amount in costs)
            {
                switch (amount.kind)
                {
                    case ResourceKind.Gold: gold += amount.amount; break;
                    case ResourceKind.Wood: wood += amount.amount; break;
                    case ResourceKind.Food: food += amount.amount; break;
                    case ResourceKind.Stone: stone += amount.amount; break;
                }
            }
            var key = (gold, wood, food, stone);
            if (prices.TryGetValue(key, out string cached)) return cached;
            string result = "";
            foreach (var cost in costs)
            {
                if (cost.amount <= 0) continue;
                result += (result.Length > 0 ? " " : "") + cost.amount + ResourcesShort[(int)cost.kind];
            }

            prices.Add(key, result);
            return result;
        }

        void RefreshIncomeRates()
        {
            for (int i = 0; i < 4; i++) incomePerMinute[i] = 0;
            for (int i = 0; i < BuildingController.ActiveBuildings.Count; i++)
            {
                var b = BuildingController.ActiveBuildings[i];
                if (b == null || !b.isActiveAndEnabled || !b.IsAlive || b.ownerTeam != Team.Player || b.IsUpgrading) continue;
                var stats = b.CurrentStats;
                if (stats == null || stats.productionPerMinute == null) continue;
                foreach (var rate in stats.productionPerMinute)
                {
                    incomePerMinute[(int)rate.kind] += rate.amount;
                }
            }

            if (objectives != null)
            {
                foreach (var post in objectives.Posts)
                {
                    if (post.progress >= 1f) incomePerMinute[(int)post.resource] += 180;
                }
            }
        }

        void OnGUI()
        {
            if (!visible || !started) return;
            if (Event.current.type == EventType.Repaint) RefreshIncomeRates();
            Matrix4x4 before = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(Scale, Scale, 1));
            Rect field = new Rect(0, 66, Width, Height - 246);
            bool failed = confirmRetreat;
            if (flow.Invasion && !flow.Defending && !failed)
            {
                if (Button(new Rect(Width / 2 - 238, 74, 476, 42), flow.Alert + "   ·   Tiếp viện", true))
                {
                    flow.RespondToInvasion();
                    GUI.matrix = before;
                    return;
                }
                field.yMin = 118;
            }
            if (!failed) HandleOrders(field);
            bool previousEnabled = GUI.enabled;
            GUI.enabled = previousEnabled && !failed;
            if (Event.current.type == EventType.Repaint) DrawBoard();
            DrawTop();
            DrawOrders();
            DrawMini();
            GUI.enabled = previousEnabled;
            if (failed)
            {
                Rect panel = new Rect(Width / 2 - 220, Height / 2 - 75, 440, 150);
                Fill(panel, Ink);
                Outline(panel, Red, 2f);
                Text(new Rect(panel.x, panel.y + 12, 440, 48), "Rút lui sẽ mất vùng này", 23, Red, true, TextAnchor.MiddleCenter);
                if (Button(new Rect(panel.x + 18, panel.y + 76, 194, 52), "Tiếp tục", true))
                {
                    confirmRetreat = false;
                    SetGameSpeed(1f);
                }
                if (Button(new Rect(panel.x + 228, panel.y + 76, 194, 52), "Rút quân")) EndSkirmish(false);
            }

            GUI.matrix = before;
        }

        void DrawTop()
        {
            Fill(new Rect(0, 0, Width, 66), Ink);
            Fill(new Rect(0, 64, Width, 2), Gold);
            Text(new Rect(18, 0, 184, 64), flow.RegionName, 21, Paper, true);

            for (int i = 0; i < 4; i++)
            {
                float x = 206 + 118 * i;
                int rate = incomePerMinute[i];
                Text(new Rect(x, 5, 114, 20), ResourcesVi[i] + (rate > 0 ? " +" + rate + "/p" : ""), 13, Muted);
                Text(new Rect(x, 26, 114, 32), wallet.Get((ResourceKind)i).ToString(), 22, Gold, true);
            }

            int queuedPop = 0;
            if (barracks != null)
            {
                foreach (var b in barracks)
                    if (b != null) queuedPop += b.QueuedPopulationCost();
            }

            string popText = "Quân " + deployment.UsedPopulation + (queuedPop > 0 ? "(+" + queuedPop + ")" : "") + "/" + deployment.MaxPopulation;
            Text(new Rect(682, 0, 150, 64), popText, 17, deployment.UsedPopulation >= deployment.MaxPopulation ? Gold : Paper, true);
            Text(new Rect(834, 0, 134, 64), "Căn cứ " + raids.Integrity + "%", 17, raids.Integrity > 35 ? Jade : Red, true);

            if (Won)
            {
                if (Button(new Rect(970, 11, 172, 42), "Thao diễn", true, "Bắt đầu giao tranh")) BeginSkirmish();
            }
            else
            {
                string next = raids.FinalWave ? "Còn " + raids.Attackers + " địch" :
                    "Đợt " + Mathf.Min(3, raids.Wave + 1) + "/3 · " + Mathf.CeilToInt(raids.Countdown) + "s";
                if (Button(new Rect(970, 11, 172, 42), next, false, raids.FinalWave ? "Đợt cuối" : "Bấm gọi đợt") && !raids.FinalWave)
                {
                    raids.TriggerNextWaveEarly();
                    Notify("Đã phát lệnh khiêu chiến đợt tiếp theo");
                }
            }

            if (Button(new Rect(1152, 13, 36, 38), "||", gameSpeed <= 0.01f)) SetGameSpeed(gameSpeed <= 0.01f ? 1f : 0f);
            if (Button(new Rect(1191, 13, 36, 38), "1x", Mathf.Abs(gameSpeed - 1f) < 0.05f)) SetGameSpeed(1f);
            if (Button(new Rect(1230, 13, 36, 38), "2x", gameSpeed > 1.5f)) SetGameSpeed(2f);

            if (Button(new Rect(Width - 164, 11, 150, 42), flow.Defending ? "Rút quân" : "Về bản đồ"))
            {
                if (flow.Defending) { confirmRetreat = true; SetGameSpeed(0); }
                else flow.ReturnFromRegion();
            }
        }

        void DrawBoard()
        {
            for (int i = 0; i < BuildingController.ActiveBuildings.Count; i++)
            {
                BuildingController b = BuildingController.ActiveBuildings[i];
                if (b == null || !b.isActiveAndEnabled || !b.IsAlive) continue;
                float height = b.definition.kind switch
                {
                    BuildingKind.TownHall => 8.5f + 2 * b.currentLevel,
                    BuildingKind.GuardTower => b.currentLevel == 0 ? 6 : 8,
                    _ => b.currentLevel == 0 ? 4 : 6
                };
                Vector2 p = ScreenPoint(b.transform.position + Vector3.up * height);
                bool enemy = b.ownerTeam == Team.Enemy;
                bool hovered = Vector2.Distance(Event.current.mousePosition, ScreenPoint(b.transform.position + Vector3.up * 2)) < 30f;
                bool showTag = current == b || b.IsUpgrading || hovered || (b.IsDamaged || enemy) && view.orthographicSize < 26f;
                if (showTag)
                {
                    Color c = enemy ? Red : b.IsUpgrading ? Gold : b.IsDamaged ? new Color(1f, 0.72f, 0.3f) : Gold;
                    float barVal = b.IsUpgrading ? b.UpgradeProgress : b.HealthNormalized;
                    Tag(p, NameOf(b.definition.kind) + " " + b.LevelNumber, c, barVal);
                }

                else if (enemy || b.IsDamaged)
                    Bar(new Rect(p.x-21, p.y-8, 42, 8), b.HealthNormalized, enemy ? Red : Jade);

                if (current == b)
                {
                    var tower = b.GetComponent<DefenseTower>();
                    if (tower != null && tower.CurrentRange > 0f)
                    {
                        DrawWorldCircle(b.transform.position + Vector3.up * 0.25f, tower.CurrentRange, new Color(0.35f, 0.92f, 1f, 0.75f), 28);
                    }
                }

                if (current == b && b.ownerTeam == Team.Player)
                {
                    var trainer = b.GetComponent<BarracksTrainer>();
                    if (trainer != null)
                    {
                        Vector2 start = ScreenPoint(b.transform.position + Vector3.up * 0.5f);
                        Vector2 rally = ScreenPoint(trainer.RallyPoint);
                        DrawScreenLine(start, rally, Jade, 2f);
                        Fill(new Rect(rally.x - 5, rally.y - 5, 10, 10), Jade);
                    }
                }
            }

            foreach (var post in objectives.Posts)
            {
                Tag(ScreenPoint(post.point + Vector3.up * 4.3f), post.label + (post.progress >= 1f ? " +180/p" : ""), post.progress >= 1f ? Jade : Paper, post.progress);
            }

            if (!Won) Tag(ScreenPoint(gate) + Vector2.up * 56,
                "Trại địch  " + objectives.Occupying + "/" + siege.requiredArmySize, Red, objectives.Capture);

            foreach (var unit in selection) DrawSelection(unit);

            if (Time.time < volleyEffectUntil)
            {
                DrawWorldCircle(volleyPoint + Vector3.up * 0.2f, 6.5f, Red, 24);
            }

            if (Time.unscaledTime < markerUntil)
            {
                var p = ScreenPoint(marker);
                Fill(new Rect(p.x - 14, p.y - 2, 28, 4), markerColor);
                Fill(new Rect(p.x - 2, p.y - 14, 4, 28), markerColor);
                Outline(new Rect(p.x - 10, p.y - 10, 20, 20), markerColor, 1.5f);
            }
        }

        void DrawWorldCircle(Vector3 center, float radius, Color color, int segments)
        {
            Vector2 prev = Vector2.zero;
            for (int i = 0; i <= segments; i++)
            {
                float angle = (i / (float)segments) * Mathf.PI * 2f;
                Vector3 world = center + new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);
                Vector2 curr = ScreenPoint(world);
                if (i > 0) DrawScreenLine(prev, curr, color, 2f);
                prev = curr;
            }
        }

        static void DrawScreenLine(Vector2 a, Vector2 b, Color color, float width)
        {
            Vector2 delta = b - a;
            float len = delta.magnitude;
            if (len < 1f) return;
            float angle = Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg;
            Matrix4x4 before = GUI.matrix;
            GUI.matrix = before * Matrix4x4.TRS(a, Quaternion.Euler(0, 0, angle), Vector3.one);
            Fill(new Rect(0, -width * 0.5f, len, width), color);
            GUI.matrix = before;
        }

        static void Tag(Vector2 p, string label, Color color, float value)
        {
            float w = Mathf.Max(64f, label.Length * 8.6f + 21f);
            var rect = new Rect(p.x - w * 0.5f, p.y - 32, w, 25);
            Fill(rect, Ink);
            Text(rect, label, 14, color, true, TextAnchor.MiddleCenter);
            if (value > 0) Bar(new Rect(rect.x, rect.yMax, w, 7), value, color);
        }

        Texture2D selectionRing;

        static Texture2D CreateRing()
        {
            var tex = new Texture2D(64, 64, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[64 * 64];
            for (int y = 0; y < 64; y++)
            for (int x = 0; x < 64; x++)
            {
                float radius = new Vector2(x - 31.5f, y - 31.5f).magnitude;
                float outline = Mathf.Clamp01(2.7f - Mathf.Abs(radius - 28.5f));
                pixels[x + 64 * y] = new Color(1, 1, 1, Mathf.Max(outline, 0.16f * Mathf.Clamp01(28 - radius)));
            }
            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            return tex;
        }

        void DrawSelection(ArmyUnitAI unit)
        {
            if (unit == null || !unit.Alive) return;
            Vector2 foot = ScreenPoint(unit.transform.position + Vector3.up * 0.1f);
            if (selectionRing == null) selectionRing = CreateRing();
            float size = Mathf.Clamp(830f / view.orthographicSize, 24, 64);
            GUI.DrawTexture(new Rect(foot.x - size / 2, foot.y - size * 0.34f, size, size * 0.68f),
                selectionRing, ScaleMode.StretchToFill, true, 0, Gold, 0, 0);
            if (unit.HasOrder && unit.CurrentTarget == null)
            {
                DrawScreenLine(foot, ScreenPoint(unit.Waypoint), new Color(1f, 0.85f, 0.35f, 0.45f), 1.5f);
            }
            else if (unit.CurrentTarget != null)
            {
                DrawScreenLine(foot, ScreenPoint(unit.CurrentTarget.transform.position), new Color(1f, 0.38f, 0.32f, 0.6f), 1.5f);
            }
        }

        Vector2 MiniPoint(Vector3 p)
        {
            return MiniRect.position + Vector2.Scale(MiniRect.size, new Vector2(
                Mathf.InverseLerp(pan.minBounds.x, pan.maxBounds.x, p.x),
                Mathf.InverseLerp(pan.maxBounds.y, pan.minBounds.y, p.z)));
        }

        void Dot(Vector3 world, Color color, float size)
        {
            Vector2 p = MiniPoint(world);
            Fill(new Rect(p.x - size / 2, p.y - size / 2, size, size), color);
        }

        void DrawMini()
        {
            Rect r = MiniRect;
            Fill(new Rect(r.x - 4, r.y - 4, r.width + 8, r.height + 8), Ink);
            Fill(r, Slate);
            if (Event.current.type == EventType.Repaint)
            {
                palette.DrawMini(r, pan.minBounds, pan.maxBounds);
                Fill(r, new Color(.02f, .11f, .16f, .45f));
                foreach (var post in objectives.Posts) Dot(post.point, post.progress >= 1f ? Jade : Gold, 8);
                for (int i = 0; i < BuildingController.ActiveBuildings.Count; i++)
                {
                    var b = BuildingController.ActiveBuildings[i];
                    if (b == null || !b.IsAlive) continue;
                    Color c = b.ownerTeam == Team.Enemy ? Red : Jade;
                    Dot(b.transform.position, c, b.definition.kind == BuildingKind.TownHall ? 11 : 7);
                    if (b.ownerTeam == Team.Player && Time.unscaledTime - b.LastDamagedTime < 4f && Mathf.Sin(Time.unscaledTime * 12f) > 0f)
                    {
                        Vector2 mp = MiniPoint(b.transform.position);
                        Outline(new Rect(mp.x - 7, mp.y - 7, 14, 14), Red, 2f);
                    }
                }

                Dot(gate, Won ? Jade : Red, 10);
                foreach (var unit in deployment.Units)
                    if (unit != null && unit.Alive) Dot(unit.transform.position, selection.Contains(unit) ? Gold : Paper, 5);
                foreach (var unit in raids.Enemies)
                    if (unit != null && unit.Alive) Dot(unit.transform.position, Red, 6);

                Rect box = Box(MiniPoint(BoardPoint(Vector2.zero)), MiniPoint(BoardPoint(new Vector2(Width, Height))));
                box = Rect.MinMaxRect(
                    Mathf.Clamp(box.xMin, r.xMin, r.xMax),
                    Mathf.Clamp(box.yMin, r.yMin, r.yMax),
                    Mathf.Clamp(box.xMax, r.xMin, r.xMax),
                    Mathf.Clamp(box.yMax, r.yMin, r.yMax));
                Fill(box, new Color(1, 1, 1, 0.12f));
                Outline(box, Paper, 1.5f);
            }

            var e = Event.current;
            if (GUI.enabled && r.Contains(e.mousePosition) && e.type == EventType.MouseDown)
            {
                if (e.button == 0)
                {
                    minimapDragging = true;
                    FocusFromMinimap(r, e.mousePosition);
                }
                else if (e.button == 1)
                {
                    Vector3 point = MinimapWorldPoint(r, e.mousePosition);
                    Send(point, commandCursor == RtsCommandCursor.AttackMove ? UnitOrderMode.AttackMove : UnitOrderMode.Move);
                    commandCursor = RtsCommandCursor.Default;
                }

                e.Use();
            }
            else if (minimapDragging && e.type == EventType.MouseDrag && e.button == 0)
            {
                FocusFromMinimap(r, e.mousePosition);
                e.Use();
            }
            else if (minimapDragging && e.rawType == EventType.MouseUp && e.button == 0)
            {
                minimapDragging = false;
            }
        }

        Vector3 MinimapWorldPoint(Rect r, Vector2 mouse)
        {
            Vector2 uv = Rect.PointToNormalized(r, mouse);
            return new Vector3(
                Mathf.Lerp(pan.minBounds.x, pan.maxBounds.x, uv.x),
                home.y,
                Mathf.Lerp(pan.maxBounds.y, pan.minBounds.y, uv.y));
        }

        void FocusFromMinimap(Rect r, Vector2 mouse)
        {
            pan.Focus(MinimapWorldPoint(r, mouse));
        }

        void DrawOrders()
        {
            float y = Height - 180;
            Fill(new Rect(0, y, Width, 180), Ink);
            Fill(new Rect(0, y, Width, 2), Gold);

            string objective = Won ? "Chọn Thao diễn để giao tranh   ·   V đổi đội hình   ·   Shift nối lệnh"
                : (flow.Defending ? flow.Invader : "Thao diễn") + "   ·   Chặn 3 đợt hoặc giữ trại địch 8 giây";
            if (Time.unscaledTime < noticeUntil) objective = notice;
            else if (placement.Pending != null) objective = "Chọn ô xây " + NameOf(placement.Pending.kind) + "   ·   Chuột phải để hủy";
            else if (commandCursor == RtsCommandCursor.AttackMove) objective = "CHẾ ĐỘ TẤN CÔNG TIẾN [A]: Bấm chuột trái hoặc phải lên mục tiêu";
            else if (commandCursor == RtsCommandCursor.Patrol) objective = "CHẾ ĐỘ TUẦN TRA [P]: Bấm chọn điểm tuần tra";
            else if (commandCursor == RtsCommandCursor.ArrowVolley) objective = "MƯA TÊN [G]: Bấm vào khu vực địch để phóng tên";

            Text(new Rect(272, y + 5, 595, 32), objective, 17, commandCursor != RtsCommandCursor.Default ? Red : Gold, true);

            // Commander Abilities
            float rallyRem = Mathf.Max(0f, rallyCooldownUntil - Time.time);
            if (Button(new Rect(875, y + 6, 134, 30), rallyRem > 0.1f ? "Hiệu lệnh " + Mathf.CeilToInt(rallyRem) + "s" : "Hiệu lệnh [Q]", rallyRem <= 0.1f))
                TriggerRallyCry();

            float volleyRem = Mathf.Max(0f, volleyCooldownUntil - Time.time);
            if (Button(new Rect(1015, y + 6, 128, 30), volleyRem > 0.1f ? "Mưa tên " + Mathf.CeilToInt(volleyRem) + "s" : "Mưa tên [G]", commandCursor == RtsCommandCursor.ArrowVolley))
            {
                commandCursor = commandCursor == RtsCommandCursor.ArrowVolley ? RtsCommandCursor.Default : RtsCommandCursor.ArrowVolley;
                placement.Choose(null);
            }

            // Control Group Quick Pills
            for (int g = 0; g < ControlGroupCount; g++)
            {
                int count = controlGroups[g] != null ? controlGroups[g].Count : 0;
                if (Button(new Rect(1154 + g * 54, y + 6, 50, 30), (g + 1) + ":" + count, count > 0))
                {
                    HandleControlGroupKey(g, false);
                }
            }

            // Left Tabs
            if (Button(new Rect(272, y + 46, 138, 40), "Quân · " + selection.Count, tab == 0)) SelectAll();
            if (Button(new Rect(272, y + 91, 138, 40), "Xây dựng [B]", tab == 1)) { tab = 1; placement.Choose(null); commandCursor = RtsCommandCursor.Default; }
            if (current == null && Button(new Rect(272, y + 136, 138, 36), FormationName + " [V]")) formation = (formation + 1) % 3;
            if (current != null && Button(new Rect(272, y + 136, 138, 36), "Công trình", tab == 2)) tab = 2;

            if (tab == 1)
            {
                DrawBuildTab(y);
                return;
            }

            if (tab == 2 && current != null)
            {
                DrawBuildingTab(y);
                return;
            }

            DrawArmyTab(y);
        }

        void DrawBuildTab(float y)
        {
            int count = placement.options.Length;
            float areaX = 422f;
            float areaW = Width - areaX - 14f;
            float step = areaW / Mathf.Max(1, count);
            for (int i = 0; i < count; i++)
            {
                var option = placement.options[i];
                Rect btn = new Rect(areaX + i * step, y + 46, step - 8f, 124f);
                if (Button(btn, NameOf(option.kind), placement.Pending == option, Cost(option.buildCost)))
                {
                    placement.Choose(placement.Pending == option ? null : option);
                }
            }
        }

        void DrawBuildingTab(float y)
        {
            bool isPlayer = current.ownerTeam == Team.Player;
            string header = NameOf(current.definition.kind) + " · Cấp " + current.LevelNumber + (isPlayer ? "" : " (Địch)");
            Text(new Rect(422, y + 46, 290, 30), header, 19, isPlayer ? Paper : Red, true);
            Bar(new Rect(422, y + 78, 280, 14), current.HealthNormalized, isPlayer ? Jade : Red);
            if (current.Health != null)
            {
                Text(new Rect(422, y + 94, 280, 24), "Sinh lực: " + Mathf.CeilToInt(current.Health.CurrentHealth) + " / " + Mathf.CeilToInt(current.Health.maxHealth), 14, Muted);
            }

            if (!isPlayer)
            {
                Text(new Rect(422, y + 124, 460, 32), "Công trình địch — chọn quân và chuột phải để công phá.", 15, Muted);
                return;
            }

            // Repair & Upgrade & Demolish controls on right/bottom
            if (current.IsDamaged)
            {
                if (Button(new Rect(422, y + 122, 136, 48), "Sửa [R]", false, Cost(current.GetRepairCost())))
                    TryRepairSelected();
            }

            if (current.IsUpgrading)
            {
                Bar(new Rect(566, y + 124, 140, 18), current.UpgradeProgress, Gold);
                if (Button(new Rect(566, y + 146, 140, 24), "Hủy nâng", false))
                {
                    current.TryCancelUpgrade();
                    Notify("Đã hủy nâng cấp & hoàn tài nguyên");
                }
            }
            else if (!current.IsMaxLevel)
            {
                if (Button(new Rect(566, y + 122, 140, 48), "Nâng cấp", true, Cost(current.definition.GetLevel(current.currentLevel + 1).upgradeCost)))
                {
                    if (!current.TryUpgrade()) Notify("Chưa đủ tài nguyên nâng cấp");
                }
            }
            else
            {
                Text(new Rect(566, y + 126, 140, 38), "Cấp tối đa", 16, Jade, true, TextAnchor.MiddleCenter);
            }

            if (current.canBeDemolished && current.definition.kind != BuildingKind.TownHall)
            {
                if (Button(new Rect(714, y + 122, 92, 48), "Phá bỏ", false, "Hoàn 50%"))
                {
                    if (current.TryDemolish())
                    {
                        current = null;
                        tab = 0;
                        RefreshNavigation();
                        Notify("Đã tháo dỡ công trình");
                        return;
                    }
                }
            }

            var trainer = current.GetComponent<BarracksTrainer>();
            if (trainer != null)
            {
                DrawBarracksControls(trainer, y, 818);
                return;
            }

            if (current.definition.kind == BuildingKind.TownHall)
            {
                DrawTechControls(y, 720);
                return;
            }

            var tower = current.GetComponent<DefenseTower>();
            if (tower != null && current.CurrentStats != null)
            {
                Text(new Rect(825, y + 48, 380, 30), "Sát thương: " + current.CurrentStats.towerDamage + "  ·  Tầm bắn: " + current.CurrentStats.towerRange, 16, Paper);
                Text(new Rect(825, y + 82, 420, 28), "Vòng tầm bắn hiển thị trên bản đồ khi chọn tháp.", 14, Muted);
            }
            else if (current.CurrentStats != null && current.CurrentStats.productionPerMinute != null && current.CurrentStats.productionPerMinute.Length > 0)
            {
                string prod = "";
                foreach (var p in current.CurrentStats.productionPerMinute)
                    prod += (prod.Length > 0 ? "  ·  " : "") + "+" + p.amount + " " + ResourcesVi[(int)p.kind] + "/phút";
                Text(new Rect(825, y + 48, 480, 30), "Sản lượng: " + prod, 16, Jade);
                if (current.CurrentStats.populationBonus > 0)
                    Text(new Rect(825, y + 82, 380, 28), "Sức chứa quân: +" + current.CurrentStats.populationBonus, 15, Gold);
            }
        }

        void DrawBarracksControls(BarracksTrainer trainer, float y, float startX)
        {
            int unitCount = trainer.units != null ? Mathf.Min(3, trainer.units.Length) : 0;
            float btnW = 132f;
            for (int i = 0; i < unitCount; i++)
            {
                var u = trainer.units[i];
                if (u == null) continue;
                if (Button(new Rect(startX + i * (btnW + 8), y + 46, btnW, 66), u.displayName, false, Cost(u.trainingCost)))
                {
                    TryTrainUnit(trainer, i);
                }
            }

            trainer.CopyQueue(queueBuffer);
            Text(new Rect(startX, y + 118, 95, 22), "Hàng chờ:", 14, Muted);
            Bar(new Rect(startX, y + 144, 92, 10), trainer.TrainingProgress, Jade);
            for (int q = 0; q < trainer.maxQueueSize; q++)
            {
                Rect slotRect = new Rect(startX + 102 + q * 62, y + 118, 56, 48);
                if (q < queueBuffer.Count)
                {
                    int idx = queueBuffer[q];
                    string shortLbl = trainer.units[idx] != null ? trainer.units[idx].shortLabel : "?";
                    if (Button(slotRect, shortLbl, q == 0, "Hủy"))
                    {
                        trainer.CancelAt(q);
                    }
                }
                else
                {
                    Fill(slotRect, Slate);
                    Text(slotRect, "-", 14, Muted, false, TextAnchor.MiddleCenter);
                }
            }

            Text(new Rect(startX + 416, y + 122, 195, 44), "Chuột phải lên bản đồ để đặt điểm tập kết.", 13, Muted);
        }

        void DrawTechControls(float y, float startX)
        {
            StrategyTechKind[] kinds = { StrategyTechKind.WeaponForging, StrategyTechKind.IronArmor, StrategyTechKind.RapidTraining };
            for (int i = 0; i < kinds.Length; i++)
            {
                StrategyTechKind kind = kinds[i];
                int lvl = tech.GetLevel(kind);
                bool active = tech.ActiveResearch == kind;
                bool maxed = tech.IsMaxed(kind);
                string title = StrategyTechState.NameOf(kind) + " " + lvl + "/3";
                string hint = maxed ? "Tối đa" : active ? "Đang nghiên cứu" : Cost(tech.CostForNext(kind));
                Rect r = new Rect(startX + i * 234, y + 46, 224, 72);
                if (Button(r, title, active, hint) && !maxed && !active)
                {
                    if (!tech.TryStart(kind, wallet)) Notify("Đang bận hoặc thiếu tài nguyên nghiên cứu");
                }

                if (active) Bar(new Rect(r.x, r.yMax + 4, r.width, 10), tech.Progress, Gold);
                else Text(new Rect(r.x, r.yMax + 2, r.width, 22), StrategyTechState.SummaryOf(kind), 13, Muted, false, TextAnchor.MiddleCenter);
            }
        }

        void DrawArmyTab(float y)
        {
            if (selection.Count > 0)
            {
                // Selection summary + unit portrait grid
                int maxCards = Mathf.Min(10, selection.Count);
                for (int i = 0; i < maxCards; i++)
                {
                    var u = selection[i];
                    float cx = 422 + (i % 5) * 86;
                    float cy = y + 46 + (i / 5) * 44;
                    Rect card = new Rect(cx, cy, 80, 38);
                    if (Button(card, u.Definition != null ? u.Definition.shortLabel : "Quân", false))
                    {
                        selection.Clear();
                        selection.Add(u);
                        return;
                    }

                    Bar(new Rect(cx + 4, cy + 29, 72, 6), u.Vitality, Jade);
                }

                // Stance toggles
                UnitStance currentStance = selection[0].Stance;
                if (Button(new Rect(422, y + 136, 138, 36), "Chủ động", currentStance == UnitStance.Aggressive)) SetSelectionStance(UnitStance.Aggressive);
                if (Button(new Rect(566, y + 136, 138, 36), "Phòng thủ", currentStance == UnitStance.Defensive)) SetSelectionStance(UnitStance.Defensive);
                if (Button(new Rect(710, y + 136, 138, 36), "Cố thủ", currentStance == UnitStance.StandGround)) SetSelectionStance(UnitStance.StandGround);

                // 2x3 RTS Orders Grid
                float ox = 862f;
                float bw = (Width - ox - 16f - 16f) / 3f;
                if (Button(new Rect(ox, y + 46, bw, 58), "Tấn công tiến", commandCursor == RtsCommandCursor.AttackMove, "Phím A"))
                    commandCursor = commandCursor == RtsCommandCursor.AttackMove ? RtsCommandCursor.Default : RtsCommandCursor.AttackMove;
                if (Button(new Rect(ox + bw + 8, y + 46, bw, 58), "Tuần tra", commandCursor == RtsCommandCursor.Patrol, "Phím P"))
                    commandCursor = commandCursor == RtsCommandCursor.Patrol ? RtsCommandCursor.Default : RtsCommandCursor.Patrol;
                if (Button(new Rect(ox + (bw + 8) * 2, y + 46, bw, 58), "Giữ vị trí", false, "Phím H"))
                    Hold();

                if (Button(new Rect(ox, y + 112, bw, 58), "Dừng lại", false, "Phím S"))
                    StopUnits();
                if (Button(new Rect(ox + bw + 8, y + 112, bw, 58), "Rút lui", false, "Phím X"))
                    Send(deployment.rallyPoint.position, UnitOrderMode.Retreat);
                if (Button(new Rect(ox + (bw + 8) * 2, y + 112, bw, 58), Won ? "Thao diễn" : "Đánh trại", true, "Tấn công"))
                {
                    if (Won) BeginSkirmish();
                    Send(gate, UnitOrderMode.AttackMove);
                    pan.Focus(gate);
                }

                return;
            }

            // No units selected: Quick Train + Selection shortcuts
            BarracksTrainer trainer = barracks != null && barracks.Length > 0 ? barracks[0] : null;
            if (trainer != null && trainer.units != null)
            {
                int unitCount = Mathf.Min(3, trainer.units.Length);
                for (int i = 0; i < unitCount; i++)
                {
                    var u = trainer.units[i];
                    if (u == null) continue;
                    if (Button(new Rect(422 + i * 150, y + 46, 142, 108), "Tuyển " + u.shortLabel, false, Cost(u.trainingCost)))
                    {
                        TryTrainUnit(trainer, i);
                    }

                    if (i == 0) Bar(new Rect(422, y + 158, 142, 10), trainer.TrainingProgress, Jade);
                }
            }

            if (Button(new Rect(880, y + 46, 170, 124), "Chọn tất cả", false, "F1")) SelectAll();
            if (Button(new Rect(1058, y + 46, 170, 124), "Quân rảnh", false, "F2")) SelectIdle();
            if (Button(new Rect(1236, y + 46, Width - 1250, 124), "Tiến quân", true, "Trại địch"))
            {
                SelectAll();
                if (Won) BeginSkirmish();
                Send(gate, UnitOrderMode.AttackMove);
                pan.Focus(gate);
            }
        }

        void TryTrainUnit(BarracksTrainer trainer, int unitIndex)
        {
            if (trainer == null || trainer.units == null || unitIndex < 0 || unitIndex >= trainer.units.Length) return;
            var def = trainer.units[unitIndex];
            int popCost = def != null ? def.populationCost : 1;
            int queuedPop = 0;
            foreach (var b in barracks)
                if (b != null) queuedPop += b.QueuedPopulationCost();

            if (deployment.UsedPopulation + queuedPop + popCost > deployment.MaxPopulation)
            {
                Notify("Đã đạt giới hạn dân số — xây thêm Nông trại");
                return;
            }

            if (trainer.unitPools == null || unitIndex >= trainer.unitPools.Length || trainer.unitPools[unitIndex] == null)
            {
                Notify("Chưa cấu hình hồ đơn vị");
                return;
            }

            if (!trainer.QueueUnit(unitIndex))
            {
                Notify("Thiếu tài nguyên hoặc hàng chờ đã đầy");
            }
            else
            {
                Notify("Đang huấn luyện " + def.displayName);
            }
        }
    }
}
