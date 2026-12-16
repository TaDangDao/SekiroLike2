using System;
using System.Collections.Generic;
using UnityEngine;

namespace SekiroLike.Campaign
{
    // Only time spent managing the realm counts. Duels and closed sessions never cost territory.
    [Serializable]
    public sealed class CampaignFront
    {
        public const string Capital = "home_keep";
        public const float ResponseWindow = 120;
        public string target;
        public string faction;
        public string recent;
        public string report;
        public float nextAttack = 45;
        public float remaining;
        public int victories;
        public List<string> defeated = new List<string>();

        public bool CanPractice(string id) => Commander(id) != null && defeated != null && defeated.Contains(id);

        public void RememberVictory(string id)
        {
            defeated ??= new List<string>();
            if (Commander(id) != null && !defeated.Contains(id)) defeated.Add(id);
        }
        public bool UnderAttack => !string.IsNullOrEmpty(target);

        public static string Commander(string region)
        {
            switch (region)
            {
                case "iron_gate": return "Boss_IronGateDaigo";
                case "storm_highlands": return "Boss_SpearSaintRen";
                case "frost_pass": return "Boss_HammerMonkJin";
                case "western_forest": return "Boss_TwinFangAya";
                case "desert_march": return "Boss_AxeButcherGoro";
                case "eastern_shoals": return "Boss_CraneArcherMina";
                case "southern_coast": return "Boss_OnmyojiSora";
                default: return null;
            }
        }

        public static string CommanderName(string id)
        {
            switch (id)
            {
                case "iron_gate": return "Daigo";
                case "storm_highlands": return "Ren";
                case "frost_pass": return "Jin";
                case "western_forest": return "Aya";
                case "desert_march": return "Goro";
                case "eastern_shoals": return "Mina";
                case "southern_coast": return "Sora";
                default: return "";
            }
        }

        public void Capture(string id, string name)
        {
            RememberVictory(id);
            recent = id;
            report = "Đã chiếm " + name + "  ·  +120 vàng";
            if (!UnderAttack) nextAttack = Mathf.Min(nextAttack, UnityEngine.Random.Range(35f, 61f));
        }

        public bool Tick(float dt, WorldMapRegion[] regions)
        {
            if (UnderAttack)
            {
                remaining = Mathf.Max(0, remaining - dt);
                return remaining <= 0;
            }

            if (nextAttack > 0 && (nextAttack -= dt) > 0) return false;
            WorldMapRegion chosen = null;
            int count = 0;
            foreach (var r in regions)
            {
                if (r == null || !r.IsPlayerOwned || r.regionId == Capital) continue;
                if (r.regionId == recent) { chosen = r; break; }
                if (UnityEngine.Random.Range(0, ++count) == 0) chosen = r;
            }
            if (chosen == null) { nextAttack = 40; return false; }
            recent = null;
            target = chosen.regionId;
            faction = UnityEngine.Random.value < 0.5f ? "Hắc Kỳ" : "Thiết Ưng";
            remaining = ResponseWindow;
            return true;
        }

        public void Resolve(bool held, string name)
        {
            report = held ? "Đã giữ " + name + "  ·  +180 vàng, +100 gỗ" : "Mất " + name + "  ·  Thắng đấu tướng để giành lại";
            if (held) victories++;
            target = null;
            nextAttack = UnityEngine.Random.Range(110f, 181f);
            remaining = 0;
        }
    }
}
