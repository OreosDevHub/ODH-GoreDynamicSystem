using UnityEngine;
using Photon.Pun;
using easyInputs;

public class BTMGrabbing : MonoBehaviour, IPunObservable
{
    public EasyHand hand;
    public PhotonView view;
    public bool gripHeld;
    public bool G;
    public bool IsMonster;

    void Start()
    {
        if (view == null)
            view = GetComponentInParent<PhotonView>();
    }

    void Update()
    {
        bool isMine = view == null || view.IsMine;

        if (isMine)
            gripHeld = G || EasyInputs.GetGripButtonDown(hand);
    }

    public void OnPhotonSerializeView(PhotonStream stream, PhotonMessageInfo info)
    {
        if (stream.IsWriting)
            stream.SendNext(gripHeld);
        else
            gripHeld = (bool)stream.ReceiveNext();
    }
}