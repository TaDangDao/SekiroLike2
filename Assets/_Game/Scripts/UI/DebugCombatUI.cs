using System.Collections.Generic;
using SekiroLike.AI;
using SekiroLike.Combat;
using SekiroLike.Core;
using SekiroLike.Inventory;
using SekiroLike.NPC;
using SekiroLike.Player;
using SekiroLike.Skills;
using SekiroLike.Weapons;
using UnityEngine;
using static SekiroLike.UI.GameHud;

namespace SekiroLike.UI
{
    // DebugCombatUI draws lightweight health and posture bars without requiring final UI art.
    public class DebugCombatUI : MonoBehaviour
    {
        public Combatant player;
        public LockOnController lockOn;
        public GrapplingHookController grapple;
        public PlayerInteraction interaction;
        public PlayerMovement movement;
        public PlayerInventory inventory;
        public PlayerSkillTree skillTree;
        public PlayerWeaponController weaponController;
        public Vector2 start = new Vector2(20f, 20f);
        public Vector2 size = new Vector2(260f, 18f);
        public bool drawAllEnemyBars = true;
        public bool drawWorldEnemyBars = true;
        public Vector2 worldBarSize = new Vector2(115f, 8f);

        readonly List<Combatant> enemies = new List<Combatant>();
        float nextRefreshTime;

        void Start()
        {
            // Start locates the player and related UI data sources if the builder did not assign them.
            // Start auto-finds the player so the UI works after scene generation or manual scene edits.
            if (player == null)
            {
                Combatant[] combatants = FindObjectsByType<Combatant>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
                foreach (Combatant combatant in combatants)
                {
                    if (combatant.team == Team.Player)
                    {
                        player = combatant;
                        lockOn = combatant.GetComponent<LockOnController>();
                        grapple = combatant.GetComponent<GrapplingHookController>();
                        interaction = combatant.GetComponent<PlayerInteraction>();
                        movement = combatant.GetComponent<PlayerMovement>();
                        inventory = combatant.GetComponent<PlayerInventory>();
                        skillTree = combatant.GetComponent<PlayerSkillTree>();
                        weaponController = combatant.GetComponent<PlayerWeaponController>();
                        break;
                    }
                }
            }

            EnsureProgressionUI();
            progression = GetComponent<PlayerProgressionUI>();
            combat = player != null ? player.GetComponent<PlayerCombat>() : null;
            campaignDuel = FindFirstObjectByType<SekiroLike.Campaign.CampaignCombatSceneBridge>() != null;
        }

        void EnsureProgressionUI()
        {
            // EnsureProgressionUI adds the newer menu/death UI to old scenes that only contain DebugCombatUI.
            PlayerProgressionUI progressionUI = GetComponent<PlayerProgressionUI>();
            if (progressionUI == null)
            {
                progressionUI = gameObject.AddComponent<PlayerProgressionUI>();
            }

            progressionUI.player = player;
            progressionUI.inventory = inventory;
            progressionUI.skillTree = skillTree;
            progressionUI.weaponController = weaponController;
        }

        PlayerCombat combat;
        PlayerProgressionUI progression;
        bool campaignDuel;
        bool training;
        Combatant duelFocus;
        public void SetCampaignDuel(bool practice, Combatant opponent)
        {
            campaignDuel = true;
            training = practice;
            duelFocus = opponent;
        }

