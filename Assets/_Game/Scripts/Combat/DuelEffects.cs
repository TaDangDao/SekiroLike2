using UnityEngine;
using UnityEngine.Rendering;
using SekiroLike.AI;

namespace SekiroLike.Combat
{
    // One material and two reusable strokes, allocated only for the active duel.
    public sealed class DuelEffects : MonoBehaviour
    {
        Material ink;
        LineRenderer warning, flash;
        Mesh forecastMesh;
        Material forecastInk;
        MeshRenderer forecast;
        static readonly int Shape = Shader.PropertyToID("_Shape");
        static readonly int Locked = Shader.PropertyToID("_Locked");
        static readonly int Tint = Shader.PropertyToID("_Ink");
        float until, fadeSpeed;
        AudioSource sound;
        AudioClip counter, dodge;
        public static readonly Color Cyan = new Color(.19f,1f,.92f);
        public static readonly Color Gold = new Color(1f,.77f,.22f);
        public static readonly Color Danger = new Color(1f,.23f,.09f);

        void Awake()
        {
            ink = new Material(Resources.Load<Shader>("DuelStroke"));
            warning = Stroke("Attack preview");
            flash = Stroke("Counter trail");
            var plane = new GameObject("Duel impact zone");
            plane.transform.SetParent(transform,false);
            forecastMesh = new Mesh { name="Duel forecast" };
            forecastMesh.vertices=new Vector3[] { new(-1,0,-1),new(-1,0,1),new(1,0,1),new(1,0,-1) };
            forecastMesh.triangles=new[]{0,1,2,2,3,0};
            plane.AddComponent<MeshFilter>().sharedMesh=forecastMesh;
            forecast=plane.AddComponent<MeshRenderer>();
            forecast.shadowCastingMode=ShadowCastingMode.Off;
            forecast.receiveShadows=false;
            forecastInk=new Material(Resources.Load<Shader>("DuelForecast"));
            forecast.sharedMaterial=forecastInk;
            forecast.enabled=false;
            sound = gameObject.AddComponent<AudioSource>();
            sound.playOnAwake = false;
            counter = Resources.Load<AudioClip>("Issen");
            dodge = Resources.Load<AudioClip>("Reflex");
        }

        LineRenderer Stroke(string title)
        {
            var root = new GameObject(title);
            root.transform.SetParent(transform,false);
            var line = root.AddComponent<LineRenderer>();
            line.enabled = false;
            line.useWorldSpace = true;
            line.sharedMaterial = ink;
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.receiveShadows = false;
            return line;
        }

        public void ClearWarning()
        {
            warning.enabled=false;
            forecast.enabled=false;
        }

        public void Aim(Vector3 start, Vector3 end, Color color, float progress)
        {
            warning.loop = false;
            warning.positionCount = 2;
            warning.startColor = warning.endColor = color;
            warning.widthMultiplier = .022f + progress * .065f;
            warning.SetPosition(0,start);
            warning.SetPosition(1,end);
            warning.enabled = true;
        }

        public void Forecast(DuelMove move,Vector3 origin,Vector3 facing,Vector3 mark,float progress,bool committed)
        {
            bool blast=move.Style==DuelStyle.Blast;
            bool storm=move.Style==DuelStyle.Storm;
            bool circle=blast || move.Style==DuelStyle.Sweep || storm;
            float range=blast?move.Radius:move.Reach;
            float width=move.Style==DuelStyle.Shot?DuelMove.ShotHalfWidth:0;
            var t=forecast.transform;
            t.SetPositionAndRotation((blast?mark:origin)+Vector3.up*.078f,Quaternion.LookRotation(facing));
            t.localScale=new Vector3(range,1,range);
            forecastInk.SetVector(Shape,new Vector4(range,circle?-1:move.FacingDot,width,progress));
            forecastInk.SetFloat(Locked,committed?1:0);
            forecastInk.SetColor(Tint,storm?Cyan:move.Issen?Gold:Danger);
            forecast.enabled=true;
        }

        public void Swing(Vector3 origin, Vector3 forward, float reach, bool reverse, bool guardable)
        {
            if (flash.enabled && Time.time < until) return;
            var right = Vector3.Cross(Vector3.up,forward);
            const int steps = 12;
            flash.positionCount = steps+1;
            var tint = guardable ? Gold : Danger;
            flash.startColor = new Color(tint.r,tint.g,tint.b,0);
            flash.endColor = tint;
            for (int i=0; i<=steps; i++)
            {
                float t = (float)i/steps;
                float angle = (t-.5f)*(reverse ? -1.9f : 1.9f);
                var radial = forward*Mathf.Cos(angle)+right*Mathf.Sin(angle);
                flash.SetPosition(i,origin+radial*Mathf.Min(reach,2.6f)+Vector3.up*(1.45f-.8f*t));
            }
            flash.enabled = true;
            until = Time.time+.14f;
            fadeSpeed = .56f;
            flash.widthMultiplier = .078f;
        }

        public void Streak(Vector3 from, Vector3 to, bool evade)
        {
            var clip = evade ? dodge : counter;
            if (clip) sound.PlayOneShot(clip,.58f);
            flash.positionCount = 3;
            flash.startColor = evade ? Cyan : Gold;
            flash.endColor = Color.white;
            flash.SetPosition(0,from);
            flash.SetPosition(1,(from+to)*.5f+Vector3.up*.26f);
            flash.SetPosition(2,to);
            flash.enabled = true;
            until = Time.time+.21f;
            fadeSpeed = .86f;
            flash.widthMultiplier = .18f;
        }

        void Update()
        {
            if (!flash.enabled) return;
            flash.widthMultiplier = Mathf.Max(0,until-Time.time)*fadeSpeed;
            if (Time.time >= until) flash.enabled = false;
        }

        void OnDestroy()
        {
            if (ink) Destroy(ink);
            if (forecastInk) Destroy(forecastInk);
            if (forecastMesh) Destroy(forecastMesh);
        }
    }
}
