using System.Collections.Generic;
using UnityEngine;
using easyInputs;
using Photon.Pun;
using UnityEngine.InputSystem;
//this is claudes plan
public class LimbPuller : MonoBehaviourPunCallbacks
{
    [Header("Hand")]
    public EasyHand hand = EasyHand.RightHand;
    public Transform handTransform;
    public Transform ignoreRoot;
    public bool autoFindOwnRoot = true;
    public string ownRootName = "Network Player";
    public bool ownLimbsPullable = true;
    public bool blockSameSideArm = true;
    public bool ownHeadPullable = true;
    public bool preferArmsOverHead = true;
    public bool useRendererBounds = false;

    [Header("PC Test")]
    public bool pcTest = true;
    public Key pcTestKey = Key.J;
    public float pcGrabRadius = 0.4f;
    public float pcReach = 0.7f;
    public bool debugLog = true;
    public bool testgrabpool;

    [Header("Grab")]
    public float grabRadius = 0.12f;
    [Range(0.1f, 1f)] public float gripOn = 0.6f;
    [Range(0f, 0.9f)] public float gripOff = 0.4f;
    public float refreshInterval = 1f;

    [Header("Haptics")]
    public bool haptics = true;
    public float minBuzz = 0.05f;
    public float maxBuzz = 0.8f;
    public float snapBuzz = 1f;
    public float snapBuzzTime = 0.25f;

    struct Target
    {
        public gore owner;
        public Transform pivot;
        public Transform socket;
        public Renderer rend;
        public bool isHead;
        public Transform[] bones;
    }

    readonly List<Target> targets = new List<Target>();
    Target held;
    bool holding;
    bool torn;
    bool gripWasDown;
    float nextRefresh;
    float nextBuzz;
    float nextForcedTry;
    Vector3 localPos;
    Quaternion localRot;

    public override void OnDisable()
    {
        base.OnDisable();
        if (holding) Release();
    }

    public override void OnJoinedRoom()
    {
        if (holding) Release();
        if (autoFindOwnRoot) FindOwnRoot();
        nextRefresh = 0f;
    }

    void Update()
    {
        if (handTransform == null && pcTest && Camera.main != null) handTransform = Camera.main.transform;

        if (handTransform == null)
        {
            if (debugLog && Time.frameCount % 300 == 0) Debug.LogWarning("LimbPuller: handTransform is not set", this);
            return;
        }

        if (!holding && Time.time >= nextRefresh)
        {
            Refresh();
            nextRefresh = Time.time + refreshInterval;
        }

        float grip = EasyInputs.GetGripButtonFloat(hand);
        bool keyDown = pcTest && Keyboard.current != null && Keyboard.current[pcTestKey].isPressed;
        if (keyDown) grip = 1f;
        bool down = testgrabpool || (gripWasDown ? grip > gripOff : grip >= gripOn);
        bool edge = down && !gripWasDown;
        bool camHand = handTransform.GetComponent<Camera>() != null;
        bool widen = keyDown || (testgrabpool && camHand);
        bool reach = camHand && (keyDown || testgrabpool);

        if (!holding && (edge || (testgrabpool && Time.time >= nextForcedTry)))
        {
            nextForcedTry = Time.time + 0.25f;
            Vector3 origin = reach ? handTransform.position + handTransform.forward * pcReach : handTransform.position;
            TryGrab(widen ? Mathf.Max(grabRadius, pcGrabRadius) : grabRadius, !edge, origin);
        }

        if (!down && holding) Release();

        gripWasDown = down;

        if (holding && held.pivot == null) Release();
    }

    void LateUpdate()
    {
        if (!holding || held.pivot == null) return;

        held.pivot.SetPositionAndRotation(
            handTransform.TransformPoint(localPos),
            handTransform.rotation * localRot);

        if (!haptics || torn || Time.time < nextBuzz) return;
        nextBuzz = Time.time + 0.1f;

        float max = Mathf.Max(0.01f, held.owner.maxStrandLength);
        float stretch = held.socket != null
            ? Vector3.Distance(held.pivot.position, held.socket.position) / max
            : 0f;
        float amp = Mathf.Lerp(minBuzz, maxBuzz, Mathf.Clamp01(stretch));
        StartCoroutine(EasyInputs.Vibration(hand, amp, 0.1f));
    }

    void FindOwnRoot()
    {
#if UNITY_2023_1_OR_NEWER
        PhotonView[] views = FindObjectsByType<PhotonView>(FindObjectsSortMode.None);
#else
        PhotonView[] views = FindObjectsOfType<PhotonView>();
#endif
        for (int i = 0; i < views.Length; i++)
        {
            PhotonView v = views[i];
            if (v == null || !v.IsMine || !v.gameObject.activeInHierarchy) continue;
            if (!v.gameObject.name.Contains(ownRootName)) continue;
            ignoreRoot = v.transform;
            return;
        }
        ignoreRoot = null;
    }