        void OnGUI()
        {
            if (player == null || player.IsDead || (progression != null && (progression.inventoryOpen || progression.skillTreeOpen))) return;
            RefreshEnemiesIfNeeded();
            var target = lockOn != null ? lockOn.CurrentTargetable : null;
            var camera = Camera.main;
            var before = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(Scale, Scale, 1));
            if (combat && combat.PerformingBreakStrike)
            {
                Fill(new Rect(0,0,Width,52),Color.black);
                Fill(new Rect(0,Height-52,Width,52),Color.black);
                Text(new Rect(0,Height-51,Width,50),"PHÁ THẾ",23,Gold,true,TextAnchor.MiddleCenter);
                GUI.matrix=before;
                return;
            }
            DrawPlayer();
            Combatant focus = target != null ? target.combatant : null;
            if (camera != null)
            {
                float best = 16;
                foreach (var enemy in enemies)
                {
                    if (enemy == null || enemy.IsDead || !enemy.isActiveAndEnabled) continue;
                    float distance = Vector3.Distance(player.transform.position, enemy.transform.position);
                    if (distance > 21) continue;
                    Vector3 p = camera.WorldToScreenPoint(enemy.transform.position + Vector3.up * 2.35f);
                    if (p.z <= 0 || p.x < 0 || p.x > Screen.width) continue;
                    if (target == null && distance < best && enemy.GetComponent<BossEnemyAI>() != null)
                    {
                        best = distance;
                        focus = enemy;
                    }
                    float x = p.x / Scale;
                    float y = (Screen.height - p.y) / Scale;
                    if (target != null && enemy == target.combatant)
                    {
                        Fill(new Rect(x - 6, y - 6, 12, 12), Ink);
                        Fill(new Rect(x - 4, y - 4, 8, 8), Gold);
                    }
                    else if (drawWorldEnemyBars && distance < 12)
                    {
                        Bar(new Rect(x - 45, y, 90, 9), enemy.Health.Normalized, Red);
                        Bar(new Rect(x - 45, y + 9, 90, 6), enemy.Posture.Normalized, Gold);
                    }
                }
            }
            if (duelFocus) focus=duelFocus;
            if (focus != null && !focus.IsDead) DrawFocus(focus);
            if (campaignDuel && combat != null) DrawReflex();
            GUI.matrix = before;
            DrawGrappleHint();
            DrawInteractionHint();
        }

        void DrawFocus(Combatant enemy)
        {
            var boss = enemy.GetComponent<BossEnemyAI>();
            float x = Width * 0.5f - 285;
            Fill(new Rect(x, 20, 570, 86), Ink);
            Text(new Rect(x + 17, 24, 455, 34), boss != null ? boss.bossTitle : enemy.name, 20, Paper, true);
            Text(new Rect(x + 465, 24, 86, 34), boss != null ? "Pha  " + boss.CurrentPhase : "Đã khóa", 17, Gold, true, TextAnchor.MiddleRight);
            Bar(new Rect(x + 15, 60, 540, 20), enemy.Health.Normalized, Red);
            Bar(new Rect(x + 15, 82, 540, 11), enemy.Posture.Normalized, Gold);
            if (enemy.IsDeathblowVulnerable && boss && boss.Profile!=null && combat)
            {
                float remaining=Mathf.Clamp01((enemy.BreakUntil-Time.time)/boss.Profile.breakSeconds);
                string result=boss.CanFinish?"KẾT LIỄU":"TRỌNG KÍCH    −"+boss.BreakDamage+" HP";
                var panel=new Rect(Width/2-228,116,456,76);
                Fill(panel,Ink);
                Text(new Rect(panel.x,119,456,30),"VỠ THẾ    ·    "+result,20,Gold,true,TextAnchor.MiddleCenter);
                Text(new Rect(panel.x,149,456,27),combat.InBreakRange?"Chuột trái   /   J   /   RT":"Áp sát boss để ra đòn",17,Paper,true,TextAnchor.MiddleCenter);
                Bar(new Rect(panel.x,180,456,11),remaining,Gold);
                DrawCue(enemy,combat.InBreakRange?"ĐÁNH":"ÁP SÁT",Gold,remaining);
            }
            else if (enemy.IsDeathblowVulnerable)
                Tell("PHÁ THẾ    /    Chuột trái để kết liễu", Red, 1);
            else if (boss && boss.ActiveMove != null && !enemy.IsStaggered)
            {
                var move = boss.ActiveMove;
                var p = move.Pattern;
                bool issen = boss.CanIssen && boss.WindupEnd-Time.time <= PlayerCombat.IssenWindow;
                Color tint = issen ? Jade : move.Issen ? Gold : Red;
                float left = Width*.5f-205;
                Fill(new Rect(left,117,410,63),Ink);
                string count = p.comboHits > 1 ? "   ·   " + boss.StrikeNumber + "/" + p.comboHits : "";
                Text(new Rect(left,119,410,26),move.Label + count,18,tint,true,TextAnchor.MiddleCenter);
                Text(new Rect(left,145,410,24),issen ? "ISSEN   ·   Đánh ngay" : move.Hint,16,Paper,false,TextAnchor.MiddleCenter);
                Bar(new Rect(left,170,410,10),boss.TellProgress,tint);
                DrawCue(enemy,issen?"ISSEN":move.Cue,tint,boss.TellProgress);
            }
            else if (boss && boss.Guarding) Tell("THỦ THẾ",Gold,1);
            else if (boss && enemy.IsStaggered && enemy.Posture.Normalized >= .99f)
                Tell("VỠ THẾ   ·   Tấn công ngay",Jade,1);
            else if (boss != null && boss.CurrentPattern != null && boss.WindupEnd > Time.time && !enemy.IsStaggered)
            {
                var attack = boss.CurrentPattern;
                string hint = attack.isLightningReversal ? "SẤM SÉT    /    Nhảy và phản kích" :
                    attack.isPierce ? "ĐỘT KÍCH    /    W + Space" :
                    attack.canBeParried ? "ĐỠ ĐÒN    /    Chuột phải" : "NÉ ĐÒN    /    Ctrl";
                Tell(hint, attack.canBeParried ? Gold : Red, 1 - (boss.WindupEnd - Time.time) / Mathf.Max(0.01f, attack.windupTime));
            }
        }

