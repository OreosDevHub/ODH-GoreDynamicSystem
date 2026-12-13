using UnityEngine;
using UnityEngine.Events;

public class gorearm : MonoBehaviour
{
 
    public Transform arm;

    public bool isLeft;


    public UnityEvent onStrandsSnapped;


    public UnityEvent onStrandSnapped;


    public UnityEvent onWoundOpened;

    public Transform Pivot => arm != null ? arm : transform;
}
