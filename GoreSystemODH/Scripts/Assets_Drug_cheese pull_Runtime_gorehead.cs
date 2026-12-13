using UnityEngine;
using UnityEngine.Events;

public class gorehead : MonoBehaviour
{
  
    public Transform head;


    public UnityEvent onStrandsSnapped;

    public UnityEvent onStrandSnapped;

    public UnityEvent onWoundOpened;

    public Transform Pivot => head != null ? head : transform;
}
