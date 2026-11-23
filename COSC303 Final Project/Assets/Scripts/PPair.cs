using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class PPair : MonoBehaviour
{
    public Portal[] Portals { get; private set; }

    private void Awake()
    {
        Portals = GetComponentsInChildren<Portal>();

        if (Portals.Length != 2)
        {
            Debug.LogError("PPair requires exactly 2 portals as children.");
        }
    }
}
