using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

public class gore : MonoBehaviour
{
    public gorebody Torso;
    public gorearm LeftArm;
    public gorearm RightArm;
    public gorehead hed;

    [Range(0, 8)] public int Howmuchgorestrands = 4;
    public Material gorestrandmat;
    public Material sinewMaterial;
    public Material woundMaterial;
    public bool leftarmisabletocheesepull = true;
    public bool rightarmisabletocheesepull = true;
    public bool headisabletocheesepull = true;

    [Range(0, 16)] public int sinewStrands = 7;
    public float sinewThickness = 0.014f;
    public Color sinewColor = new Color(0.86f, 0.68f, 0.62f, 1f);
    public float sinewSpread = 0.07f;

    public float strandThickness = 0.06f;
    [Range(0.1f, 5f)] public float strandSize = 1f;
    public AnimationCurve thicknessProfile = new AnimationCurve(
        new Keyframe(0f, 1f), new Keyframe(0.15f, 0.6f), new Keyframe(0.5f, 0.45f),
        new Keyframe(0.85f, 0.6f), new Keyframe(1f, 1f));
    [Range(3, 12)] public int sides = 6;
    [Range(0f, 2f)] public float globSize = 0.8f;

    [Range(4, 16)] public int segments = 10;
    public float endSpread = 0.12f;
    public float fanOut = 0.18f;
    public Color strandColor = new Color(0.45f, 0.01f, 0.03f, 1f);
    public Color strandColorMid = new Color(0.8f, 0.2f, 0.25f, 1f);

    public bool tensionVisuals = true;
    [Range(0f, 1f)] public float tensionStart = 0.55f;
    public float quiver = 0.012f;

    public bool showWound = true;
    public bool woundCircle;
    public bool woundGrow = false;
    public float woundRadius = 0.22f;
    [Range(0.1f, 3f)] public float WoundTorsoSize = 1f;
    [Range(0.1f, 3f)] public float WoundLimbSize = 1f;
    [Range(0f, 0.8f)] public float woundDepth = 0.35f;
    public Color woundColor = new Color(0.10f, 0.0f, 0.01f, 1f);
    public Color woundRimColor = new Color(0.86f, 0.46f, 0.42f, 1f);
    [Range(0, 12)] public int flapsPerSocket = 6;
    public float flapLength = 0.22f;
    public float flapWidth = 0.1f;
    public Color flapColor = new Color(0.9f, 0.5f, 0.46f, 1f);
    [Range(0f, 0.15f)] public float woundPulse = 0.04f;
    public float woundBleedPerSecond = 2.2f;
    [Range(0, 40)] public int ripBurstDroplets = 14;
    public float ripBurstSpeed = 2.4f;

    public float showDistance = 0.12f;
    public float baseLength = 0.3f;
    public float maxStrandLength = 1.2f;
    public float reformDistance = 0.8f;

    [Range(0.8f, 1f)] public float damping = 0.97f;
    [Range(1, 8)] public int constraintIterations = 4;
    public float snapRecoil = 4f;
    public float fallTime = 1.2f;

    public Material dripMaterial;
    public float dripsPerSecond = 0.7f;
    public float dripSize = 0.04f;
    public bool snapSplatter = true;
    [Range(0, 8)] public int snapDroplets = 3;

    public bool bloodSplats = true;
    public Material splatMaterial;
    [Range(4, 200)] public int maxSplats = 48;
    public LayerMask splatSurfaces = ~0;
    public float splatMaxDrop = 6f;
    [Range(0.05f, 2f)] public float splatSize = 0.5f;
    public bool splatGrow = false;
    public float splatLifetime = 0f;
    public float splatFadeTime = 4f;

    public AudioClip[] tearClips;
    public AudioClip[] snapClips;
    [Range(0f, 1f)] public float audioVolume = 1f;
    [Range(0f, 0.5f)] public float pitchVariance = 0.15f;

    public float cullDistance = 0f;
    public bool matchSceneLight = true;

    public event System.Action<Transform> LimbSnapped;
    public event System.Action<Transform> WoundOpened;
    public event System.Action<Transform, Vector3> StrandSnapped;

    public Mesh HeadNormal;
    public Mesh ArmRNormal;
    public Mesh ArmLNormal;

    public Mesh Head;
    public Mesh ArmR;
    public Mesh ArmL;

    public SkinnedMeshRenderer ArmLeft;
    public SkinnedMeshRenderer ArmRight;
    public SkinnedMeshRenderer HeadRenderer;

    public SkinnedMeshRenderer Body;
    public Material Element1;
    public Mesh BodyNormal;
    public Mesh BodyIfAnythingIsbeingPulled;
    public bool anythingPulled;

    enum State { Attached, Falling, Dead }

    class RendState
    {
        public SkinnedMeshRenderer smr;
        public Mesh normalMesh, pulledMesh;
        public Material origMat;
        public bool saved;
    }

    class Tube
    {
        public int sides, ring;
        public float[] cos, sin;
        public int[] tris;
    }

    class Strand
    {
        public GameObject go;
        public MeshRenderer renderer;
        public Mesh mesh;
        public Tube tube;
        public bool isSinew;
        public Vector3[] verts, norms, disp;
        public Vector3[] pos, prev;
        public float angle;
        public float spread;
        public Vector3 side, perp;
        public float bow;
        public float bowMul = 1f;
        public float slack = 1f;
        public float lengthScale;
        public State state;
        public bool shown;
        public bool forceSnap;
        public float segLen;
        public float thin = 1f;
        public float fallTimer;
        public float dripTimer;
        public float globT = 0.25f;
        public float quiverAmp;
        public float quiverPhase;
        public float lastTension = -1f;
    }

    class Flap
    {
        public LineRenderer lr;
        public Vector3[] pos = new Vector3[4], prev = new Vector3[4];
        public float angle, len;
        public bool limbSide, shown;
    }

    class Part
    {
        public Transform part;
        public RendState rs;
        public System.Func<bool> enabled;
        public UnityEvent onSnapped, onStrand, onWound;
        public Vector3 torsoLocal;
        public readonly List<Strand> strands = new List<Strand>();
        public readonly List<Flap> flaps = new List<Flap>();
        public Transform woundT, woundL;
        public float woundSpin;
        public bool woundShown;
        public bool allSnapped;
        public bool firstBroken;
        public float bleedTimer;
        public float nextBurst;
    }

    struct Splat
    {
        public Vector3 point, normal;
        public float time, size;
    }

    static readonly int TensionId = Shader.PropertyToID("_Tension");
    static readonly int LightDirId = Shader.PropertyToID("_GoreLightDir");
    static readonly int LightColorId = Shader.PropertyToID("_GoreLightColor");
    static MaterialPropertyBlock block;

