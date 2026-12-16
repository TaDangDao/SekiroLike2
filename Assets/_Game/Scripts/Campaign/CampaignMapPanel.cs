using System.Collections.Generic;
using SekiroLike.Inventory;
using SekiroLike.Strategy;
using UnityEngine;

namespace SekiroLike.Campaign
{
    public partial class CampaignGameFlowController
    {
        static readonly Color Ink = new Color32(14, 29, 35, 255);
        static readonly Color Slate = new Color32(29, 49, 56, 255);
        static readonly Color Gold = new Color32(247, 205, 112, 255);
        static readonly Color Paper = new Color32(245, 242, 222, 255);
        static readonly Color Muted = new Color32(163, 190, 189, 255);
        static readonly Color Jade = new Color32(113, 223, 181, 255);
        static readonly Color Vermilion = new Color32(255, 127, 96, 255);
        readonly Dictionary<int, GUIStyle> atlasStyles = new Dictionary<int, GUIStyle>();
        float savedUntil;
        Vector2 inventoryScroll;

        static void Fill(Rect rect, Color color)
        {
            GUI.DrawTexture(rect, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, color, 0, 0);
        }

        void Caption(Rect rect, string text, int size, Color color, TextAnchor alignment = TextAnchor.MiddleLeft, bool bold = false)
        {
            if (!atlasStyles.TryGetValue(size, out GUIStyle style))
            {
                style = new GUIStyle(GUI.skin.label) { fontSize = size, padding = new RectOffset(), wordWrap = false };
                atlasStyles.Add(size, style);
            }
            style.alignment = alignment;
            style.normal.textColor = color;
            style.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            GUI.Label(rect, text, style);
        }

        bool MapButton(Rect rect, string label, bool primary = false)
        {
            bool hover = rect.Contains(Event.current.mousePosition) && GUI.enabled;
            Color color = primary ? Gold : Slate;
            Fill(rect, hover ? Color.Lerp(color, Color.white, 0.16f) : color);
            Caption(rect, label, 20, primary ? Ink : Paper, TextAnchor.MiddleCenter, true);
            return GUI.Button(rect, GUIContent.none, GUIStyle.none);
        }

        static readonly string[] stockNames = { "Vàng", "Gỗ", "Lương", "Đá" };
        bool confirmNew;
        void DrawMainMenu()
        {
            var before = GUI.matrix;
            float scale = Mathf.Min(Screen.width / 1440f, Screen.height / 810f);
            GUI.matrix = Matrix4x4.TRS(new Vector3((Screen.width - 1440 * scale) / 2, (Screen.height - 810 * scale) / 2), Quaternion.identity, Vector3.one * scale);
            Fill(new Rect(92, 57, 1256, 696), Ink);
            Fill(new Rect(92, 57, 1256, 4), Gold);
            GUI.DrawTexture(new Rect(108, 77, 656, 660), worldMap.Atlas, ScaleMode.ScaleToFit);
            Caption(new Rect(815, 109, 480, 30), "SEKIROLIKE     /     CHIẾN DỊCH", 18, Gold, TextAnchor.MiddleLeft, true);
            Caption(new Rect(812, 161, 520, 80), "Bảy miền tranh bá", 49, Paper, TextAnchor.MiddleLeft, true);
            Caption(new Rect(816, 251, 495, 38), "Đấu tướng để mở đất. Điều quân giữ thành.", 22, Jade);
            bool saved = HasSave();
            var labels = stockNames;
            for (int i = 0; i < labels.Length; i++)
            {
                float x = 816 + i * 124;
                Fill(new Rect(x, 327, 115, 86), Slate);
                var kind = (ResourceKind)i;
                int stock = saved ? PlayerPrefs.GetInt(SaveKey("resource." + kind), wallet.Get(kind)) : wallet.Get(kind);
                Caption(new Rect(x + 13, 336, 100, 24), labels[i], 17, Muted);
                Caption(new Rect(x + 13, 361, 100, 40), stock.ToString(), 26, Gold, TextAnchor.MiddleLeft, true);
            }
            Caption(new Rect(816, 450, 510, 38), confirmNew ? "Chiến dịch mới sẽ thay thế bản lưu hiện tại." :
                saved ? "Tiếp tục từ bản lưu trên máy" : "Khởi đầu tại Ashen Keep", 20, confirmNew ? Vermilion : Paper);
            if (MapButton(new Rect(816, 510, 488, 68), confirmNew ? "Xác nhận chơi mới" : saved ? "Tiếp tục chiến dịch" : "Bắt đầu chiến dịch", true))
            {
                if (saved && !confirmNew) ContinueGame();
                else StartNewGame();
                confirmNew = false;
            }
            if (saved && MapButton(new Rect(816, 591, 488, 57), confirmNew ? "Quay lại" : "Chiến dịch mới")) confirmNew = !confirmNew;
            Caption(new Rect(816, 668, 120, 54), "Đồ họa", 20, Muted);
            if (MapButton(new Rect(937, 668, 117, 54), "Thấp", GameGraphics.Tier == 0)) GameGraphics.Select(0);
            if (MapButton(new Rect(1062, 668, 117, 54), "Vừa", GameGraphics.Tier == 1)) GameGraphics.Select(1);
            if (MapButton(new Rect(1187, 668, 117, 54), "Cao", GameGraphics.Tier == 2)) GameGraphics.Select(2);
            GUI.matrix = before;
        }

