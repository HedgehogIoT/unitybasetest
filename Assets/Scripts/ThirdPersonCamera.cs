using UnityEngine;
using UnityEngine.EventSystems;

public class ThirdPersonCamera : MonoBehaviour
{
    [Header("Follow (SmoothDamp)")]
    [SerializeField] private Transform target;
    [SerializeField] private float distance = 4.5f;
    [SerializeField] private float horizontalSmoothTime = 0.06f;
    [SerializeField] private float verticalSmoothTime = 0.14f;
    [SerializeField] private float distanceInSmoothTime = 0.04f;
    [SerializeField] private float distanceOutSmoothTime = 0.18f;

    [Header("Rotation (Hold Left Mouse)")]
    [SerializeField] private float mouseSensitivity = 3.0f;
    [SerializeField] private float minPitch = -10f;
    [SerializeField] private float maxPitch = 65f;
    [SerializeField] private float maxMouseDelta = 10f;

    [Header("Wall Avoidance")]
    [SerializeField] private LayerMask collisionLayers;
    [SerializeField] private float cameraRadius = 0.2f;
    [SerializeField] private float wallBuffer = 0.2f;
    [SerializeField] private float absoluteMinDistance = 0.2f;
    [SerializeField] private float zoomOutHysteresis = 0.05f;

    private Vector3 smoothedPivot;
    private float velX;
    private float velY;
    private float velZ;
    private float distanceVel;

    private float yaw;
    private float pitch = 15f;
    private float currentDistance;
    private bool isDragging;
    private bool ignoreDragFrame;

    private void Start()
    {
        if (target == null) return;

        smoothedPivot = target.position;
        yaw = target.eulerAngles.y;
        currentDistance = GetAdjustedDistance(smoothedPivot, GetBackDirection());
        ApplyTransform();
    }

    private void Update()
    {
        if (Input.GetMouseButtonDown(0))
        {
            bool overUI = EventSystem.current != null &&
                          EventSystem.current.IsPointerOverGameObject();
            isDragging = !overUI;
            ignoreDragFrame = true;
        }

        if (Input.GetMouseButtonUp(0))
        {
            isDragging = false;
        }

        if (isDragging && Input.GetMouseButton(0))
        {
            if (ignoreDragFrame)
            {
                ignoreDragFrame = false;
                return;
            }

            float mouseX = Mathf.Clamp(Input.GetAxis("Mouse X"), -maxMouseDelta, maxMouseDelta);
            float mouseY = Mathf.Clamp(Input.GetAxis("Mouse Y"), -maxMouseDelta, maxMouseDelta);

            yaw += mouseX * mouseSensitivity;
            pitch -= mouseY * mouseSensitivity;
            pitch = Mathf.Clamp(pitch, minPitch, maxPitch);
        }
    }

    private void LateUpdate()
    {
        if (target == null || Time.deltaTime <= 0f) return;

        Vector3 goal = target.position;
        smoothedPivot.x = Mathf.SmoothDamp(smoothedPivot.x, goal.x, ref velX, horizontalSmoothTime);
        smoothedPivot.z = Mathf.SmoothDamp(smoothedPivot.z, goal.z, ref velZ, horizontalSmoothTime);
        smoothedPivot.y = Mathf.SmoothDamp(smoothedPivot.y, goal.y, ref velY, verticalSmoothTime);

        Vector3 backDir = GetBackDirection();
        float desiredDistance = GetAdjustedDistance(smoothedPivot, backDir);

        // Ignore tiny outward distance changes to prevent pumping along desk/doorway edges
        if (desiredDistance > currentDistance && (desiredDistance - currentDistance) < zoomOutHysteresis)
        {
            desiredDistance = currentDistance;
        }

        float smoothTime = desiredDistance < currentDistance ? distanceInSmoothTime : distanceOutSmoothTime;
        currentDistance = Mathf.SmoothDamp(currentDistance, desiredDistance, ref distanceVel, smoothTime);

        ApplyTransform();
    }

    private Vector3 GetBackDirection()
    {
        return Quaternion.Euler(pitch, yaw, 0f) * Vector3.back;
    }

    private float GetAdjustedDistance(Vector3 pivot, Vector3 direction)
    {
        if (Physics.SphereCast(
                pivot,
                cameraRadius,
                direction,
                out RaycastHit hit,
                distance,
                collisionLayers,
                QueryTriggerInteraction.Ignore))
        {
            return Mathf.Clamp(hit.distance - wallBuffer, absoluteMinDistance, distance);
        }

        return distance;
    }

    private void ApplyTransform()
    {
        Vector3 backDir = GetBackDirection();
        transform.position = smoothedPivot + backDir * currentDistance;
        transform.LookAt(smoothedPivot);
    }
}