    readonly List<Part> parts = new List<Part>();
    readonly List<Splat> pending = new List<Splat>();
    readonly List<Transform> splatPool = new List<Transform>();
    readonly List<float> splatBirth = new List<float>();
    readonly List<Vector3> splatScale = new List<Vector3>();
    Mesh[] blobMeshes;
    Mesh woundMesh;
    int splatNext;
    Transform container;
    Transform torso;
    ParticleSystem drips;
    Tube ropeTube, sinewTube;
    AudioSource[] voices;
    int voiceNext;
    float lastSnapSound;
    Light sun;
    Camera cam;
    float camTimer;
    bool built;
    bool bodyPulled;
    static readonly List<Material> matBuf = new List<Material>();
    RendState bodyRs;
    readonly Dictionary<Renderer, Material> origElement = new Dictionary<Renderer, Material>();

    const float GlobWidth = 0.09f;
    const float SplatHalf = 1.2f;

    void Start()
    {
        Build();
    }

    void Build()
    {
        built = false;

        if (Torso == null)
        {
            Debug.LogWarning("[gore] Torso (gorebody) is not assigned; disabling.", this);
            enabled = false;
            return;
        }
        if (gorestrandmat == null)
        {
            Debug.LogWarning("[gore] gorestrandmat is not assigned. Run Tools > Gore > Material Studio. Disabling.", this);
            enabled = false;
            return;
        }

        torso = Torso.Pivot;

        container = new GameObject("GoreStrands").transform;
        container.SetPositionAndRotation(Vector3.zero, Quaternion.identity);

        ropeTube = BuildTube(sides);
        sinewTube = BuildTube(4);
        BuildTris(ropeTube);
        BuildTris(sinewTube);
        woundMesh = BuildWound(7);

        blobMeshes = new Mesh[4];
        for (int i = 0; i < blobMeshes.Length; i++)
        {
            if (splatMaterial != null)
                blobMeshes[i] = BuildQuad(i, SplatHalf, Color.Lerp(strandColor, Color.black, 0.2f));
            else
                blobMeshes[i] = BuildJagged(100 + i * 13, 12, 0.5f, 1.0f, 0.3f, 1.6f,
                                            new Color(0.14f, 0f, 0.008f, 1f), new Color(0.30f, 0.01f, 0.02f, 1f));
        }

        BuildDrips();
        BuildAudio();
        FindSun();

        if (LeftArm != null)  AddPart(LeftArm.Pivot,  Torso.leftArmSocket,  () => leftarmisabletocheesepull,  LeftArm.onStrandsSnapped,  LeftArm.onStrandSnapped,  LeftArm.onWoundOpened, ArmLeft, ArmLNormal, ArmL);
        if (RightArm != null) AddPart(RightArm.Pivot, Torso.rightArmSocket, () => rightarmisabletocheesepull, RightArm.onStrandsSnapped, RightArm.onStrandSnapped, RightArm.onWoundOpened, ArmRight, ArmRNormal, ArmR);
        if (hed != null)      AddPart(hed.Pivot,      Torso.headSocket,     () => headisabletocheesepull,      hed.onStrandsSnapped,      hed.onStrandSnapped,      hed.onWoundOpened, HeadRenderer, HeadNormal, Head);

        bodyPulled = false;
        bodyRs = new RendState { smr = Body, normalMesh = BodyNormal, pulledMesh = BodyIfAnythingIsbeingPulled };
        if (bodyRs.normalMesh == null && Body != null)
        {
            if (Body.sharedMesh != BodyIfAnythingIsbeingPulled) bodyRs.normalMesh = Body.sharedMesh;
            else Debug.LogWarning("[gore] BodyNormal is empty and the body starts on the pulled mesh", this);
        }
        if (Body == null) Debug.LogWarning("[gore] Body (SkinnedMeshRenderer) is not assigned, body mesh will not swap", this);
        else if (bodyRs.pulledMesh == null) Debug.LogWarning("[gore] BodyIfAnythingIsbeingPulled is empty, body mesh will not swap", this);
        else if (bodyRs.normalMesh == null) Debug.LogWarning("[gore] BodyNormal is empty, body mesh will not swap back", this);

        foreach (var p in parts)
        {
            ApplyRend(p.rs, false, true);
            ApplyElement(p.part, false);
        }
        ApplyRend(bodyRs, false, true);

        built = true;
    }

    void Teardown()
    {
        foreach (var p in parts)
            foreach (var s in p.strands)
                if (s.mesh != null) Destroy(s.mesh);
        parts.Clear();
        pending.Clear();
        splatPool.Clear();
        splatBirth.Clear();
        splatScale.Clear();
        splatNext = 0;
        if (blobMeshes != null) foreach (var m in blobMeshes) if (m != null) Destroy(m);
        blobMeshes = null;
        if (woundMesh != null) Destroy(woundMesh);
        woundMesh = null;
        if (container != null) Destroy(container.gameObject);
        container = null;
        built = false;
    }

    public void Rebuild()
    {
        Teardown();
        enabled = true;
        Build();
    }

    public void Heal()
    {
        pending.Clear();
        foreach (var p in parts)
        {
            foreach (var s in p.strands)
            {
                s.state = State.Attached;
                s.shown = false;
                s.forceSnap = false;
                s.fallTimer = 0f;
                s.renderer.enabled = false;
            }
            foreach (var f in p.flaps) { f.lr.enabled = false; f.shown = false; }
            if (p.woundT != null) p.woundT.gameObject.SetActive(false);
            if (p.woundL != null) p.woundL.gameObject.SetActive(false);
            p.woundShown = false;
            p.allSnapped = false;
            p.firstBroken = false;
            ApplyRend(p.rs, false, true);
            ApplyElement(p.part, false);
        }
        for (int i = 0; i < splatPool.Count; i++)
        {
            splatPool[i].gameObject.SetActive(false);
            splatBirth[i] = -1f;
        }
        splatNext = 0;
        bodyPulled = false;
        ApplyRend(bodyRs, false, true);
    }

    void UpdateBody()
    {
        bool any = false;
        foreach (var p in parts)
        {
            bool pulled = p.woundShown || p.allSnapped;
            if (pulled) any = true;
            ApplyRend(p.rs, pulled, true);
        }

        if (any != anythingPulled)
        {
            anythingPulled = any;
            if (any)
                foreach (var p in parts)
                    if (p.woundShown || p.allSnapped) { Debug.Log("[gore] body pulled by " + p.part.name, this); break; }
        }
        bodyPulled = any;
        ApplyRend(bodyRs, any, true);
    }

    void ApplyElement(Transform root, bool pulled)
    {
        if (root == null) return;
        foreach (var r in root.GetComponentsInChildren<Renderer>(true))
        {
            var mats = r.sharedMaterials;
            if (mats.Length < 2) continue;
            if (!origElement.ContainsKey(r)) origElement[r] = mats[1];
            var m = pulled ? Element1 : origElement[r];
            if (m != null && mats[1] != m)
            {
                mats[1] = m;
                r.sharedMaterials = mats;
            }
        }
    }

