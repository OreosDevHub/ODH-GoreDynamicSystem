using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ArmSnapping : MonoBehaviour
{
    public GameObject Arm;
    // Start is called before the first frame update
    void Start()
    {
        
    }
    public void StartSnap(bool snap)
    {
        Arm.SetActive(snap);
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
