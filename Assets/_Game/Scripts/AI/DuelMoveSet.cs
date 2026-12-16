using System.Collections.Generic;
using UnityEngine;
using Pattern = SekiroLike.AI.BossEnemyAI.AttackPattern;

namespace SekiroLike.AI
{
    public enum DuelStyle { Cut, Rush, Flank, Heavy, Thrust, Sweep, Leap, Shot, Blast, Storm, Feint }

    // Keep the authored patterns. The extra entries add movement, delayed beats and phase-specific counters.
    public sealed class DuelMove
    {
        public readonly Pattern Pattern;
        public readonly DuelStyle Style;
        public readonly float Travel;
        public readonly float Reach;
        public readonly float Radius;
        public readonly string Label;
        public readonly string Hint;
        public bool Ranged => Style == DuelStyle.Shot || Style == DuelStyle.Blast || Style == DuelStyle.Storm;
        public bool Guardable => Pattern.canBeParried && Style != DuelStyle.Sweep &&
                                 Style != DuelStyle.Blast && Style != DuelStyle.Storm;
        public bool Issen => Guardable && !Pattern.isPierce;
        public const float ShotHalfWidth = .94f;
        public float FacingDot => Style == DuelStyle.Thrust ? .82f : .28f;
        public string Cue => Style switch
        {
            DuelStyle.Sweep => "NHẢY",
            DuelStyle.Storm => "TRẢ SÉT",
            DuelStyle.Thrust => "W + SPACE",
            DuelStyle.Blast => "RỜI VÒNG",
            _ => Guardable ? "ĐỠ" : "NÉ"
        };

        // Keep a readable preparation even on the fastest phase-three strings.
        public float Preparation(int beat,int phase)
        {
            bool first = beat == 0;
            float seconds = first ? Mathf.Max(.62f,Pattern.windupTime) :
                Mathf.Max(.44f,Pattern.comboInterval+Pattern.activeTime);
            if (Style == DuelStyle.Blast) seconds=Mathf.Max(.8f,seconds);
            if (first && !Guardable) seconds=Mathf.Max(.81f,seconds);
            if (first && Style == DuelStyle.Feint) seconds+=.29f;
            if (!first && Pattern.comboHits>2 && beat==Pattern.comboHits-1) seconds+=.19f;
            if (Style == DuelStyle.Storm) seconds+=.53f;
            return seconds*(1f-.035f*(phase-1));
        }

        DuelMove(Pattern pattern, DuelStyle style, string label, float travel = 0, float radius = 0)
        {
            Pattern = pattern;
            Style = style;
            Travel = travel;
            Reach = pattern.range - travel;
            Radius = radius;
            Label = label;
            Hint = style switch
            {
                DuelStyle.Thrust => "W + Space   ·   Phản đột kích",
                DuelStyle.Sweep => "Space   ·   Nhảy qua đòn quét",
                DuelStyle.Storm => "Space rồi đánh trên không",
                DuelStyle.Blast => "Ra khỏi vòng   /   Ctrl",
                _ => Issen ? "Đỡ   /   Đánh sát nhịp để Issen" : "Ctrl   ·   Né đòn phá thủ"
            };
        }

        // Keep serialized names stable for the builder and use Vietnamese in the HUD.
        static string DisplayName(string name) => name switch
        {
            "Bell Knell" => "Hồi chuông",
            "Prayer Pound" => "Trấn đàn",
            "Temple Quake" => "Chấn tự",
            "Six Bells" => "Lục âm",
            "Shield Check" => "Khiên kích",
            "Captain's Riposte" => "Phản trảm",
            "Gate Crusher" => "Phá môn",
            "Iron Wall Chain" => "Thiết bích liên kích",
            "Butcher Chop" => "Đồ đao",
            "Meat Hook" => "Móc ngược",
            "Granary Splitter" => "Liệt địa",
            "Blood Tax" => "Nợ máu",
            "Reed Thrust" => "Xuyên lau",
            "Three-Step Spear" => "Tam bộ thương",
            "Hooking Sweep" => "Tảo địa",
            "Reed-Gate Judgment" => "Phán quyết",
            "Piercing Arrow" => "Xuyên tâm",
            "Crane Talon" => "Hạc trảo",
            "Fan Volley" => "Tiễn trận",
            "Sky-Severing Shot" => "Xé trời",
            "Charm Bolt" => "Linh phù",
            "Wand Spiral" => "Pháp luân",
            "Spirit Snare" => "Phược hồn",
            "Moon Hex" => "Nguyệt chú",
            "Fang Opener" => "Khai nanh",
            "Crossed Claws" => "Song trảo",
            "Falling Fang" => "Lạc nha",
            "Seven Fang Rush" => "Thất nha liên kích",
            _ => name
        };

