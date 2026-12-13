using UnityEngine;

public class BTMLocalGrabber : MonoBehaviour
{
    public Transform playerObject;
    private BTMGrabbing dg;
    public GameModeSystem gm;

    bool following;
    Vector3 offset;

    void Update()
    {
        if (dg == null) return;

        if (!dg.gripHeld)
        {
            dg = null;
            following = false;
            return;
        }

        if (playerObject == null) return;

        if (!following)
        {
            offset = playerObject.position - dg.transform.position;
            following = true;
        }
        if (!gm == null)
        {
            if (gm.gamemode == "BTM")
            {
                if (!dg.IsMonster)
        {
            return;
        }
            }
            
        }
        

        playerObject.position = dg.transform.position + offset;
    }

    void OnCollisionEnter(Collision collision)
    {
        TryGrab(collision.collider);
    }

    void OnTriggerEnter(Collider other)
    {
        TryGrab(other);
    }

    void TryGrab(Collider other)
    {
        if (dg != null) return;

        BTMGrabbing found = other.GetComponent<BTMGrabbing>();
        if (found == null) found = other.GetComponentInParent<BTMGrabbing>();
        if (found == null) return;

        dg = found;
        following = false;
    }
}