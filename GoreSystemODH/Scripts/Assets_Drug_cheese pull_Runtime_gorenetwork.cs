using System.Collections;
using UnityEngine;
using Photon.Pun;
using Photon.Realtime;

public class gorenetwork : MonoBehaviourPunCallbacks
{
    public gore goresystem;
    public gorehelp gorehelper;

    readonly bool[] snapped = new bool[3];

    public override void OnEnable()
    {
        base.OnEnable();
        if (goresystem != null) goresystem.LimbSnapped += OnLimbSnapped;
    }

    public override void OnDisable()
    {
        base.OnDisable();
        if (goresystem != null) goresystem.LimbSnapped -= OnLimbSnapped;
    }

    int IndexOf(Transform part)
    {
        if (goresystem == null || part == null) return -1;
        if (goresystem.LeftArm != null && goresystem.LeftArm.Pivot == part) return 0;
        if (goresystem.RightArm != null && goresystem.RightArm.Pivot == part) return 1;
        if (goresystem.hed != null && goresystem.hed.Pivot == part) return 2;
        return -1;
    }

    Transform PartAt(int i)
    {
        if (goresystem == null) return null;
        if (i == 0) return goresystem.LeftArm != null ? goresystem.LeftArm.Pivot : null;
        if (i == 1) return goresystem.RightArm != null ? goresystem.RightArm.Pivot : null;
        if (i == 2) return goresystem.hed != null ? goresystem.hed.Pivot : null;
        return null;
    }

    Transform SocketAt(int i)
    {
        if (goresystem == null || goresystem.Torso == null) return null;
        Transform s = null;
        if (i == 0) s = goresystem.Torso.leftArmSocket;
        else if (i == 1) s = goresystem.Torso.rightArmSocket;
        else if (i == 2) s = goresystem.Torso.headSocket;
        return s != null ? s : goresystem.Torso.Pivot;
    }

    void Update()
    {
        if (goresystem == null) return;
        for (int i = 0; i < snapped.Length; i++)
        {
            if (!snapped[i]) continue;
            var part = PartAt(i);
            var socket = SocketAt(i);
            if (part == null || socket == null) continue;
            if (Vector3.Distance(part.position, socket.position) <= goresystem.showDistance)
                snapped[i] = false;
        }
    }

    void OnLimbSnapped(Transform part)
    {
        int i = IndexOf(part);
        if (i < 0) return;
        snapped[i] = true;
        if (!PhotonNetwork.InRoom || !photonView.IsMine) return;
        photonView.RPC(nameof(RPC_SnapLimb), RpcTarget.Others, i);
    }

    [PunRPC]
    void RPC_SnapLimb(int i)
    {
        var t = PartAt(i);
        if (t != null) goresystem.SnapAll(t);
    }

    public override void OnPlayerEnteredRoom(Player newPlayer)
    {
        if (!photonView.IsMine) return;
        if (!snapped[0] && !snapped[1] && !snapped[2]) return;
        photonView.RPC(nameof(RPC_SyncState), newPlayer, snapped[0], snapped[1], snapped[2]);
    }

    [PunRPC]
    void RPC_SyncState(bool left, bool right, bool head)
    {
        StartCoroutine(ApplyState(left, right, head));
    }

    IEnumerator ApplyState(bool left, bool right, bool head)
    {
        yield return new WaitForSeconds(0.5f);
        if (goresystem == null) yield break;
        if (left) goresystem.SnapAll(PartAt(0));
        if (right) goresystem.SnapAll(PartAt(1));
        if (head) goresystem.SnapAll(PartAt(2));
    }

    public void RestoreAll()
    {
        if (PhotonNetwork.InRoom && photonView.IsMine)
            photonView.RPC(nameof(RPC_Restore), RpcTarget.Others);
        DoRestore();
    }

    [PunRPC]
    void RPC_Restore()
    {
        DoRestore();
    }

    void DoRestore()
    {
        for (int i = 0; i < snapped.Length; i++) snapped[i] = false;
        if (gorehelper != null) gorehelper.Restore();
    }
}