        public static DuelMove[] Create(string region, Pattern[] originals)
        {
            var list = new List<DuelMove>(originals.Length + 5);
            foreach (var p in originals)
            {
                if (p == null) continue;
                var style = p.isLightningReversal ? DuelStyle.Storm : p.isPierce ? DuelStyle.Thrust :
                    p.name == "Hooking Sweep" ? DuelStyle.Sweep :
                    p.name == "Temple Quake" || p.name == "Spirit Snare" || p.name == "Moon Hex" ? DuelStyle.Blast :
                    p.isRangedStrike ? DuelStyle.Shot : p.healthDamage >= 25 ? DuelStyle.Heavy : DuelStyle.Cut;
                list.Add(new DuelMove(p,style,DisplayName(p.name),0,style == DuelStyle.Blast ? 2.7f : 0));
            }
            void Add(string name, DuelStyle style, int phase, float tell, int damage, int hits = 1,
                float step = 0, float reach = 3.35f, float radius = 0)
            {
                bool ranged = style == DuelStyle.Shot || style == DuelStyle.Blast;
                bool heavy = style == DuelStyle.Heavy || style == DuelStyle.Leap;
                var pattern = new Pattern {
                    name = name, minPhase = phase, range = step + reach, windupTime = tell,
                    healthDamage = damage, postureDamage = damage * (heavy ? 1.95f : 1.48f),
                    comboHits = hits, comboInterval = hits >= 4 ? .10f : .16f, activeTime = .13f,
                    recoveryTime = heavy ? .74f : hits >= 3 ? .56f : .39f,
                    cooldown = style == DuelStyle.Storm ? 12 : (step > 0 || ranged) ? 5.1f : 3.3f,
                    isPierce = style == DuelStyle.Thrust, isRangedStrike = ranged,
                    isLightningReversal = style == DuelStyle.Storm,
                    canBeParried = !heavy && style != DuelStyle.Sweep && style != DuelStyle.Blast && style != DuelStyle.Storm
                };
                list.Add(new DuelMove(pattern,style,name,step,radius));
            }
            switch (region)
            {
                case "iron_gate":
                    Add("Xung thành",DuelStyle.Rush,1,.61f,17,2,4.7f);
                    Add("Hồi trảm",DuelStyle.Feint,1,.77f,24);
                    Add("Hoành tảo",DuelStyle.Sweep,2,.66f,23,reach:4.1f);
                    Add("Thiết môn giáng",DuelStyle.Leap,2,.86f,31,step:5.7f);
                    Add("Phá vây",DuelStyle.Flank,3,.49f,12,4);
                    break;
                case "storm_highlands":
                    Add("Xuyên vân",DuelStyle.Thrust,1,.62f,23,step:4.8f,reach:3.3f);
                    Add("Gió ngược",DuelStyle.Flank,1,.52f,13,2,reach:4.4f);
                    Add("Lôi giáng",DuelStyle.Storm,2,.68f,32,reach:22);
                    Add("Vũ bão",DuelStyle.Rush,2,.54f,12,3,4.5f);
                    Add("Bạt phong",DuelStyle.Sweep,3,.48f,26,reach:5);
                    break;
                case "western_forest":
                    Add("Ảnh bộ",DuelStyle.Flank,1,.48f,12,2);
                    Add("Nanh sói",DuelStyle.Rush,1,.54f,12,2,5.2f);
                    Add("Bóng giả",DuelStyle.Feint,2,.71f,14,3);
                    Add("Song nguyệt",DuelStyle.Sweep,2,.53f,21,reach:4);
                    Add("Dạ kích",DuelStyle.Leap,3,.66f,28,step:6);
                    break;
                case "frost_pass":
                    Add("Tuyết lở",DuelStyle.Leap,1,.91f,28,step:5);
                    Add("Chuông vọng",DuelStyle.Feint,1,.85f,24);
                    Add("Địa chấn",DuelStyle.Sweep,2,.76f,26,reach:5.2f);
                    Add("Rạn băng",DuelStyle.Blast,2,.76f,16,2,reach:16,radius:2.2f);
                    Add("Sơn băng",DuelStyle.Rush,3,.61f,17,3,4.2f);
                    break;
                case "desert_march":
                    Add("Cát cuốn",DuelStyle.Rush,1,.62f,18,2,4.5f);
                    Add("Bổ núi",DuelStyle.Heavy,1,.82f,33,reach:4);
                    Add("Lốc đỏ",DuelStyle.Sweep,2,.61f,24,reach:4.5f);
                    Add("Chém ngược",DuelStyle.Flank,2,.54f,16,2);
                    Add("Tử địa",DuelStyle.Leap,3,.78f,35,step:6);
                    break;
                case "eastern_shoals":
                    Add("Song tiễn",DuelStyle.Shot,1,.56f,12,2,reach:24);
                    Add("Hạc bộ",DuelStyle.Flank,1,.5f,14,2);
                    Add("Mưa tên",DuelStyle.Blast,2,.78f,17,2,reach:23,radius:2.4f);
                    Add("Cánh hạc",DuelStyle.Sweep,2,.57f,22,reach:4);
                    Add("Truy ảnh",DuelStyle.Shot,3,.53f,10,5,reach:26);
                    break;
                case "southern_coast":
                    Add("Triều dâng",DuelStyle.Blast,1,.78f,21,reach:20,radius:2.6f);
                    Add("Thủy ảnh",DuelStyle.Flank,1,.46f,13,2);
                    Add("Lôi ấn",DuelStyle.Storm,2,.69f,34,reach:23);
                    Add("Nguyệt quang",DuelStyle.Shot,2,.52f,12,3,reach:22);
                    Add("Thủy triều đen",DuelStyle.Blast,3,.67f,16,3,reach:24,radius:2.3f);
                    break;
            }
            return list.ToArray();
        }

        // The forecast and the actual hit use the same committed direction and ground position.
        public bool Covers(Vector3 origin, Vector3 forward, Vector3 aim, Vector3 point)
        {
            var delta = point - origin;
            delta.y = 0;
            if (Style == DuelStyle.Blast)
            {
                var offset = point - aim;
                return offset.x*offset.x + offset.z*offset.z <= Radius*Radius;
            }
            if (delta.sqrMagnitude > Reach*Reach) return false;
            if (Style == DuelStyle.Sweep || Style == DuelStyle.Storm) return true;
            if (Style == DuelStyle.Shot)
                return Vector3.Dot(delta,forward) > 0 && Mathf.Abs(Vector3.Cross(delta,forward).y) < ShotHalfWidth;
            return Vector3.Dot(forward,delta.normalized) >= FacingDot;
        }
    }
}
