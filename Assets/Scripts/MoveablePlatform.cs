using System.Collections;
using UnityEngine;

public class MoveablePlatform : MonoBehaviour
{
    [Header("Target Placement")]
    [Tooltip("Marker placed at the ROOT of the Hierarchy (never a child of this platform).")]
    [SerializeField] private Transform targetPoint;
    [SerializeField] private bool matchTargetRotation = false;

    [Header("Motion")]
    [SerializeField] private float moveSpeed = 3f;
    [SerializeField] private float moveDelay = 0f;
    [SerializeField] private float rotateSpeed = 90f;

    private Vector3 startPosition;
    private Quaternion startRotation;
    private Coroutine moveCoroutine;

    private void Awake()
    {
        startPosition = transform.position;
        startRotation = transform.rotation;
    }

    public void MoveToTarget()
    {
        if (targetPoint == null)
        {
            Debug.LogWarning($"{name}: Target Point is not assigned on MoveablePlatform.", this);
            return;
        }

        Quaternion targetRot = matchTargetRotation ? targetPoint.rotation : startRotation;
        StartMove(targetPoint.position, targetRot);
    }

    public void MoveToStart()
    {
        StartMove(startPosition, startRotation);
    }

    private void StartMove(Vector3 destination, Quaternion targetRot)
    {
        if (moveCoroutine != null)
            StopCoroutine(moveCoroutine);

        moveCoroutine = StartCoroutine(MoveRoutine(destination, targetRot));
    }

    private IEnumerator MoveRoutine(Vector3 destination, Quaternion targetRot)
    {
        if (moveDelay > 0f)
            yield return new WaitForSeconds(moveDelay);

        float speed = Mathf.Max(moveSpeed, 0.01f);
        float rotSpeed = Mathf.Max(rotateSpeed, 1f);

        while ((transform.position - destination).sqrMagnitude > 0.0001f ||
               (matchTargetRotation && Quaternion.Angle(transform.rotation, targetRot) > 0.1f))
        {
            transform.position = Vector3.MoveTowards(
                transform.position,
                destination,
                speed * Time.deltaTime
            );

            if (matchTargetRotation)
            {
                transform.rotation = Quaternion.RotateTowards(
                    transform.rotation,
                    targetRot,
                    rotSpeed * Time.deltaTime
                );
            }

            Physics.SyncTransforms();
            yield return null;
        }

        transform.position = destination;
        if (matchTargetRotation)
            transform.rotation = targetRot;

        Physics.SyncTransforms();
        moveCoroutine = null;
    }
}