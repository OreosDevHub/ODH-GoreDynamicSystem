using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class DeathSystem : MonoBehaviour
{
    public KillScary death;
    // Start is called before the first frame update
    public void die()
    {
        death.DeathFromSystem();
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