    void ApplyRend(RendState r, bool pulled, bool withMaterial = true)
    {
        if (r == null || r.smr == null) return;

        if (!r.saved)
        {
            r.smr.GetSharedMaterials(matBuf);
            if (matBuf.Count > 1)
            {
                r.origMat = matBuf[1];
                r.saved = true;
            }
        }

        var mesh = pulled ? r.pulledMesh : r.normalMesh;
        if (mesh != null && r.smr.sharedMesh != mesh) r.smr.sharedMesh = mesh;

        if (!withMaterial) return;

        r.smr.GetSharedMaterials(matBuf);
        if (matBuf.Count < 2) return;

        var m = pulled ? Element1 : r.origMat;
        if (m != null && matBuf[1] != m)
        {
            var arr = r.smr.sharedMaterials;
            arr[1] = m;
            r.smr.sharedMaterials = arr;
        }
    }

    public void SnapAll(Transform limb)
    {
        foreach (var p in parts)
        {
            if (p.part != limb) continue;
            foreach (var s in p.strands)
                if (s.state == State.Attached) s.forceSnap = true;
        }
    }

    public void SnapAll(gorearm a) { if (a != null) SnapAll(a.Pivot); }
    public void SnapAll(gorehead h) { if (h != null) SnapAll(h.Pivot); }

    public void Burst(Vector3 position, Vector3 direction, int droplets)
    {
        if (!built) return;
        for (int i = 0; i < droplets; i++)
        {
            Vector3 v = (direction.normalized + Random.insideUnitSphere * 0.7f) * Random.Range(0.4f, 1f) * ripBurstSpeed;
            EmitDrip(position + Random.insideUnitSphere * 0.03f, v, dripSize * Random.Range(0.8f, 1.8f));
        }
    }

    void OnEnable()  { if (container != null) container.gameObject.SetActive(true); }
    void OnDisable() { if (container != null) container.gameObject.SetActive(false); }
    void OnDestroy() { Teardown(); }

    void FindSun()
    {
        sun = RenderSettings.sun;
        if (sun != null) return;
#if UNITY_2023_1_OR_NEWER
        var lights = FindObjectsByType<Light>(FindObjectsSortMode.None);
#else
        var lights = FindObjectsOfType<Light>();
#endif
        foreach (var l in lights)
            if (l.type == LightType.Directional) { sun = l; break; }
    }

    void BuildAudio()
    {
        voices = new AudioSource[4];
        for (int i = 0; i < voices.Length; i++)
        {
            var go = new GameObject("GoreVoice");
            go.transform.SetParent(container, false);
            var a = go.AddComponent<AudioSource>();
            a.playOnAwake = false;
            a.spatialBlend = 1f;
            a.maxDistance = 25f;
            a.rolloffMode = AudioRolloffMode.Linear;
            voices[i] = a;
        }
    }

    void PlayAt(AudioClip[] clips, Vector3 position, float volume)
    {
        if (clips == null || clips.Length == 0 || voices == null) return;
        var c = clips[Random.Range(0, clips.Length)];
        if (c == null) return;
        var v = voices[voiceNext];
        voiceNext = (voiceNext + 1) % voices.Length;
        v.transform.position = position;
        v.pitch = 1f + Random.Range(-pitchVariance, pitchVariance);
        v.PlayOneShot(c, volume * audioVolume);
    }

    void BuildDrips()
    {
        var go = new GameObject("GoreDrips");
        go.transform.SetParent(container, false);
        drips = go.AddComponent<ParticleSystem>();
        drips.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = drips.main;
        main.playOnAwake = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.gravityModifier = 1f;
        main.maxParticles = 200;
        main.startLifetime = 1.2f;

        var em = drips.emission; em.enabled = false;
        var sh = drips.shape; sh.enabled = false;

        var r = go.GetComponent<ParticleSystemRenderer>();
        r.renderMode = ParticleSystemRenderMode.Stretch;
        r.velocityScale = 0.05f;
        r.lengthScale = 2f;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
        r.sharedMaterial = dripMaterial != null ? dripMaterial : gorestrandmat;

        drips.Play();
    }

    static Tube BuildTube(int sides)
    {
        int ring = sides + 1;
        var t = new Tube { sides = sides, ring = ring, cos = new float[ring], sin = new float[ring] };
        for (int j = 0; j < ring; j++)
        {
            float a = j * Mathf.PI * 2f / sides;
            t.cos[j] = Mathf.Cos(a);
            t.sin[j] = Mathf.Sin(a);
        }
        return t;
    }

    void BuildTris(Tube t)
    {
        t.tris = new int[segments * t.sides * 6];
        int k = 0;
        for (int i = 0; i < segments; i++)
        {
            for (int j = 0; j < t.sides; j++)
            {
                int a = i * t.ring + j;
                int b = a + 1;
                int c = (i + 1) * t.ring + j;
                int d = c + 1;
                t.tris[k++] = a; t.tris[k++] = b; t.tris[k++] = c;
                t.tris[k++] = c; t.tris[k++] = b; t.tris[k++] = d;
            }
        }
    }