        void DrawMapBackdrop()
        {
            if (worldMap == null || worldMap.Atlas == null) return;
            var screen = new Rect(0, 0, Screen.width, Screen.height);
            GUI.DrawTexture(screen, worldMap.Atlas, ScaleMode.ScaleAndCrop);
            Fill(screen, new Color(0.02f, 0.08f, 0.11f, 0.65f));
        }

        void DrawWorldMapPanel()
        {
            if (worldMap == null || worldMap.Atlas == null) return;
            // Keep one coordinate system for the texture, input and controls at any resolution.
            Matrix4x4 original = GUI.matrix;
            float width = worldMap.Atlas.width;
            float height = worldMap.Atlas.height;
            const float side = 308f;
            const float gap = 28f;
            float layoutWidth = width + 2 * (side + gap);
            float scale = Mathf.Min(Screen.width / (layoutWidth + 48), Screen.height / (height + 40));
            Vector2 margin = (new Vector2(Screen.width, Screen.height) - new Vector2(layoutWidth, height) * scale) / 2;
            GUI.matrix = Matrix4x4.TRS(margin, Quaternion.identity, new Vector3(scale, scale, 1));
            Rect map = new Rect(side + gap, 0, width, height);
            Fill(new Rect(map.x - 2, -2, width + 4, height + 4), Gold);
            worldMap.DrawMap(map, selectedRegion, sceneTransition != null && sceneTransition.IsRunning);
            if (front.UnderAttack)
            {
                var point = worldMap.Project(Landmark(front.target)) + map.position;
                if (map.Contains(point))
                {
                    point.y = Mathf.Clamp(point.y, 85, map.height - 20);
                    float pulse = 18 + 5 * Mathf.Sin(Time.unscaledTime * 6);
                    Fill(new Rect(point.x - pulse, point.y - 58 - pulse, pulse * 2, pulse * 2), Vermilion);
                    Caption(new Rect(point.x - 18, point.y - 76, 36, 36), "!", 26, Ink, TextAnchor.MiddleCenter, true);
                }
            }
            DrawRegionList(side);
            GUI.BeginGroup(new Rect(map.xMax + gap, 0, side, height));
            DrawRegionInfo(side);
            GUI.EndGroup();
            if (!front.UnderAttack && !string.IsNullOrEmpty(front.report))
            {
                Rect report = new Rect(map.x + 86, map.yMax - 61, map.width - 172, 45);
                Fill(report, Ink);
                Caption(report, front.report, 19, Gold, TextAnchor.MiddleCenter, true);
            }
            GUI.matrix = original;
        }

