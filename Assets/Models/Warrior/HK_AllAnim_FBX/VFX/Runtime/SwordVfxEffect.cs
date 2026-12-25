using System.Collections.Generic;
using UnityEngine;

namespace LastCitadel.VFX
{
    // One dynamic mesh, two effects; units are expressed in character heights.
    [DisallowMultipleComponent]
    public sealed class SwordVfxEffect : MonoBehaviour
    {
        public enum EffectKind { Whirlwind, SwordWave }

        [SerializeField] private EffectKind effect = EffectKind.Whirlwind;
        [SerializeField] private Material material;
        [SerializeField, Min(0.01f)] private float characterHeight = 1.8f;
        [SerializeField, Min(.1f)] private float horizontalScale = 1f;
        [SerializeField, Min(0.05f)] private float duration = 2.13f;
        [SerializeField, Min(0f)] private float travelHeights = 5.2f;
        [SerializeField] private bool autoPlay = true;
        [SerializeField] private bool destroyWhenDone = true;

        // Layered ice-white arcs, blue halo, gold hot-metal streaks.
        private static readonly Color Blue = new Color(.075f,.38f,1f,1f);
        private static readonly Color Aqua = new Color(.2f,.77f,1f,1f);
        private static readonly Color White = new Color(.75f,.91f,1f,1f);
        private static readonly Color Gold = new Color(1f,.61f,.22f,1f);

        private readonly List<Vector3> vertices = new List<Vector3>(1800);
        private readonly List<Vector2> uv = new List<Vector2>(1800);
        private readonly List<Color> colors = new List<Color>(1800);
        private readonly List<int> indices = new List<int>(3600);
        private Mesh mesh;
        private MeshRenderer meshRenderer;
        private Material ownedMaterial;
        private Transform followTarget;
        private Vector3 origin;
        private Vector3 direction;
        private float time;
        private float stopAt = -1f;
        private bool playing;
        private bool configured;

        private void Start()
        {
            if (autoPlay && !configured) Play(effect, characterHeight, duration, travelHeights,
                null, transform.position, transform.forward, material);
        }

        // World space, no dependency on the visual rig's unusual FBX units.
        public void Play(EffectKind kind, float height, float seconds, float rangeInHeights,
            Transform follow, Vector3 position, Vector3 forward, Material overrideMaterial = null)
        {
            configured = true;
            effect = kind;
            characterHeight = Mathf.Max(.01f, height);
            duration = Mathf.Max(.05f, seconds);
            travelHeights = Mathf.Max(0f, rangeInHeights);
            followTarget = follow;
            origin = position;
            direction = Vector3.ProjectOnPlane(forward, Vector3.up);
            if (direction.sqrMagnitude < .0001f) direction = Vector3.forward;
            direction.Normalize();
            time = 0f;
            stopAt = -1f;
            transform.SetParent(null, true);
            transform.localScale = new Vector3(characterHeight*horizontalScale,characterHeight,characterHeight*horizontalScale);
            transform.SetPositionAndRotation(origin, effect == EffectKind.Whirlwind ?
                Quaternion.identity : Quaternion.LookRotation(direction, Vector3.up));
            PrepareMesh(overrideMaterial != null ? overrideMaterial : material);
            playing = true;
            gameObject.SetActive(true);
            RenderFrame();
        }

        private void PrepareMesh(Material chosen)
        {
            MeshFilter filter = GetComponent<MeshFilter>();
            if (filter == null) filter = gameObject.AddComponent<MeshFilter>();
            meshRenderer = GetComponent<MeshRenderer>();
            if (meshRenderer == null) meshRenderer = gameObject.AddComponent<MeshRenderer>();
            if (mesh == null)
            {
                mesh = new Mesh { name = "Last Citadel sword effect (dynamic)" };
                mesh.MarkDynamic();
                filter.sharedMesh = mesh;
            }
            if (chosen == null)
            {
                Shader shader = Shader.Find("LastCitadel/VFX/SoftAdditive");
                if (shader == null)
                {
                    Debug.LogError("Last Citadel VFX: assign the included SwordGlow material.", this);
                    return;
                }
                if (ownedMaterial == null)
                    ownedMaterial = new Material(shader) { name = "Runtime SwordGlow" };
                chosen = ownedMaterial;
            }
            meshRenderer.sharedMaterial = chosen;
            meshRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            meshRenderer.receiveShadows = false;
            meshRenderer.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            meshRenderer.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            meshRenderer.sortingOrder = 20;
        }