    Mesh BuildWound(int seed)
    {
        int n = woundCircle ? 64 : 16;
        var rng = new System.Random(seed);
        System.Func<float, float, float> R = (a, b) => woundCircle ? (a + b) * 0.5f : Mathf.Lerp(a, b, (float)rng.NextDouble());

        var v = new List<Vector3>();
        var c = new List<Color>();
        v.Add(new Vector3(0, 0, -0.9f * woundDepth)); c.Add(new Color(woundColor.r * 0.5f, woundColor.g * 0.5f, woundColor.b * 0.5f, 1f));

        for (int i = 0; i < n; i++)
        {
            float a = (i + R(-0.2f, 0.2f)) * Mathf.PI * 2f / n; float r = 0.38f * R(0.8f, 1.2f);
            v.Add(new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, -0.65f * woundDepth)); c.Add(woundColor);
        }
        Color wall = Color.Lerp(woundColor, strandColor, 0.7f);
        for (int i = 0; i < n; i++)
        {
            float a = (i + R(-0.25f, 0.25f)) * Mathf.PI * 2f / n; float r = 0.7f * R(0.85f, 1.15f);
            v.Add(new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, -0.2f * woundDepth)); c.Add(wall);
        }
        for (int i = 0; i < n; i++)
        {
            float a = (i + R(-0.3f, 0.3f)) * Mathf.PI * 2f / n;
            bool spike = !woundCircle && i % 3 == 1;
            float r = woundCircle ? 1f : spike ? R(1.15f, 1.45f) : R(0.85f, 1.05f);
            float z = woundCircle ? 0f : spike ? R(0.12f, 0.3f) : R(0.0f, 0.08f);
            v.Add(new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, z));
            c.Add(Color.Lerp(woundRimColor, strandColorMid, R(0f, 0.5f)));
        }

        var t = new List<int>();
        for (int i = 0; i < n; i++)
        {
            int j = (i + 1) % n;
            int A0 = 1 + i, A1 = 1 + j, B0 = 1 + n + i, B1 = 1 + n + j, C0 = 1 + 2 * n + i, C1 = 1 + 2 * n + j;
            t.Add(0);  t.Add(A1); t.Add(A0);
            t.Add(A0); t.Add(A1); t.Add(B0); t.Add(B0); t.Add(A1); t.Add(B1);
            t.Add(B0); t.Add(B1); t.Add(C0); t.Add(C0); t.Add(B1); t.Add(C1);
        }

        var front = new Mesh();
        front.SetVertices(v); front.SetTriangles(t, 0); front.RecalculateNormals();
        var fn = front.normals;
        Destroy(front);

        int cnt = v.Count;
        var verts = new Vector3[cnt * 2]; var norms = new Vector3[cnt * 2]; var cols = new Color[cnt * 2]; var uvs = new Vector2[cnt * 2];
        for (int i = 0; i < cnt; i++)
        {
            var uv = new Vector2(v[i].x * 0.35f + 0.5f, v[i].y * 0.35f + 0.5f);
            verts[i] = v[i]; norms[i] = fn[i]; cols[i] = c[i]; uvs[i] = uv;
            verts[cnt + i] = v[i]; norms[cnt + i] = -fn[i]; cols[cnt + i] = c[i]; uvs[cnt + i] = uv;
        }
        var tris = new int[t.Count * 2];
        for (int i = 0; i < t.Count; i += 3)
        {
            tris[i] = t[i]; tris[i + 1] = t[i + 1]; tris[i + 2] = t[i + 2];
            tris[t.Count + i] = cnt + t[i]; tris[t.Count + i + 1] = cnt + t[i + 2]; tris[t.Count + i + 2] = cnt + t[i + 1];
        }
        var m = new Mesh { name = "GoreWound" };
        m.vertices = verts; m.normals = norms; m.colors = cols; m.uv = uvs; m.triangles = tris;
        m.RecalculateBounds();
        return m;
    }

    static Mesh BuildQuad(int variant, float half, Color tint)
    {
        float ox = (variant & 1) * 0.5f;
        float oy = ((variant >> 1) & 1) * 0.5f;
        var m = new Mesh { name = "GoreSplat" };
        m.vertices = new[]
        {
            new Vector3(-half, -half, 0f), new Vector3(half, -half, 0f),
            new Vector3(half, half, 0f), new Vector3(-half, half, 0f)
        };
        m.uv = new[]
        {
            new Vector2(ox, oy), new Vector2(ox + 0.5f, oy),
            new Vector2(ox + 0.5f, oy + 0.5f), new Vector2(ox, oy + 0.5f)
        };
        m.normals = new[] { Vector3.forward, Vector3.forward, Vector3.forward, Vector3.forward };
        m.colors = new[] { tint, tint, tint, tint };
        m.triangles = new[] { 0, 3, 2, 0, 2, 1 };
        m.RecalculateBounds();
        return m;
    }

    static Mesh BuildJagged(int seed, int lobes, float rMin, float rMax, float spikeChance, float spikeMul,
                            Color centerCol, Color edgeCol)
    {
        var rng = new System.Random(seed);
        int n = lobes;
        var verts = new Vector3[n + 1];
        var norms = new Vector3[n + 1];
        var cols = new Color[n + 1];
        var uvs = new Vector2[n + 1];
        var tris = new int[n * 3];

        verts[0] = Vector3.zero; norms[0] = Vector3.forward; cols[0] = centerCol; uvs[0] = new Vector2(0.5f, 0.5f);
        for (int i = 0; i < n; i++)
        {
            float a = (i + (float)rng.NextDouble() * 0.5f) * Mathf.PI * 2f / n;
            float r = Mathf.Lerp(rMin, rMax, (float)rng.NextDouble());
            if (rng.NextDouble() < spikeChance) r = spikeMul * Mathf.Lerp(0.8f, 1f, (float)rng.NextDouble());
            verts[1 + i] = new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0f);
            norms[1 + i] = Vector3.forward;
            cols[1 + i] = edgeCol;
            uvs[1 + i] = new Vector2(Mathf.Cos(a) * r * 0.3f + 0.5f, Mathf.Sin(a) * r * 0.3f + 0.5f);
        }
        for (int i = 0; i < n; i++)
        {
            tris[i * 3] = 0;
            tris[i * 3 + 1] = 1 + (i + 1) % n;
            tris[i * 3 + 2] = 1 + i;
        }
        var m = new Mesh { name = "GoreJagged" };
        m.vertices = verts; m.normals = norms; m.colors = cols; m.uv = uvs; m.triangles = tris;
        m.RecalculateBounds();
        return m;
    }

    void AddPart(Transform t, Transform socket, System.Func<bool> isEnabled, UnityEvent onSnapped, UnityEvent onStrand, UnityEvent onWound, SkinnedMeshRenderer smr, Mesh normalMesh, Mesh pulledMesh)
    {
        var attachWorld = socket != null ? socket.position : t.position;
        var p = new Part
        {
            part = t,
            rs = new RendState { smr = smr, normalMesh = normalMesh, pulledMesh = pulledMesh },
            enabled = isEnabled,
            onSnapped = onSnapped,
            onStrand = onStrand,
            onWound = onWound,
            torsoLocal = torso.InverseTransformPoint(attachWorld),
            woundSpin = Random.Range(0f, 360f),
            bleedTimer = Random.Range(0.2f, 1f)
        };

        var ropeGrad = new Gradient();
        ropeGrad.SetKeys(
            new[] { new GradientColorKey(strandColor, 0f), new GradientColorKey(strandColorMid, 0.5f), new GradientColorKey(strandColor, 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
        var sinewGrad = new Gradient();
        sinewGrad.SetKeys(
            new[] { new GradientColorKey(strandColor, 0f), new GradientColorKey(sinewColor * 0.8f, 0.18f),
                    new GradientColorKey(sinewColor, 0.5f), new GradientColorKey(sinewColor * 0.8f, 0.82f), new GradientColorKey(strandColor, 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });

        float phase = Random.value * Mathf.PI * 2f;
        for (int i = 0; i < Howmuchgorestrands; i++)
            p.strands.Add(MakeStrand(false, phase + i * Mathf.PI * 2f / Mathf.Max(1, Howmuchgorestrands), endSpread, ropeGrad));

        float phase2 = Random.value * Mathf.PI * 2f;
        for (int i = 0; i < sinewStrands; i++)
        {
            float ang = phase2 + (i + Random.Range(-0.35f, 0.35f)) * Mathf.PI * 2f / Mathf.Max(1, sinewStrands);
            p.strands.Add(MakeStrand(true, ang, sinewSpread * Random.Range(0.4f, 1f), sinewGrad));
        }

        p.woundT = MakeWound("WoundTorso");
        p.woundL = MakeWound("WoundLimb");

        var flapMat = woundMaterial != null ? woundMaterial : gorestrandmat;
        var flapGrad = new Gradient();
        flapGrad.SetKeys(
            new[] { new GradientColorKey(strandColor, 0f), new GradientColorKey(strandColorMid, 0.45f), new GradientColorKey(flapColor, 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
        var flapWidthCurve = new AnimationCurve(new Keyframe(0f, 0.55f), new Keyframe(0.3f, 1f), new Keyframe(0.75f, 0.7f), new Keyframe(1f, 0.05f));

        for (int side = 0; side < 2; side++)
        {
            int flapCount = woundCircle ? 0 : flapsPerSocket;
            for (int i = 0; i < flapCount; i++)
            {
                var go = new GameObject("flap");
                go.transform.SetParent(container, false);
                var lr = go.AddComponent<LineRenderer>();
                lr.useWorldSpace = true;
                lr.positionCount = 4;
                lr.sharedMaterial = flapMat;
                lr.widthCurve = flapWidthCurve;
                lr.colorGradient = flapGrad;
                lr.numCapVertices = 0;
                lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                lr.receiveShadows = false;
                lr.enabled = false;
                p.flaps.Add(new Flap
                {
                    lr = lr,
                    limbSide = side == 1,
                    angle = (i + (woundCircle ? 0f : Random.Range(-0.3f, 0.3f))) * Mathf.PI * 2f / Mathf.Max(1, flapsPerSocket),
                    len = flapLength * (woundCircle ? 1f : Random.Range(0.6f, 1.3f))
                });
            }
        }

        parts.Add(p);
    }

    Strand MakeStrand(bool sinew, float angle, float spread, Gradient grad)
    {
        var tube = sinew ? sinewTube : ropeTube;
        int rings = segments + 1;
        int count = rings * tube.ring;

        var go = new GameObject(sinew ? "sinew" : "strand");
        go.transform.SetParent(container, false);
        var mf = go.AddComponent<MeshFilter>();
        var mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterial = sinew && sinewMaterial != null ? sinewMaterial : gorestrandmat;
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        mr.receiveShadows = false;
        mr.enabled = false;

        var uv = new Vector2[count];
        var col = new Color[count];
        float tint = Random.Range(0.85f, 1.1f);
        for (int r = 0; r < rings; r++)
        {
            float u = r / (float)segments;
            Color c = grad.Evaluate(u) * tint;
            c.a = 1f;
            for (int j = 0; j < tube.ring; j++)
            {
                uv[r * tube.ring + j] = new Vector2(j / (float)tube.sides, u);
                col[r * tube.ring + j] = c;
            }
        }

        var mesh = new Mesh { name = sinew ? "GoreSinew" : "GoreStrand" };
        mesh.MarkDynamic();
        mesh.vertices = new Vector3[count];
        mesh.uv = uv;
        mesh.colors = col;
        mesh.triangles = tube.tris;
        mf.sharedMesh = mesh;

        return new Strand
        {
            go = go,
            renderer = mr,
            mesh = mesh,
            tube = tube,
            isSinew = sinew,
            verts = new Vector3[count],
            norms = new Vector3[count],
            disp = new Vector3[rings],
            pos = new Vector3[rings],
            prev = new Vector3[rings],
            angle = angle,
            spread = spread,
            bowMul = sinew ? 0.5f : 1f,
            slack = sinew ? Random.Range(1f, 1.3f) : 1f,
            lengthScale = sinew ? Random.Range(0.65f, 1.35f) : Random.Range(0.8f, 1.2f),
            dripTimer = Random.Range(0.2f, 1.2f),
            globT = Random.Range(0.15f, 0.4f),
            quiverPhase = Random.Range(0f, 100f)
        };
    }

    Transform MakeWound(string name)
    {
        var go = new GameObject(name);
        go.transform.SetParent(container, false);
        go.AddComponent<MeshFilter>().sharedMesh = woundMesh;
        var mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterial = woundMaterial != null ? woundMaterial : gorestrandmat;
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        mr.receiveShadows = false;
        go.SetActive(false);
        return go.transform;
    }

    bool Culled()
    {
        if (cullDistance <= 0f) return false;
        camTimer -= Time.unscaledDeltaTime;
        if ((cam == null || !cam.isActiveAndEnabled) && camTimer <= 0f)
        {
            cam = Camera.main;
            camTimer = 1f;
        }
        if (cam == null) return false;
        return (cam.transform.position - torso.position).sqrMagnitude > cullDistance * cullDistance;
    }

    void UpdateLight()
    {
        if (!matchSceneLight || sun == null || !sun.isActiveAndEnabled) return;
        Shader.SetGlobalVector(LightDirId, -sun.transform.forward);
        Shader.SetGlobalColor(LightColorId, sun.color * Mathf.Clamp(sun.intensity, 0.3f, 1.6f));
    }

    void LateUpdate()
    {
        if (!built || torso == null) return;

        if (Culled())
        {
            if (container.gameObject.activeSelf) container.gameObject.SetActive(false);
            return;
        }
        if (!container.gameObject.activeSelf) container.gameObject.SetActive(true);

        float dt = Mathf.Min(Time.deltaTime, 0.033f);
        if (dt <= 0f) return;

        UpdateLight();
        ProcessSplats();
        AnimateSplats();

        foreach (var p in parts)
        {
            if (p.part == null) continue;

            bool on = p.enabled();
            Vector3 centerA = torso.TransformPoint(p.torsoLocal);
            float dist = Vector3.Distance(centerA, p.part.position);

            Vector3 axis = p.part.position - centerA;
            axis = axis.sqrMagnitude > 1e-8f ? axis.normalized : torso.up;
            Vector3 refv = Mathf.Abs(Vector3.Dot(axis, Vector3.up)) < 0.9f ? Vector3.up : Vector3.right;
            Vector3 u1 = Vector3.Cross(axis, refv).normalized;
            Vector3 u2 = Vector3.Cross(axis, u1);

            int notAttached = 0;
            foreach (var s in p.strands)
            {
                if (!on) { s.renderer.enabled = false; s.shown = false; if (s.state != State.Attached) notAttached++; continue; }

                float ca = Mathf.Cos(s.angle), sa = Mathf.Sin(s.angle);
                Vector3 side = u1 * ca + u2 * sa;
                s.side = side;
                s.perp = u2 * ca - u1 * sa;
                Vector3 a = centerA + side * s.spread;
                Vector3 b = p.part.position + side * (s.spread * 0.6f);

                switch (s.state)
                {
                    case State.Attached: UpdateAttached(p, s, a, b, dist, dt); break;
                    case State.Falling:  UpdateFalling(s, dt); break;
                    case State.Dead:
                        if (dist < reformDistance) { s.state = State.Attached; s.shown = false; }
                        break;
                }
                if (s.state != State.Attached) notAttached++;
            }

            UpdateWound(p, on, centerA, axis, u1, u2, dist, dt);

            bool all = on && p.strands.Count > 0 && notAttached == p.strands.Count;
            if (all && !p.allSnapped)
            {
                LimbSnapped?.Invoke(p.part);
                p.onSnapped?.Invoke();
            }
            if (all) p.firstBroken = false;
            p.allSnapped = all;
        }

        UpdateBody();
    }

    void AnimateSplats()
    {
        bool fading = splatLifetime > 0f;
        for (int i = 0; i < splatPool.Count; i++)
        {
            float birth = splatBirth[i];
            if (birth < 0f) continue;
            float age = Time.time - birth;
            bool growing = splatGrow && age < 0.3f;
            bool dying = fading && age > splatLifetime;
            if (!growing && !dying) continue;

            float k = 1f;
            if (growing) k = Mathf.SmoothStep(0.25f, 1f, Mathf.Min(1f, age / 0.22f));
            if (dying)
            {
                float f = 1f - (age - splatLifetime) / Mathf.Max(0.1f, splatFadeTime);
                if (f <= 0f)
                {
                    splatPool[i].gameObject.SetActive(false);
                    splatBirth[i] = -1f;
                    continue;
                }
                k *= f;
            }
            splatPool[i].localScale = splatScale[i] * k;
        }
    }

    void SetTension(Strand s, float t)
    {
        if (!tensionVisuals) return;
        if (Mathf.Abs(t - s.lastTension) < 0.02f) return;
        s.lastTension = t;
        if (block == null) block = new MaterialPropertyBlock();
        s.renderer.GetPropertyBlock(block);
        block.SetFloat(TensionId, t);
        s.renderer.SetPropertyBlock(block);
    }

    void UpdateAttached(Part p, Strand s, Vector3 a, Vector3 b, float dist, float dt)
    {
        float limit = maxStrandLength * s.lengthScale;
        int n = segments;

        if (!p.firstBroken && !s.shown && dist > showDistance && (!s.isSinew || Howmuchgorestrands == 0))
        {
            p.firstBroken = true;
            s.forceSnap = true;
        }

        if (s.forceSnap)
        {
            s.forceSnap = false;
            float lf = baseLength * s.slack;
            s.segLen = Mathf.Max(lf, dist * 1.03f) / n;
            s.thin = 1f;
            s.bow = fanOut * s.bowMul * 0.6f;
            if (!s.shown) { InitStraight(s, a, b); s.shown = true; }
            s.renderer.enabled = true;
            SetTension(s, 1f);
            Snap(p, s, a, b);
            return;
        }

        if (dist >= limit && s.shown) { Snap(p, s, a, b); return; }

        if (dist <= showDistance)
        {
            s.renderer.enabled = false;
            s.shown = false;
            p.firstBroken = false;
            return;
        }

        if (!s.shown) { InitStraight(s, a, b); s.shown = true; }

        float loose = baseLength * s.slack;
        float ropeLen = Mathf.Max(loose, dist * 1.03f);
        s.segLen = ropeLen / n;
        s.thin = Mathf.Clamp(loose / ropeLen, 0.3f, 1f);

        float stretch = Mathf.InverseLerp(loose, limit, dist);
        float tv = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(tensionStart, 1f, stretch));
        s.bow = fanOut * s.bowMul * Mathf.Lerp(1f, 0.2f, stretch);
        s.quiverAmp = quiver * tv * tv;
        SetTension(s, tv);

        s.pos[0] = s.prev[0] = a;
        s.pos[n] = s.prev[n] = b;

        Integrate(s, 1, n - 1, dt);
        Constrain(s, true, true);

        int low = 1;
        for (int i = 2; i < n; i++) if (s.pos[i].y < s.pos[low].y) low = i;
        s.globT = Mathf.MoveTowards(s.globT, low / (float)n, dt * 0.25f);

        s.dripTimer -= dt;
        float rate = s.isSinew ? dripsPerSecond * 0.35f : dripsPerSecond;
        if (rate > 0f && s.dripTimer <= 0f)
        {
            s.dripTimer = Random.Range(0.5f, 1.5f) / rate;
            int gi = Mathf.Clamp(Mathf.RoundToInt(s.globT * n), 1, n - 1);
            EmitDrip(s.pos[gi], Vector3.down * 0.2f, dripSize * (s.isSinew ? 0.6f : 1f));
            s.globT = Random.Range(0.12f, 0.3f);
        }

        UpdateMesh(s, 1f, s.isSinew ? 0f : globSize);
        s.renderer.enabled = true;
    }

    void UpdateFalling(Strand s, float dt)
    {
        s.fallTimer += dt;
        if (s.fallTimer >= fallTime)
        {
            s.renderer.enabled = false;
            s.state = State.Dead;
            return;
        }

        s.quiverAmp = 0f;
        Integrate(s, 0, segments, dt);
        Constrain(s, false, false);

        UpdateMesh(s, 1f - s.fallTimer / fallTime, 0f);
    }

    void Snap(Part p, Strand s, Vector3 a, Vector3 b)
    {
        s.state = State.Falling;
        s.fallTimer = 0f;
        s.quiverAmp = 0f;

        int n = segments;
        for (int i = 0; i <= n; i++)
        {
            Vector3 d = s.side * (s.bow * Mathf.Sin(Mathf.PI * i / n));
            s.pos[i] += d; s.prev[i] += d;
        }
        s.bow = 0f;
        Vector3 toA = (a - b).normalized;
        Vector3 toB = -toA;

        for (int i = 0; i <= n; i++)
        {
            Vector3 dir = i <= n / 2 ? toA : toB;
            Vector3 lateral = s.perp * Random.Range(-0.35f, 0.35f);
            s.prev[i] = s.pos[i] - (dir + lateral) * (snapRecoil * 0.016f);
        }

        Vector3 mid = s.pos[n / 2];

        if (snapSplatter)
        {
            int count = s.isSinew ? Mathf.Min(1, snapDroplets) : snapDroplets;
            for (int k = 0; k < count; k++)
            {
                int idx = Random.Range(1, n);
                Vector3 v = Random.onUnitSphere * Random.Range(0.5f, 2.2f);
                EmitDrip(s.pos[idx], v, dripSize * Random.Range(0.8f, 1.6f));
            }
        }

        if (Time.time - lastSnapSound > 0.04f && (!s.isSinew || Random.value < 0.35f))
        {
            lastSnapSound = Time.time;
            PlayAt(snapClips, mid, s.isSinew ? 0.5f : 1f);
        }

        StrandSnapped?.Invoke(p.part, mid);
        p.onStrand?.Invoke();
    }

    void WoundBurst(Part p, Vector3 centerA, Vector3 axis)
    {
        for (int i = 0; i < ripBurstDroplets; i++)
        {
            bool limb = (i & 1) == 1;
            Vector3 origin = limb ? p.part.position : centerA;
            Vector3 dir = limb ? -axis : axis;
            Vector3 v = (dir * Random.Range(0.4f, 1f) + Random.insideUnitSphere * 0.7f).normalized * Random.Range(0.4f, 1f) * ripBurstSpeed;
            EmitDrip(origin + Random.insideUnitSphere * woundRadius * 0.4f, v, dripSize * Random.Range(0.8f, 1.8f));
        }
        PlayAt(tearClips, centerA, 1f);
        WoundOpened?.Invoke(p.part);
        p.onWound?.Invoke();
    }

    void UpdateWound(Part p, bool on, Vector3 centerA, Vector3 axis, Vector3 u1, Vector3 u2, float dist, float dt)
    {
        float k = on ? Mathf.Clamp01((dist - showDistance * 0.8f) / (showDistance * 1.5f)) : 0f;
        bool show = k > 0.001f;

        if (p.woundShown != show)
        {
            p.woundShown = show;
            ApplyElement(p.part, show);
            bool wv = show && showWound;
            if (p.woundT != null) p.woundT.gameObject.SetActive(wv);
            if (p.woundL != null) p.woundL.gameObject.SetActive(wv);
            if (show && Time.time >= p.nextBurst)
            {
                p.nextBurst = Time.time + 1f;
                WoundBurst(p, centerA, axis);
            }
        }
        if (show && showWound)
        {
            float pulse = 1f + woundPulse * Mathf.Sin(Time.time * 2.6f + p.woundSpin);
            float r = woundRadius * (woundGrow ? Mathf.Lerp(0.5f, 1f, k) : 1f) * pulse;
            float rt = r * WoundTorsoSize;
            float rl = r * WoundLimbSize;
            Quaternion spin = Quaternion.AngleAxis(p.woundSpin, Vector3.forward);
            p.woundT.SetPositionAndRotation(centerA + axis * 0.012f, Quaternion.LookRotation(axis) * spin);
            p.woundT.localScale = new Vector3(rt, rt, rt);
            p.woundL.SetPositionAndRotation(p.part.position - axis * 0.012f, Quaternion.LookRotation(-axis) * spin);
            p.woundL.localScale = new Vector3(rl, rl, rl);
        }

        if (show && showWound && woundBleedPerSecond > 0f)
        {
            p.bleedTimer -= dt;
            if (p.bleedTimer <= 0f)
            {
                p.bleedTimer = Random.Range(0.6f, 1.4f) / (woundBleedPerSecond * Mathf.Max(0.2f, k));
                float ang = Random.value * Mathf.PI * 2f;
                bool limbSide = Random.value < 0.5f;
                Vector3 rim = (u1 * Mathf.Cos(ang) + u2 * Mathf.Sin(ang)) * woundRadius * 0.7f * (limbSide ? WoundLimbSize : WoundTorsoSize);
                Vector3 c = limbSide ? p.part.position : centerA;
                EmitDrip(c + rim, Vector3.down * 0.15f, dripSize * Random.Range(0.8f, 1.3f));
            }
        }

        Vector3 g = Physics.gravity * (dt * dt);
        foreach (var f in p.flaps)
        {
            if (!show)
            {
                if (f.shown) { f.lr.enabled = false; f.shown = false; }
                continue;
            }

            Vector3 center = f.limbSide ? p.part.position : centerA;
            Vector3 anchor = center + (u1 * Mathf.Cos(f.angle) + u2 * Mathf.Sin(f.angle)) * (woundRadius * 0.85f * (f.limbSide ? WoundLimbSize : WoundTorsoSize));
            Vector3 outDir = f.limbSide ? -axis : axis;

            if (!f.shown)
            {
                for (int i = 0; i < 4; i++) f.pos[i] = f.prev[i] = anchor + outDir * (f.len / 3f * i * 0.5f);
                f.shown = true;
            }

            f.pos[0] = f.prev[0] = anchor;
            for (int i = 1; i < 4; i++)
            {
                Vector3 pp = f.pos[i];
                Vector3 v = (pp - f.prev[i]) * 0.94f;
                f.prev[i] = pp;
                f.pos[i] = pp + v + g + outDir * (0.6f * dt * dt);
            }
            float seg = f.len / 3f;
            for (int it = 0; it < 3; it++)
            {
                for (int i = 0; i < 3; i++)
                {
                    Vector3 d = f.pos[i + 1] - f.pos[i];
                    float len = d.magnitude;
                    if (len < 1e-5f) continue;
                    Vector3 corr = d * ((len - seg) / len);
                    if (i == 0) f.pos[i + 1] -= corr;
                    else { f.pos[i] += corr * 0.5f; f.pos[i + 1] -= corr * 0.5f; }
                }
            }
            f.lr.SetPositions(f.pos);
            f.lr.widthMultiplier = flapWidth * Mathf.Lerp(0.5f, 1f, k);
            f.lr.enabled = showWound;
        }
    }

    void UpdateMesh(Strand s, float fade, float glob)
    {
        int n = segments;
        int ring = s.tube.ring;
        float diameter = (s.isSinew ? sinewThickness : strandThickness) * strandSize;
        float baseRadius = 0.5f * diameter * s.thin * fade;
        float q = s.quiverAmp;
        float qt = Time.time * 47f + s.quiverPhase;

        Vector3 min = s.pos[0], max = min;
        for (int i = 0; i <= n; i++)
        {
            float w = Mathf.Sin(Mathf.PI * i / n);
            Vector3 d = s.pos[i] + s.side * (s.bow * w);
            if (q > 0.0005f)
                d += (s.side * Mathf.Sin(qt + i * 1.9f) + s.perp * Mathf.Cos(qt * 1.3f + i * 2.3f)) * (q * w);
            s.disp[i] = d;
            min = Vector3.Min(min, d);
            max = Vector3.Max(max, d);
        }

        Vector3 T = Vector3.up, N = Vector3.right;

        for (int i = 0; i <= n; i++)
        {
            Vector3 t = s.disp[Mathf.Min(i + 1, n)] - s.disp[Mathf.Max(i - 1, 0)];
            if (t.sqrMagnitude > 1e-10f) T = t.normalized;

            if (i == 0)
            {
                Vector3 refv = Mathf.Abs(Vector3.Dot(T, Vector3.up)) < 0.95f ? Vector3.up : Vector3.right;
                N = Vector3.Cross(T, refv).normalized;
            }
            else
            {
                N -= T * Vector3.Dot(N, T);
                if (N.sqrMagnitude < 1e-8f)
                {
                    Vector3 refv = Mathf.Abs(Vector3.Dot(T, Vector3.up)) < 0.95f ? Vector3.up : Vector3.right;
                    N = Vector3.Cross(T, refv);
                }
                N.Normalize();
            }
            Vector3 B = Vector3.Cross(T, N);

            float u = i / (float)n;
            float r = baseRadius * thicknessProfile.Evaluate(u);
            if (glob > 0f)
            {
                float g = (u - s.globT) / GlobWidth;
                r *= 1f + glob * Mathf.Exp(-g * g);
            }

            Vector3 c = s.disp[i];
            int row = i * ring;
            for (int j = 0; j < ring; j++)
            {
                Vector3 dir = N * s.tube.cos[j] + B * s.tube.sin[j];
                s.verts[row + j] = c + dir * r;
                s.norms[row + j] = dir;
            }
        }

        s.mesh.vertices = s.verts;
        s.mesh.normals = s.norms;
        float pad = diameter * (1f + globSize) + fanOut + q;
        s.mesh.bounds = new Bounds((min + max) * 0.5f, (max - min) + Vector3.one * pad);
    }

    void InitStraight(Strand s, Vector3 a, Vector3 b)
    {
        for (int i = 0; i <= segments; i++)
            s.pos[i] = s.prev[i] = Vector3.Lerp(a, b, i / (float)segments);
    }

    void Integrate(Strand s, int from, int to, float dt)
    {
        Vector3 g = Physics.gravity * (dt * dt);
        for (int i = from; i <= to; i++)
        {
            Vector3 p = s.pos[i];
            Vector3 v = (p - s.prev[i]) * damping;
            s.prev[i] = p;
            s.pos[i] = p + v + g;
        }
    }

    void Constrain(Strand s, bool pinA, bool pinB)
    {
        int n = segments;
        for (int it = 0; it < constraintIterations; it++)
        {
            for (int i = 0; i < n; i++)
            {
                Vector3 d = s.pos[i + 1] - s.pos[i];
                float len = d.magnitude;
                if (len < 1e-5f) continue;
                Vector3 corr = d * ((len - s.segLen) / len);

                bool fixA = pinA && i == 0;
                bool fixB = pinB && i + 1 == n;
                if (fixA && fixB) continue;
                if (fixA)      s.pos[i + 1] -= corr;
                else if (fixB) s.pos[i] += corr;
                else { s.pos[i] += corr * 0.5f; s.pos[i + 1] -= corr * 0.5f; }
            }
        }
    }

    void EmitDrip(Vector3 position, Vector3 velocity, float size)
    {
        if (drips == null) return;
        var ep = new ParticleSystem.EmitParams
        {
            position = position,
            velocity = velocity,
            startSize = size,
            startLifetime = 1.2f,
            startColor = Color.Lerp(strandColor, strandColorMid, Random.value * 0.5f)
        };
        drips.Emit(ep, 1);
        ScheduleSplat(position, velocity, size);
    }

    void ScheduleSplat(Vector3 p0, Vector3 v0, float size)
    {
        if (!bloodSplats || pending.Count > 128) return;

        float g = Mathf.Max(0.1f, Mathf.Abs(Physics.gravity.y));
        if (!Physics.Raycast(p0 + Vector3.up * 0.05f, Vector3.down, out RaycastHit below, splatMaxDrop, splatSurfaces, QueryTriggerInteraction.Ignore))
            return;

        float H = Mathf.Max(0f, p0.y - below.point.y);
        float t = (v0.y + Mathf.Sqrt(v0.y * v0.y + 2f * g * H)) / g;
        Vector3 landing = new Vector3(p0.x + v0.x * t, p0.y, p0.z + v0.z * t);

        RaycastHit hit = below;
        if (Physics.Raycast(landing + Vector3.up * 0.4f, Vector3.down, out RaycastHit h2, splatMaxDrop + 0.4f, splatSurfaces, QueryTriggerInteraction.Ignore))
            hit = h2;

        pending.Add(new Splat
        {
            point = hit.point,
            normal = hit.normal,
            time = Time.time + t,
            size = size * Random.Range(1.2f, 3.5f)
        });
    }

    void ProcessSplats()
    {
        for (int i = pending.Count - 1; i >= 0; i--)
        {
            if (Time.time < pending[i].time) continue;
            PlaceSplat(pending[i]);
            pending[i] = pending[pending.Count - 1];
            pending.RemoveAt(pending.Count - 1);
        }
    }

    void PlaceSplat(Splat s)
    {
        int idx;
        Transform t;
        if (splatPool.Count < maxSplats)
        {
            var go = new GameObject("splat");
            go.transform.SetParent(container, false);
            go.AddComponent<MeshFilter>();
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = splatMaterial != null ? splatMaterial : gorestrandmat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            t = go.transform;
            idx = splatPool.Count;
            splatPool.Add(t);
            splatBirth.Add(-1f);
            splatScale.Add(Vector3.one);
        }
        else
        {
            idx = splatNext % splatPool.Count;
            splatNext++;
            t = splatPool[idx];
        }

        Vector3 scale = new Vector3(s.size * splatSize * Random.Range(0.8f, 1.3f), s.size * splatSize * Random.Range(0.8f, 1.3f), 1f);
        splatScale[idx] = scale;
        splatBirth[idx] = Time.time;

        t.GetComponent<MeshFilter>().sharedMesh = blobMeshes[Random.Range(0, blobMeshes.Length)];
        t.SetPositionAndRotation(
            s.point + s.normal * 0.004f,
            Quaternion.FromToRotation(Vector3.forward, s.normal) * Quaternion.AngleAxis(Random.Range(0f, 360f), Vector3.forward));
        t.localScale = splatGrow ? scale * 0.25f : scale;
        t.gameObject.SetActive(true);
    }

    void OnValidate()
    {
        showDistance = Mathf.Max(0.01f, showDistance);
        baseLength = Mathf.Max(0.05f, baseLength);
        maxStrandLength = Mathf.Max(showDistance + 0.05f, maxStrandLength);
        reformDistance = Mathf.Clamp(reformDistance, showDistance, maxStrandLength);
        endSpread = Mathf.Max(0f, endSpread);
        sinewSpread = Mathf.Max(0f, sinewSpread);
        fanOut = Mathf.Max(0f, fanOut);
        strandThickness = Mathf.Max(0.002f, strandThickness);
        sinewThickness = Mathf.Max(0.002f, sinewThickness);
        strandSize = Mathf.Max(0.01f, strandSize);
        dripSize = Mathf.Max(0.002f, dripSize);
        woundRadius = Mathf.Max(0.01f, woundRadius);
        WoundTorsoSize = Mathf.Clamp(WoundTorsoSize, 0.1f, 3f);
        WoundLimbSize = Mathf.Clamp(WoundLimbSize, 0.1f, 3f);
        woundDepth = Mathf.Clamp(woundDepth, 0f, 0.8f);
        flapLength = Mathf.Max(0.02f, flapLength);
        flapWidth = Mathf.Max(0.005f, flapWidth);
        splatMaxDrop = Mathf.Max(0.5f, splatMaxDrop);
        splatSize = Mathf.Max(0.05f, splatSize);
        splatFadeTime = Mathf.Max(0.1f, splatFadeTime);
        fallTime = Mathf.Max(0.1f, fallTime);
        quiver = Mathf.Max(0f, quiver);
        cullDistance = Mathf.Max(0f, cullDistance);
        woundBleedPerSecond = Mathf.Max(0f, woundBleedPerSecond);
    }
}