        static void DrawCue(Combatant enemy,string text,Color tint,float time)
        {
            if(Event.current.type!=EventType.Repaint || !Camera.main) return;
            var point=Camera.main.WorldToScreenPoint(enemy.transform.position+Vector3.up*2.45f);
            if(point.z<=0 || point.x<0 || point.x>Screen.width) return;
            float x=Mathf.Clamp(point.x/Scale-60,8,Width-128);
            float y=(Screen.height-point.y)/Scale-48;
            if(y<199 || y>Height-196) return;
            Fill(new Rect(x,y,120,36),Ink);
            Text(new Rect(x,y,120,30),text,16,tint,true,TextAnchor.MiddleCenter);
            Fill(new Rect(x+4,y+29,112*time,4),tint);
        }

        static void Tell(string label, Color color, float progress)
        {
            var r = new Rect(Width / 2 - 205, 120, 410, 46);
            Fill(r, Ink);
            Text(r, label, 19, color, true, TextAnchor.MiddleCenter);
            Bar(new Rect(r.x, r.yMax - 3, 410, 8), progress, color);
        }

        void DrawReflex()
        {
            if (Event.current.type != EventType.Repaint) return;
            float x = Width*.5f-196;
            float y = Height-100;
            Fill(new Rect(x,y,392,73),Ink);
            string prompt = combat.ReflexReady ? "Đánh ngay   ·   Tam liên" :
                combat.Reflex == PlayerCombat.MaxReflex ? "Áp sát và né đúng nhịp" : "Ctrl   ·   Né sát nhịp";
            Text(new Rect(x+16,y+5,130,29),"PHẢN XẠ",16,Jade,true);
            Text(new Rect(x+134,y+5,240,29),prompt,16,Paper,true,TextAnchor.MiddleRight);
            for (int i=0; i<PlayerCombat.MaxReflex; i++)
                Fill(new Rect(x+16+122*i,y+37,116,6),i<combat.Reflex ? Jade : Slate);
            Text(new Rect(x,y+45,392,24),"Issen   ·   Đánh đúng lúc đòn chạm",15,Muted,false,TextAnchor.MiddleCenter);
            if (combat.CounterNotice != null)
            {
                Fill(new Rect(x+35,y-49,322,40),Ink);
                Text(new Rect(x+35,y-49,322,40),combat.CounterNotice,20,Gold,true,TextAnchor.MiddleCenter);
            }
        }