        public void StopSoft()
        {
            if (playing && stopAt < 0f) stopAt = time;
        }

        private void Update()
        {
            if (!playing) return;
            time += Time.deltaTime;
            if (time >= duration || (stopAt >= 0f && time >= stopAt + .15f))
            {
                playing = false;
                if (mesh != null) mesh.Clear(false);
                if (destroyWhenDone) Destroy(gameObject);
                else gameObject.SetActive(false);
                return;
            }
            RenderFrame();
        }

        private void RenderFrame()
        {
            if (mesh == null) return;
            float t = Mathf.Clamp01(time / duration);
            float fadeIn = Mathf.SmoothStep(0f, 1f, t / .07f);
            float fadeOut = Mathf.SmoothStep(0f, 1f, (1f - t) / .16f);
            float alpha = fadeIn * fadeOut;
            if (stopAt >= 0f) alpha *= Mathf.Clamp01(1f - (time - stopAt) / .15f);
            vertices.Clear(); uv.Clear(); colors.Clear(); indices.Clear();
            if (effect == EffectKind.Whirlwind)
            {
                if (followTarget != null) transform.position = followTarget.position;
                BuildWhirl(t, alpha);
            }
            else
            {
                transform.position = origin + direction * (characterHeight * travelHeights * t);
                BuildWave(t, alpha);
            }
            mesh.Clear(false);
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uv);
            mesh.SetColors(colors);
            mesh.SetTriangles(indices, 0, false);
            // Bounds are conservative and eliminate per-frame recalculation / culling flicker.
            mesh.bounds = new Bounds(new Vector3(0f,.45f,0f), new Vector3(4f,2.4f,4f));
        }

        private static Color WithAlpha(Color c, float a)
        {
            c.a = Mathf.Clamp01(a);
            return c;
        }

        private void Pair(Vector3 a, Vector3 b, float u, Color c)
        {
            vertices.Add(a); vertices.Add(b);
            uv.Add(new Vector2(0f,u)); uv.Add(new Vector2(1f,u));
            colors.Add(c); colors.Add(c);
        }

        private void JoinStrip(int first, int segments)
        {
            for (int i=0; i<segments; i++)
            {
                int k = first + i*2;
                indices.Add(k); indices.Add(k+2); indices.Add(k+1);
                indices.Add(k+1); indices.Add(k+2); indices.Add(k+3);
            }
        }

        // A tapered, slightly helical sweep; edge softness is evaluated in the shader.
        private void Arc(float radius, float height, float start, float degrees, float width,
            Color tint, float alpha, float rise, int segments=36)
        {
            int first = vertices.Count;
            for (int i=0; i<=segments; i++)
            {
                float u=(float)i/segments;
                float angle=start + degrees*Mathf.Deg2Rad*u;
                Vector3 radial=new Vector3(Mathf.Sin(angle),0f,Mathf.Cos(angle));
                float taper=Mathf.Pow(Mathf.Max(0f,Mathf.Sin(Mathf.PI*u)),.50f);
                float r=radius+.04f*u;
                Vector3 center=radial*r + Vector3.up*(height+rise*(u-.5f));
                float half=width*(.08f+.92f*taper)*.5f;
                Pair(center-radial*half,center+radial*half,u,WithAlpha(tint,alpha*taper));
            }
            JoinStrip(first,segments);
        }

        private void Streak(Vector3 center, Vector3 along, float length, float width, Color tint, float alpha)
        {
            if (along.sqrMagnitude < .0001f) return;
            along.Normalize();
            Vector3 cross=Vector3.Cross(Vector3.up,along);
            if (cross.sqrMagnitude<.0001f) cross=Vector3.right;
            cross.Normalize();
            int first=vertices.Count;
            // pointed ends and bright middle
            Pair(center-along*length*.5f,center-along*length*.5f,0f,WithAlpha(tint,0f));
            Pair(center-cross*width*.5f,center+cross*width*.5f,.5f,WithAlpha(tint,alpha));
            Pair(center+along*length*.5f,center+along*length*.5f,1f,WithAlpha(tint,0f));
            JoinStrip(first,2);
        }

