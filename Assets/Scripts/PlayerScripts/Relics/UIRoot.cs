using UnityEngine;

public class UIRoot : MonoBehaviour
{
    public static UIRoot Instance;
    void Awake() {Instance = this;}
}