using System;
using UnityEngine;

namespace SekiroLike.Campaign
{
    // Shared presentation data. Outcome and save logic never depend on the wording.
    public sealed class DuelPresentation : ScriptableObject
    {
        [Serializable]
        public class Role
        {
            public RuntimeAnimatorController controller;
            public AnimationClip challenge;
            public AnimationClip victory;
        }

        [Serializable]
        public class Introduction
        {
            public string region;
            public string rank;
            public string line;
            public Introduction(string region, string rank, string line)
            {
                this.region = region;
                this.rank = rank;
                this.line = line;
            }
        }

        [Header("Tiêu đề kết trận")]
        public string victoryTitle = "Chiến thắng";
        public string defeatTitle = "Thất bại";
        public string practiceVictoryTitle = "Thắng trận tập";
        public string practiceDefeatTitle = "Thua trận tập";
        [Header("Dòng phụ • {boss} là tên đối thủ")]
        public string victoryLine = "Đã hạ {boss}   ·   Chiếm lĩnh vùng đất";
        public string defeatLine = "{boss} vẫn giữ thành   ·   Trở về sân luyện";
        public string practiceLine = "Đấu tập với {boss}   ·   Trở về sân luyện";
        public Color victoryColor = new Color32(255, 212, 124, 255);
        public Color defeatColor = new Color32(255, 118, 91, 255);
        [Header("Thời lượng tính bằng giây")]
        [Range(3, 10)] public float introSeconds = 5.6f;
        [Range(2, 8)] public float resultSeconds = 4.2f;
        [Header("Nhạc hiệu")]
        [Range(0, 1)] public float volume = .65f;
        public AudioClip entrance, victory, defeat;
        [Header("Lời thách đấu")]
        public Introduction[] introductions = {
            new("iron_gate", "Trấn thủ Thiết Môn", "Muốn qua cổng này, hãy bước qua ta."),
            new("storm_highlands", "Thương thánh cao nguyên", "Nghe đi. Sấm đang gọi tên ngươi."),
            new("frost_pass", "Hộ pháp đèo tuyết", "Tuyết sẽ phủ kín dấu chân ngươi."),
            new("western_forest", "Song ảnh rừng Tây", "Đừng tin chiếc bóng dưới chân mình."),
            new("desert_march", "Chúa tể cát đỏ", "Gió cát sẽ làm chứng cho trận này."),
            new("eastern_shoals", "Thần tiễn bờ Đông", "Thủy triều đã chặn đường lui của ngươi."),
            new("southern_coast", "Pháp sư biển Nam", "Ta đã thấy hồi kết trong ngọn sóng.")
        };
        public Role[] roles;

        public string Title(bool won, bool practice)
        {
            string title = practice ? (won ? practiceVictoryTitle : practiceDefeatTitle)
                : (won ? victoryTitle : defeatTitle);
            return string.IsNullOrWhiteSpace(title) ? (won ? "Chiến thắng" : "Thất bại") : title.Trim();
        }

        public string Subtitle(bool won, bool practice, string commander)
        {
            string line = practice ? practiceLine : won ? victoryLine : defeatLine;
            return (line ?? "").Replace("{boss}", commander);
        }

        public Role For(Animator animator)
        {
            if (animator && roles != null)
                foreach (var role in roles)
                    if (role != null && role.controller == animator.runtimeAnimatorController) return role;
            return null;
        }
    }
}