        private void BuildWhirl(float t, float a)
        {
            // 1.85 rotations during the animation's active 26–90 frame interval.
            float p=(55f + 665f*t)*Mathf.Deg2Rad;
            float pulse=.95f+.05f*Mathf.Sin(t*18f);
            // Ground readability ring, a pair of ghost sweeps, then the hot leading blade.
            Arc(.82f,.035f,p,359f,.075f,Blue,a*.24f,0f,64);
            Arc(1.02f,.06f,p-1.6f,285f,.045f,Aqua,a*.25f,0f,48);
            Arc(.87f,.49f,p-2.0f,285f,.34f,Blue,a*.42f,.20f,48);
            Arc(.91f,.51f,p-1.4f,245f,.20f,Aqua,a*.78f,.14f,44);
            Arc(.95f,.53f,p-.82f,208f,.092f,White,a*pulse,.10f,40);
            Arc(.99f,.55f,p-.45f,162f,.047f,Gold,a*.92f,.075f,34);
            Arc(.76f,.37f,p+2.7f,165f,.14f,Blue,a*.58f,-.12f,34);
            Arc(.78f,.39f,p+2.85f,138f,.052f,Aqua,a*.65f,-.10f,30);
            Arc(1.13f,.61f,p+.5f,115f,.028f,Gold,a*.58f,.07f,24);
            for (int i=0;i<24;i++)
            {
                float k=Mathf.Repeat(t*2.7f+i*.618034f,1f);
                float angle=p+i*2.399963f-k*1.5f;
                Vector3 r=new Vector3(Mathf.Sin(angle),0f,Mathf.Cos(angle));
                Vector3 tangent=new Vector3(Mathf.Cos(angle),0f,-Mathf.Sin(angle));
                Vector3 c=r*(.88f+.44f*k)+Vector3.up*(.44f+.24f*Mathf.Sin(i*2.1f)*k);
                float life=Mathf.Sin(Mathf.PI*k);
                Streak(c,tangent+r*.28f,.09f+.25f*k,.025f,i%3==0?Gold:White,a*.72f*life);
            }
        }

        // A crescent with the centre ahead of its hooked tips (local +Z forward).
        private void Crescent(float size, float zOffset, float height, float width, Color tint, float alpha, int segments=44)
        {
            int first=vertices.Count;
            for (int i=0;i<=segments;i++)
            {
                float u=(float)i/segments;
                float theta=Mathf.Lerp(-78f,78f,u)*Mathf.Deg2Rad;
                float taper=Mathf.Pow(Mathf.Max(0f,Mathf.Sin(Mathf.PI*u)),.58f);
                Vector3 radial=new Vector3(Mathf.Sin(theta),0f,Mathf.Cos(theta));
                Vector3 center=new Vector3(radial.x*size,height+.075f*taper,radial.z*size-size*.55f+zOffset);
                float half=width*(.025f+.975f*taper)*.5f;
                Pair(center-radial*half,center+radial*half,u,WithAlpha(tint,alpha*taper));
            }
            JoinStrip(first,segments);
        }

        private void BuildWave(float t, float a)
        {
            float size=Mathf.Lerp(.70f,1.30f,Mathf.SmoothStep(0f,1f,t));
            // Broad blue wake and two ghost crescents behind the cutting edge.
            Crescent(size*.96f,-.52f,.37f,.26f,Blue,a*.16f);
            Crescent(size*.98f,-.26f,.42f,.23f,Blue,a*.34f);
            Crescent(size,0f,.47f,.36f,Blue,a*.64f);
            Crescent(size,0f,.48f,.19f,Aqua,a*.94f);
            Crescent(size,0f,.50f,.075f,White,a);
            Crescent(size*1.025f,.03f,.52f,.034f,Gold,a*.78f);
            for(int i=0;i<20;i++)
            {
                float phase=Mathf.Repeat(t*2.2f+i*.618034f,1f);
                float side=Mathf.Sin(i*2.399963f);
                Vector3 c = new Vector3(side*size*(.6f+.28f*phase),.32f+.20f*Mathf.Abs(side),
                    -.18f-.68f*phase+.20f*(1f-Mathf.Abs(side)));
                Streak(c,new Vector3(side*.16f,0f,1f),.15f+.32f*phase,.025f,
                    i%4==0?Gold:Aqua,a*.7f*Mathf.Sin(Mathf.PI*phase));
            }
        }

        private void OnDestroy()
        {
            if (mesh != null) Destroy(mesh);
            if (ownedMaterial != null) Destroy(ownedMaterial);
        }
    }
}