        void DrawRegionList(float width)
        {
            Caption(new Rect(0, 4, width, 28), "CHIẾN DỊCH", 17, Gold, TextAnchor.MiddleLeft, true);
            Caption(new Rect(0, 39, width, 54), "Bản đồ thế giới", 36, Paper, TextAnchor.MiddleLeft, true);
            Caption(new Rect(0, 107, width, 32), "Đã chiếm " + CountOwnedRegions() + " / " + CountPlayableRegions() + " vùng", 20, Muted);
            Fill(new Rect(0, 159, width, 2), Slate);

            int index = 0;
            foreach (WorldMapRegion region in regions)
            {
                if (region == null) continue;
                float y = 187 + index++ * 67;
                Rect row = new Rect(0, y, width, 57);
                bool active = selectedRegion == region;
                bool hover = region == worldMap.Hovered || row.Contains(Event.current.mousePosition);
                if (IsTarget(region)) Fill(row, new Color32(113, 40, 32, 255));
                else if (active || hover) Fill(row, active ? Slate : Color.Lerp(Ink, Slate, 0.65f));
                if (active) Fill(new Rect(0, y, 4, row.height), Gold);
                Fill(new Rect(20, y + 23, 11, 11), IsTarget(region) ? Vermilion : region.IsPlayerOwned ? Jade : Muted);
                Caption(new Rect(48, y, width - 48, row.height), region.displayName + (IsTarget(region) ? "   !" : ""), 20, active ? Gold : region.IsPlayerOwned ? Paper : Muted, TextAnchor.MiddleLeft, active);
                if (GUI.Button(row, GUIContent.none, GUIStyle.none))
                {
                    worldMap.SetZoom(1);
                    worldMap.SelectRegion(region);
                }
            }

            Fill(new Rect(0, 739, width, 2), Slate);
            if (MapButton(new Rect(0, 749, width, 46), "Sân luyện   ·   Training Ground")) OpenTrainingGround();
            if (MapButton(new Rect(0, 804, 64, 56), "−")) worldMap.SetZoom(worldMap.Zoom / 1.25f);
            if (MapButton(new Rect(74, 804, width - 148, 56), Mathf.RoundToInt(worldMap.Zoom * 100) + "%"))
                worldMap.SetZoom(1);
            if (MapButton(new Rect(width - 64, 804, 64, 56), "+")) worldMap.SetZoom(worldMap.Zoom * 1.25f);
        }

        // Focal points of the illustrated landmarks, in source pixels.
        static Vector2 Landmark(string id)
        {
            switch (id)
            {
                case "home_keep": return new Vector2(430, 590);
                case "iron_gate": return new Vector2(347, 390);
                case "storm_highlands": return new Vector2(390, 100);
                case "frost_pass": return new Vector2(54, 72);
                case "western_forest": return new Vector2(160, 391);
                case "desert_march": return new Vector2(772, 565);
                case "eastern_shoals": return new Vector2(753, 140);
                case "southern_coast": return new Vector2(361, 751);
                default: return new Vector2(430, 432);
            }
        }

