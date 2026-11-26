using UnityEngine;

public class FollowPlayerBG : MonoBehaviour
{
    [SerializeField] private Transform target;
    [SerializeField] private bool keepEditorOffset = true;

    private Vector3 offset;

    private void Start()
    {
        // Auto-find the Player tag if no target is assigned in the Inspector
        if (target == null)
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null)
                target = player.transform;
        }

        if (target != null && keepEditorOffset)
        {
            offset = transform.position - target.position;
        }
    }

    private void LateUpdate()
    {
        if (target == null) return;

        // Follow X and Y 1-to-1, while keeping the background's original Z position
        transform.position = new Vector3(
            target.position.x + offset.x,
            target.position.y + offset.y,
            transform.position.z
        );
    }
}