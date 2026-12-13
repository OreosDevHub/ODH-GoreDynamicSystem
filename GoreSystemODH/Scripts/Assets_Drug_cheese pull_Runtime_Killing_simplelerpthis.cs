using UnityEngine;

public class simplelerpthis : MonoBehaviour
{
    public Transform target;
    public bool lerpOnStart;
    public bool lerpPosition = true;
    public bool lerpRotation = true;
    public float lerpspeed = 5f;
    public float speedUpPerSecond = 4f;
    public float matchDistance = 0.01f;
    public float matchAngle = 1f;

    bool lerping;
    float currentSpeed;

    void Start()
    {
        if (lerpOnStart) StartLerp();
    }

    public void StartLerp()
    {
        currentSpeed = lerpspeed;
        lerping = true;
    }

    public void StartLerp(Transform newTarget)
    {
        target = newTarget;
        StartLerp();
    }

    public void StopLerp()
    {
        lerping = false;
    }

    void LateUpdate()
    {
       // if (!lerping || target == null) return;

        currentSpeed += speedUpPerSecond * Time.deltaTime;
        float t = 1f - Mathf.Exp(-currentSpeed * Time.deltaTime);

        if (lerpPosition)
            transform.position = Vector3.Lerp(transform.position, target.position, t);
        if (lerpRotation)
            transform.rotation = Quaternion.Slerp(transform.rotation, target.rotation, t);

        bool posDone = !lerpPosition || Vector3.Distance(transform.position, target.position) <= matchDistance;
        bool rotDone = !lerpRotation || Quaternion.Angle(transform.rotation, target.rotation) <= matchAngle;

        if (posDone && rotDone)
        {
            if (lerpPosition) transform.position = target.position;
            if (lerpRotation) transform.rotation = target.rotation;
            lerping = false;
        }
    }
}
