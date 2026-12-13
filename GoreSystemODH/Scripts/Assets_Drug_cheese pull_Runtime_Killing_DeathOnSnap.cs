using UnityEngine;
using Photon.Pun;

public class DeathOnSnap : MonoBehaviour
{
    public PhotonView viewerId;
    public AudioSource deathsoundorsome;
    public Transform ActualHead;
    public Transform HeadLerpPos;
    public float lerpspeed = 5f;
    public float speedUpPerSecond = 4f;
    public float matchDistance = 0.01f;
    public float matchAngle = 1f;

    bool lerping;
    float currentSpeed;

    public void DieBro()
    {
        if (viewerId == null || !viewerId.IsMine) return;

        var larper = GetComponentInParent<DeathSystem>();
        if (larper == null) larper = FindFirstObjectByType<DeathSystem>();
        if (larper == null) return;

        if (deathsoundorsome != null) deathsoundorsome.Play();
        larper.die();

        currentSpeed = lerpspeed;
        lerping = true;
    }

    void LateUpdate()
    {
        if (!lerping || ActualHead == null || HeadLerpPos == null) return;

        currentSpeed += speedUpPerSecond * Time.deltaTime;
        float t = 1f - Mathf.Exp(-currentSpeed * Time.deltaTime);

        ActualHead.position = Vector3.Lerp(ActualHead.position, HeadLerpPos.position, t);
        ActualHead.rotation = Quaternion.Slerp(ActualHead.rotation, HeadLerpPos.rotation, t);

        float dist = Vector3.Distance(ActualHead.position, HeadLerpPos.position);
        float angle = Quaternion.Angle(ActualHead.rotation, HeadLerpPos.rotation);
        if (dist <= matchDistance && angle <= matchAngle)
        {
            ActualHead.SetPositionAndRotation(HeadLerpPos.position, HeadLerpPos.rotation);
            lerping = false;
        }
    }

    public void StopLerp()
    {
        lerping = false;
    }
}