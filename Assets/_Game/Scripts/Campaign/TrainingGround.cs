using UnityEngine;

namespace SekiroLike.Campaign
{
    public partial class CampaignGameFlowController
    {
        string trainingMessage;
        WorldMapRegion retryRegion;

        public void OpenTrainingGround(string opponent = null, string message = null, bool retry = false)
        {
            if (mode != CampaignMode.WorldMap || sceneTransition == null || sceneTransition.IsRunning) return;
            var previous = RegionById(opponent);
            retryRegion = retry && previous != null && previous.HasCombatChallenge ? previous : null;
            trainingMessage = previous == null ? null : message + "   ·   " + CampaignFront.CommanderName(opponent);
            if (previous != null) selectedRegion = previous;
            mode = CampaignMode.TrainingGround;
            inventoryOpen = false;
            worldMap.interactionEnabled = false;
        }

        public void PracticeBoss(string id)
        {
            if (mode == CampaignMode.TrainingGround) BeginDuel(RegionById(id), true);
        }

        void DrawTrainingGround()
        {
            DrawMapBackdrop();
            var before = GUI.matrix;
            float scale = Mathf.Min(Screen.width / 1440f, Screen.height / 810f);
            GUI.matrix = Matrix4x4.TRS(new Vector3((Screen.width - 1440 * scale) * .5f,
                (Screen.height - 810 * scale) * .5f), Quaternion.identity, Vector3.one * scale);
            Fill(new Rect(64, 42, 1312, 726), Ink);
            Fill(new Rect(64, 42, 1312, 4), Gold);
            Caption(new Rect(106, 69, 560, 30), "TRAINING GROUND     /     ĐẤU TẬP", 16, Gold, TextAnchor.MiddleLeft, true);
            Caption(new Rect(104, 103, 520, 62), "Sân luyện", 43, Paper, TextAnchor.MiddleLeft, true);
            Caption(new Rect(106, 169, 1110, 36), "Đánh bại tướng trong chiến dịch để mở khóa. Đấu tập không đổi chủ vùng hay trao tài nguyên.", 20, Muted);
            if (MapButton(new Rect(1100, 88, 230, 56), "Về bản đồ")) EnterWorldMap();

            int count = 0;
            foreach (var region in regions)
            {
                if (region == null || CampaignFront.Commander(region.regionId) == null) continue;
                bool unlocked = front.CanPractice(region.regionId);
                float x = 106 + (count % 4) * 310;
                float y = 232 + (count / 4) * 196;
                count++;
                Fill(new Rect(x, y, 292, 179), Slate);
                var atlas = worldMap.Atlas;
                var p = Landmark(region.regionId);
                float u = Mathf.Clamp(p.x - 98, 0, atlas.width - 196);
                float v = Mathf.Clamp(p.y - 39, 0, atlas.height - 78);
                GUI.DrawTextureWithTexCoords(new Rect(x, y, 292, 115), atlas,
                    new Rect(u / atlas.width, 1 - (v + 78) / atlas.height, 196f / atlas.width, 78f / atlas.height));
                Fill(new Rect(x, y, 292, 115), new Color(.025f, .07f, .1f, unlocked ? .57f : .82f));
                Caption(new Rect(x + 18, y + 12, 260, 45), CampaignFront.CommanderName(region.regionId), 29, unlocked ? Gold : Paper, TextAnchor.MiddleLeft, true);
                Caption(new Rect(x + 18, y + 61, 260, 34), region.displayName, 18, Paper);
                var action = new Rect(x + 10, y + 122, 272, 49);
                if (unlocked)
                {
                    if (MapButton(action, "Đấu lại", true)) PracticeBoss(region.regionId);
                }
                else Caption(action, "Chưa đánh bại", 18, Muted, TextAnchor.MiddleCenter);
            }

            Fill(new Rect(1036, 428, 292, 179), Slate);
            Caption(new Rect(1056, 451, 255, 34), "TƯỚNG ĐÃ MỞ", 16, Muted, TextAnchor.MiddleLeft, true);
            Caption(new Rect(1056, 492, 255, 70), (front.defeated?.Count ?? 0) + " / " + count, 42, Jade, TextAnchor.MiddleLeft, true);
            Fill(new Rect(106, 636, 1222, 2), Slate);
            Caption(new Rect(106, 660, 780, 36), trainingMessage ?? "Chọn một tướng đã mở để đấu lại.", 23,
                retryRegion == null ? Paper : Vermilion, TextAnchor.MiddleLeft, true);
            Caption(new Rect(106, 701, 800, 30), front.UnderAttack ? "Đang báo động tại " + RegionById(front.target)?.displayName + "   ·   Đồng hồ tạm dừng" :
                "Thời gian chiến dịch tạm dừng trong sân luyện.", 17, Muted);
            if (retryRegion != null && MapButton(new Rect(943, 661, 385, 60), "Thử lại trận chiến dịch", true))
                BeginDuel(retryRegion, false);
            GUI.matrix = before;
        }
    }
}