        void DrawRegionInfo(float width)
        {
            if (selectedRegion == null) return;
            bool owned = selectedRegion.IsPlayerOwned;
            Color status = owned && !IsTarget(selectedRegion) ? Jade : Vermilion;
            Caption(new Rect(0, 4, width, 28), "VÙNG ĐANG CHỌN", 17, Gold, TextAnchor.MiddleLeft, true);
            Caption(new Rect(0, 39, width, 54), selectedRegion.displayName, 30, Paper, TextAnchor.MiddleLeft, true);
            Caption(new Rect(0, 107, width, 32), IsTarget(selectedRegion) ? "Đang bị tấn công" : owned ? "Đã kiểm soát" : "Trấn thủ   ·   " + CampaignFront.CommanderName(selectedRegion.regionId), 20, status);

            Texture2D atlas = worldMap.Atlas;
            Vector2 p = Landmark(selectedRegion.regionId);
            float x = Mathf.Clamp(p.x - 77, 0, atlas.width - 154);
            float y = Mathf.Clamp(p.y - 44, 0, atlas.height - 88);
            GUI.DrawTextureWithTexCoords(new Rect(0, 159, width, 176), atlas,
                new Rect(x / atlas.width, 1 - (y + 88) / atlas.height, 154f / atlas.width, 88f / atlas.height));

            Rect action = new Rect(0, 355, width, 60);
            if (owned)
            {
                if (MapButton(action, IsTarget(selectedRegion) ? "Phòng thủ ngay   ·   RTS" : "Điều quân   ·   RTS", true)) EnterSelectedRegionDetail();
            }
            else if (selectedRegion.HasCombatChallenge)
            {
                if (MapButton(action, "Đấu tướng   ·   1 vs 1", true)) ChallengeSelectedRegion();
            }
            else Caption(action, "Chưa thể thách đấu", 20, Muted);

            Caption(new Rect(0, 457, width, 32), inventoryOpen ? "KHO ĐỒ" : "TÀI NGUYÊN", 17, Gold, TextAnchor.MiddleLeft, true);
            Fill(new Rect(0, 505, width, 2), Slate);
            if (inventoryOpen)
            {
                if (inventory == null || inventory.Items.Count == 0)
                    Caption(new Rect(0, 520, width, 40), "Kho đồ trống", 20, Muted);
                else
                {
                    inventoryScroll = GUI.BeginScrollView(new Rect(0, 520, width, 200), inventoryScroll,
                        new Rect(0, 0, width - 20, inventory.Items.Count * 32));
                    for (int i = 0; i < inventory.Items.Count; i++)
                    {
                        InventoryItemStack stack = inventory.Items[i];
                        if (stack == null || stack.item == null) continue;
                        Caption(new Rect(0, 32 * i, width - 20, 32), stack.item.displayName + "  × " + stack.quantity, 19, Paper);
                    }
                    GUI.EndScrollView();
                }
            }
            else
            {
                DrawStock(517, "Vàng", wallet != null ? wallet.Get(ResourceKind.Gold) : 0);
                DrawStock(557, "Gỗ", wallet != null ? wallet.Get(ResourceKind.Wood) : 0);
                DrawStock(597, "Lương thực", wallet != null ? wallet.Get(ResourceKind.Food) : 0);
                DrawStock(637, "Đá", wallet != null ? wallet.Get(ResourceKind.Stone) : 0);
                DrawStock(677, "Quân sẵn sàng", PlayerPrefs.GetInt(SaveKey("battlefield.count"), 5));
            }

            if (front.UnderAttack)
            {
                var warning = new Rect(0, 720, width, 80);
                Fill(warning, new Color32(140, 43, 31, 255));
                Caption(new Rect(8, 725, width - 16, 29), front.faction + " đánh " + RegionById(front.target)?.displayName, 16, Paper, TextAnchor.MiddleCenter, true);
                Caption(new Rect(8, 755, width - 16, 34), "Tiếp viện ngay   ·   " + Mathf.CeilToInt(front.remaining) + "s", 20, Gold, TextAnchor.MiddleCenter, true);
                if (GUI.Button(warning, GUIContent.none, GUIStyle.none)) RespondToInvasion();
            }
            else if (MapButton(new Rect(0, 736, width, 54), inventoryOpen ? "Đóng kho đồ" : "Kho đồ"))
                inventoryOpen = !inventoryOpen;
            if (MapButton(new Rect(0, 804, width, 56), Time.unscaledTime < savedUntil ? "Đã lưu" : "Lưu chiến dịch"))
            {
                SaveCampaign();
                savedUntil = Time.unscaledTime + 1.5f;
            }
        }

        void DrawStock(float y, string label, int count)
        {
            Caption(new Rect(0, y, 210, 40), label, 20, Muted);
            Caption(new Rect(175, y, 133, 40), count.ToString(), 21, Paper, TextAnchor.MiddleRight, true);
        }
    }
}