        void DrawPlayer()
        {
            float y = Height - 154;
            Fill(new Rect(22, y, 405, 132), Ink);
            Fill(new Rect(22, y, 4, 132), Jade);
            string state = player.IsStaggered ? "MẤT THẾ" : movement != null && movement.Dodging ? "NÉ ĐÒN" :
                player.IsParryActive ? "PHẢN ĐÒN" : player.IsBlocking ? "PHÒNG THỦ" : "SINH LỰC";
            Text(new Rect(42, y + 8, 200, 26), state, 16, Jade, true);
            Text(new Rect(235, y + 8, 172, 26), Mathf.CeilToInt(player.Health.CurrentHealth) + " / " + player.Health.maxHealth, 17, Paper, true, TextAnchor.MiddleRight);
            Bar(new Rect(40, y + 38, 368, 19), player.Health.Normalized, player.Health.Normalized < 0.3f ? Red : Jade);
            Bar(new Rect(40, y + 59, 368, 11), player.Posture.Normalized, Gold);
            var stack = inventory?.SelectedStack;
            string item = stack?.item != null ? stack.item.displayName + "  × " + stack.quantity : "Kho đồ";
            Text(new Rect(42, y + 76, 360, 22), "U    " + item, 16, Paper, true);
            Text(new Rect(42, y + 100, 360, 23), "I    Túi đồ       T    Kỹ năng       C    Đổi trang bị", 15, Muted);
            float x = Width - 385;
            Fill(new Rect(x, y + 18, 363, 114), Ink);
            Text(new Rect(x + 16, y + 26, 330, 25), "Trái   Tấn công        Phải   Đỡ đòn", 16, Paper, true);
            Text(new Rect(x + 16, y + 54, 338, 24), "Q   Khóa mục tiêu      Tab   Đổi mục tiêu", 16, Muted);
            string cooldown = combat != null && combat.ArtCooldown > 0 ? "  " + combat.ArtCooldown.ToString("0.0") + "s" : "";
            Text(new Rect(x + 16, y + 82, 335, 24), "Ctrl   Né nhanh           R   Tuyệt kỹ" + cooldown, 16, Gold, true);
            Bar(new Rect(x + 14, y + 110, 130, 8), movement != null ? movement.DodgeReady : 1, Gold);
            if (campaignDuel)
            {
                if (training)
                {
                    Fill(new Rect(22, 67, 153, 36), Ink);
                    Text(new Rect(22, 67, 153, 36), "LUYỆN TẬP", 16, Gold, true, TextAnchor.MiddleCenter);
                }
                Fill(new Rect(22, 20, 153, 43), Ink);
                Text(new Rect(22, 20, 153, 43), "F10   Rút lui", 17, Muted, true, TextAnchor.MiddleCenter);
            }
        }

        void RefreshEnemiesIfNeeded()
        {
            // RefreshEnemiesIfNeeded throttles expensive scene searches to twice per second.
            // Enemy caching avoids running a scene-wide search every OnGUI call.
            if (Time.unscaledTime < nextRefreshTime)
            {
                return;
            }

            nextRefreshTime = Time.unscaledTime + 0.5f;
            enemies.Clear();

            Combatant[] combatants = FindObjectsByType<Combatant>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            foreach (Combatant combatant in combatants)
            {
                if (combatant.team == Team.Enemy)
                {
                    enemies.Add(combatant);
                }
            }
        }

        void DrawGrappleHint()
        {
            // DrawGrappleHint projects the current grapple candidate into screen space and labels it.
            // Grapple hints appear above the current candidate selected by camera-facing logic.
            if (grapple == null || grapple.CurrentCandidate == null)
            {
                return;
            }

            Camera camera = Camera.main;
            if (camera == null)
            {
                return;
            }

            Vector3 screen = camera.WorldToScreenPoint(grapple.CurrentCandidate.transform.position + Vector3.up * 0.8f);
            if (screen.z <= 0f)
            {
                return;
            }

            GUI.color = Color.cyan;
            GUI.Label(new Rect(screen.x - 42f, Screen.height - screen.y - 16f, 100f, 20f), "E GRAPPLE");
            GUI.color = Color.white;
        }

        void DrawInteractionHint()
        {
            // DrawInteractionHint projects the nearest dialogue candidate into screen space and labels it.
            // Interaction hints appear above the nearest NPC that can start dialogue.
            if (interaction == null || interaction.CurrentCandidate == null)
            {
                return;
            }

            Camera camera = Camera.main;
            if (camera == null)
            {
                return;
            }

            Vector3 screen = camera.WorldToScreenPoint(interaction.CurrentCandidate.DialoguePoint);
            if (screen.z <= 0f)
            {
                return;
            }

            GUI.color = Color.green;
            GUI.Label(new Rect(screen.x - 36f, Screen.height - screen.y - 28f, 140f, 20f), "F TALK");
            GUI.color = Color.white;
        }
    }
}
