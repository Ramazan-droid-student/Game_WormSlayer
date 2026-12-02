using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    [SerializeField] private Transform target; 
    [SerializeField] private float smoothSpeed = 5f;
    [SerializeField] private Vector3 offset = new Vector3(0f, 1f, -10f);

    private Vector3 basePosition;
    private bool initialized;

    private void LateUpdate()
    {
        if (target == null) return;

        if (!initialized) { basePosition = transform.position; initialized = true; }

        Vector3 desiredPosition = target.position + offset;
        basePosition = Vector3.Lerp(basePosition, desiredPosition, smoothSpeed * Time.deltaTime);

        Vector3 shake = Vector3.zero;
        if (JuiceManager.Instance != null) shake = JuiceManager.Instance.ShakeOffset;

        transform.position = basePosition + shake;
    }
}