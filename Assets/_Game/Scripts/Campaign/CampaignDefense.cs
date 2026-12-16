using SekiroLike.Core;
using SekiroLike.Strategy;
using UnityEngine;

namespace SekiroLike.Campaign
{
    public partial class CampaignGameFlowController
    {
        CampaignFront front = new CampaignFront();
        float checkpointAt;
        bool deployed;
        public bool Defending => mode == CampaignMode.RegionDetail && deployed;
        public bool Invasion => front.UnderAttack;
        public string Invader => front.faction;
        public int DefenseTier => Mathf.Min(3, front.victories / 2);
        public string Alert => front.UnderAttack ? front.faction + " tấn công " + RegionById(front.target)?.displayName
            + "   ·   " + Mathf.CeilToInt(front.remaining) + "s" : front.report;

        bool IsTarget(WorldMapRegion r) => r != null && front.target == r.regionId;
        WorldMapRegion RegionById(string id)
        {
            foreach (var region in regions)
                if (region != null && region.regionId == id) return region;
            return null;
        }

        void Update()
        {
            if (mode != CampaignMode.WorldMap && mode != CampaignMode.RegionDetail || Defending) return;
            if (front.Tick(Time.deltaTime, regions))
            {
                if (front.remaining <= 0) ResolveDefense(false);
                else
                {
                    if (mode == CampaignMode.WorldMap) selectedRegion = RegionById(front.target);
                    SaveCampaign();
                }
            }
            if (Time.unscaledTime >= checkpointAt && HasSave())
            {
                checkpointAt = Time.unscaledTime + 10;
                PlayerPrefs.SetString(SaveKey("front"), JsonUtility.ToJson(front));
            }
        }

        public void RespondToInvasion()
        {
            var region = RegionById(front.target);
            if (region == null || !region.IsPlayerOwned || Defending) return;
            if (mode == CampaignMode.RegionDetail) ReturnFromRegion();
            selectedRegion = region;
            EnterSelectedRegionDetail();
        }

        public void ResolveDefense(bool held)
        {
            var region = RegionById(front.target);
            if (region == null) return;
            bool inBattle = Defending;
            if (held)
            {
                wallet.Add(ResourceKind.Gold, 180);
                wallet.Add(ResourceKind.Wood, 100);
            }
            else region.SetOwner(Team.Enemy, true);
            front.Resolve(held, region.displayName);
            if (inBattle || mode == CampaignMode.WorldMap) selectedRegion = region;
            SaveCampaign();
            if (inBattle) EnterWorldMap();
        }

        void RestoreFront()
        {
            string saved = PlayerPrefs.GetString(SaveKey("front"), "");
            front = string.IsNullOrEmpty(saved) ? new CampaignFront() : JsonUtility.FromJson<CampaignFront>(saved);
            // Older saves only tracked ownership. Keep the victory even if this region falls later.
            foreach (var region in regions)
                if (region != null && region.IsPlayerOwned) front.RememberVictory(region.regionId);
            if (front.UnderAttack && RegionById(front.target)?.IsPlayerOwned != true) front.target = null;
            var previous = RegionById(PlayerPrefs.GetString(SaveKey("lastDuel"), ""));
            if (previous != null)
            {
                selectedRegion = previous;
                front.report = PlayerPrefs.GetString(SaveKey("duelResult"), "Rút lui") + "   ·   " + previous.displayName;
                PlayerPrefs.DeleteKey(SaveKey("lastDuel"));
                PlayerPrefs.DeleteKey(SaveKey("duelResult"));
                SaveCampaign();
            }
            var captured = RegionById(PlayerPrefs.GetString(SaveKey("captured"), ""));
            if (captured != null && captured.IsPlayerOwned)
            {
                PlayerPrefs.DeleteKey(SaveKey("captured"));
                front.Capture(captured.regionId, captured.displayName);
                wallet.Add(ResourceKind.Gold, 120);
                selectedRegion = captured;
                SaveCampaign();
            }
            if (front.UnderAttack && previous == null && captured == null) selectedRegion = RegionById(front.target);
        }

        void OnApplicationPause(bool paused)
        {
            if (paused && (mode == CampaignMode.WorldMap || mode == CampaignMode.RegionDetail)) SaveCampaign();
        }

        void OnApplicationQuit()
        {
            if (mode == CampaignMode.WorldMap || mode == CampaignMode.RegionDetail) SaveCampaign();
        }
    }
}
