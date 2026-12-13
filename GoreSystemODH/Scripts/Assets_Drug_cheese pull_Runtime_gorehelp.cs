using System.Collections.Generic;
using UnityEngine;

public class gorehelp : MonoBehaviour
{
    [Header("stuff")]
    public gore cheesepull;

    [Header("Detached limb")]
    public bool hideOriginalOnSnap = true;
    public bool reattachWhenClose = true;

    private bool LPulled;
    private bool RPulled;
    private bool HeadPulled;

    class Limb
    {
        public Transform pivot;
        public Transform socket;
        public bool pulled;
        public bool spawned;
        public readonly List<Renderer> hidden = new List<Renderer>();
    }

    Limb[] limbs;

    void Start()
    {
        BuildLimbs();
    }

    void BuildLimbs()
    {
        limbs = new Limb[3];
        if (cheesepull == null) return;

        Transform torso = cheesepull.Torso != null ? cheesepull.Torso.Pivot : null;
        Transform ls = cheesepull.Torso != null ? cheesepull.Torso.leftArmSocket : null;
        Transform rs = cheesepull.Torso != null ? cheesepull.Torso.rightArmSocket : null;
        Transform hs = cheesepull.Torso != null ? cheesepull.Torso.headSocket : null;

        limbs[0] = new Limb { pivot = cheesepull.LeftArm != null ? cheesepull.LeftArm.Pivot : null, socket = ls != null ? ls : torso };
        limbs[1] = new Limb { pivot = cheesepull.RightArm != null ? cheesepull.RightArm.Pivot : null, socket = rs != null ? rs : torso };
        limbs[2] = new Limb { pivot = cheesepull.hed != null ? cheesepull.hed.Pivot : null, socket = hs != null ? hs : torso };
    }

    void OnEnable()
    {
        if (cheesepull != null) cheesepull.LimbSnapped += OnLimbSnapped;
    }

    void OnDisable()
    {
        if (cheesepull != null) cheesepull.LimbSnapped -= OnLimbSnapped;
    }

    void OnLimbSnapped(Transform part)
    {
        if (limbs == null) return;
        for (int i = 0; i < limbs.Length; i++)
        {
            if (limbs[i] == null || limbs[i].pivot != part) continue;
            limbs[i].pulled = true;
            if (i == 0) LPulled = true;
            else if (i == 1) RPulled = true;
            else HeadPulled = true;
        }
    }

    public void CheckIfLimbIsSnapped()
    {
        if (limbs == null) return;
        for (int i = 0; i < limbs.Length; i++)
        {
            var l = limbs[i];
            if (l == null || l.pivot == null) continue;
            if (l.pulled && !l.spawned) Detach(l);
        }
    }

    void Detach(Limb l)
    {
        l.spawned = true;
        if (!hideOriginalOnSnap) return;

        foreach (var r in l.pivot.GetComponentsInChildren<Renderer>())
        {
            if (!r.enabled) continue;
            r.enabled = false;
            l.hidden.Add(r);
        }
    }

    void CheckReattach()
    {
        if (!reattachWhenClose || limbs == null || cheesepull == null) return;
        for (int i = 0; i < limbs.Length; i++)
        {
            var l = limbs[i];
            if (l == null || !l.spawned || l.pivot == null || l.socket == null) continue;
            if (Vector3.Distance(l.pivot.position, l.socket.position) <= cheesepull.showDistance)
                RestoreLimb(i);
        }
    }

    void RestoreLimb(int i)
    {
        var l = limbs[i];
        if (l == null) return;

        foreach (var r in l.hidden) if (r != null) r.enabled = true;
        l.hidden.Clear();
        l.spawned = false;
        l.pulled = false;
        if (i == 0) LPulled = false;
        else if (i == 1) RPulled = false;
        else HeadPulled = false;
    }

    public void Restore()
    {
        if (limbs == null) return;
        for (int i = 0; i < limbs.Length; i++) RestoreLimb(i);
        if (cheesepull != null) cheesepull.Heal();
    }

    public void Update()
    {
        CheckIfLimbIsSnapped();
        CheckReattach();
    }

    public void Beebyte() { }
}