using UnityEngine;

public class gorebody : MonoBehaviour
{

    public Transform body;

  
    public Transform leftArmSocket;
    public Transform rightArmSocket;
    public Transform headSocket;

    public Transform Pivot => body != null ? body : transform;
}