    void Refresh()
    {
        if (autoFindOwnRoot) FindOwnRoot();

        targets.Clear();

#if UNITY_2023_1_OR_NEWER
        gore[] all = FindObjectsByType<gore>(FindObjectsSortMode.None);
#else
        gore[] all = FindObjectsOfType<gore>();
#endif

        for (int i = 0; i < all.Length; i++)
        {
            gore g = all[i];
            if (g == null) continue;
            bool own = ignoreRoot != null && g.transform.IsChildOf(ignoreRoot);
            if (own && !ownLimbsPullable) continue;

            bool blockLeft = own && blockSameSideArm && hand == EasyHand.LeftHand;
            bool blockRight = own && blockSameSideArm && hand == EasyHand.RightHand;

            if (!blockLeft && g.leftarmisabletocheesepull && g.LeftArm != null)
                Add(g, g.LeftArm.Pivot, g.Torso != null ? g.Torso.leftArmSocket : null, g.ArmLeft);
            if (!blockRight && g.rightarmisabletocheesepull && g.RightArm != null)
                Add(g, g.RightArm.Pivot, g.Torso != null ? g.Torso.rightArmSocket : null, g.ArmRight);
            if (!(own && !ownHeadPullable) && g.headisabletocheesepull && g.hed != null)
                Add(g, g.hed.Pivot, g.Torso != null ? g.Torso.headSocket : null, g.HeadRenderer, true);
        }
    }

    void Add(gore g, Transform pivot, Transform socket, Renderer rend, bool isHead = false)
    {
        if (pivot == null) return;
        if (socket == null && g.Torso != null) socket = g.Torso.Pivot;
        targets.Add(new Target { owner = g, pivot = pivot, socket = socket, rend = rend, isHead = isHead, bones = pivot.GetComponentsInChildren<Transform>() });
    }

    float DistanceTo(Target t, Vector3 p)
    {
        if (useRendererBounds && t.rend != null) return Mathf.Sqrt(t.rend.bounds.SqrDistance(p));

        float best = float.MaxValue;
        if (t.bones != null)
        {
            for (int i = 0; i < t.bones.Length; i++)
            {
                if (t.bones[i] == null) continue;
                float d = (t.bones[i].position - p).sqrMagnitude;
                if (d < best) best = d;
            }
        }
        if (best == float.MaxValue) return Vector3.Distance(t.pivot.position, p);
        return Mathf.Sqrt(best);
    }

    float CenterDistance(Target t, Vector3 p)
    {
        return Vector3.Distance(t.pivot.position, p);
    }

    void TryGrab(float radius, bool quiet, Vector3 origin)
    {
        Refresh();
        nextRefresh = Time.time + refreshInterval;

        Vector3 p = origin;
        float bestD = radius;
        float bestC = float.MaxValue;
        float nearest = float.MaxValue;
        string nearestName = "none";
        int bestIndex = -1;

        for (int i = 0; i < targets.Count; i++)
        {
            if (targets[i].pivot == null || targets[i].owner == null) continue;
            float d = DistanceTo(targets[i], p);
            float c = CenterDistance(targets[i], p);
            if (d < nearest) { nearest = d; nearestName = targets[i].pivot.name; }
            if (d > radius) continue;

            bool better = bestIndex < 0 || d < bestD - 0.0001f || (Mathf.Abs(d - bestD) <= 0.0001f && c < bestC);

            if (preferArmsOverHead && bestIndex >= 0)
            {
                bool curHead = targets[bestIndex].isHead;
                bool newHead = targets[i].isHead;
                if (curHead && !newHead) better = true;
                else if (!curHead && newHead) better = false;
            }

            if (!better) continue;

            bestD = d;
            bestC = c;
            bestIndex = i;
        }

        if (bestIndex < 0)
        {
            if (debugLog && !quiet)
                Debug.Log("LimbPuller: nothing grabbed. targets=" + targets.Count + " nearest=" + nearestName + " " + (nearest == float.MaxValue ? "none" : nearest.ToString("F2")) + " radius=" + radius.ToString("F2") + " ownRoot=" + (ignoreRoot != null ? ignoreRoot.name : "none"), this);
            return;
        }

        if (debugLog) Debug.Log("LimbPuller: grabbed " + targets[bestIndex].pivot.name, this);

        held = targets[bestIndex];
        localPos = handTransform.InverseTransformPoint(held.pivot.position);
        localRot = Quaternion.Inverse(handTransform.rotation) * held.pivot.rotation;
        torn = false;
        holding = true;
        held.owner.LimbSnapped += OnLimbSnapped;

        if (haptics) StartCoroutine(EasyInputs.Vibration(hand, 0.2f, 0.1f));
    }

    void Release()
    {
        if (held.owner != null) held.owner.LimbSnapped -= OnLimbSnapped;
        holding = false;
        torn = false;
        held = default;
    }

    void OnLimbSnapped(Transform part)
    {
        if (!holding || part != held.pivot) return;
        torn = true;
        if (haptics) StartCoroutine(EasyInputs.Vibration(hand, snapBuzz, snapBuzzTime));
    }
}