using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

public class NpcBehavior : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float moveSpeed = 2f;
    [SerializeField] private float stoppingDistance = 0.05f;

    [Header("Object Placement")]
    [SerializeField] private Transform itemHoldPoint;
    [SerializeField] private float itemArcHeight = 0.25f;

    [Header("Objective / Mission")]
    [SerializeField, TextArea(2, 5)]
    private string objective;

    [SerializeField]
    private List<MissionStage> missionStages =
        new List<MissionStage>();

    private int currentMissionStageIndex = -1;
    private bool objectiveComplete;

    public string Objective
    {
        get
        {
            MissionStage currentStage =
                GetCurrentMissionStage();

            return currentStage != null
                ? currentStage.Objective
                : objective;
        }
    }

    public MissionStage CurrentMissionStage =>
        GetCurrentMissionStage();

    public int CurrentMissionStageIndex =>
        currentMissionStageIndex;

    public bool IsObjectiveComplete =>
        missionStages.Count > 0
            ? currentMissionStageIndex >= missionStages.Count
            : objectiveComplete;

    public void CompleteObjective()
    {
        if (missionStages.Count == 0)
        {
            objectiveComplete = true;

            Debug.Log(
                $"Objective completed for NPC {gameObject.name}: {objective}",
                this);

            return;
        }

        MissionStage currentStage =
            GetCurrentMissionStage();

        if (currentStage == null)
        {
            return;
        }

        currentStage.Complete();

        Debug.Log(
            $"Mission stage completed for NPC {gameObject.name}: " +
            $"{currentStage.StageName}",
            this);

        currentMissionStageIndex++;
    }

    private MissionStage GetCurrentMissionStage()
    {
        if (missionStages.Count == 0)
        {
            return null;
        }

        if (currentMissionStageIndex < 0)
        {
            currentMissionStageIndex = 0;
        }

        if (currentMissionStageIndex >= missionStages.Count)
        {
            return null;
        }

        return missionStages[currentMissionStageIndex];
    }

    private Vector3 destination;
    private Vector3 finalFacingDirection;
    private bool isMoving;
    private bool hasFinalFacingDirection;
    private bool isPlacingObject;
    private bool isHoldingObject;

    public bool IsMoving => isMoving;
    public bool IsPlacingObject => isPlacingObject;
    public GameObject PlacedObject { get; private set; }

    private void Update()
    {
        if (!isMoving)
        {
            return;
        }

        transform.position = Vector3.MoveTowards(
            transform.position,
            destination,
            moveSpeed * Time.deltaTime);

        Vector3 movementDirection = destination - transform.position;
        movementDirection.y = 0f;

        if (movementDirection.sqrMagnitude > 0.001f)
        {
            transform.forward = Vector3.Lerp(
                transform.forward,
                movementDirection.normalized,
                moveSpeed * Time.deltaTime * 5f);
        }

        if (Vector3.Distance(transform.position, destination) <= stoppingDistance)
        {
            transform.position = destination;
            isMoving = false;

            if (hasFinalFacingDirection)
            {
                transform.forward = finalFacingDirection;
            }
        }
    }

    public void MoveTo(Vector3 targetPosition)
    {
        destination = targetPosition;
        isMoving = true;
    }

    public void FaceDirection(Vector3 direction)
    {
        direction.y = 0f;

        if (direction.sqrMagnitude <= 0.001f)
        {
            return;
        }

        finalFacingDirection = direction.normalized;
        hasFinalFacingDirection = true;

        if (!isMoving)
        {
            transform.forward = finalFacingDirection;
        }
    }

    public void PlaceObjectOnTable(
        GameObject objectPrefab,
        Transform tablePlacementPoint,
        Collider tableSurfaceCollider,
        float placementDuration)
    {
        if (isPlacingObject ||
            PlacedObject != null ||
            objectPrefab == null ||
            tablePlacementPoint == null)
        {
            return;
        }

        StartCoroutine(PlaceObjectRoutine(
            objectPrefab,
            tablePlacementPoint,
            tableSurfaceCollider,
            Mathf.Max(0.01f, placementDuration)));
    }

    private IEnumerator PlaceObjectRoutine(
        GameObject objectPrefab,
        Transform tablePlacementPoint,
        Collider tableSurfaceCollider,
        float placementDuration)
    {
        isPlacingObject = true;

        Transform spawnPoint = itemHoldPoint != null
            ? itemHoldPoint
            : transform;

        GameObject placedObject = Instantiate(
            objectPrefab,
            spawnPoint.position,
            spawnPoint.rotation);

        Rigidbody objectRigidbody =
            placedObject.GetComponentInChildren<Rigidbody>();

        if (objectRigidbody != null)
        {
            objectRigidbody.isKinematic = true;
            objectRigidbody.useGravity = false;
            objectRigidbody.linearVelocity = Vector3.zero;
            objectRigidbody.angularVelocity = Vector3.zero;
        }

        Collider[] objectColliders =
            placedObject.GetComponentsInChildren<Collider>();

        SetObjectCollidersEnabled(objectColliders, false);

        Quaternion endRotation = tablePlacementPoint.rotation;

        placedObject.transform.rotation = endRotation;

        Vector3 endPosition = GetTableSurfacePosition(
            placedObject,
            tablePlacementPoint,
            tableSurfaceCollider);

        Vector3 startPosition = placedObject.transform.position;
        Quaternion startRotation = placedObject.transform.rotation;

        float elapsedTime = 0f;

        while (elapsedTime < placementDuration)
        {
            if (placedObject == null)
            {
                isPlacingObject = false;
                yield break;
            }

            elapsedTime += Time.deltaTime;

            float progress = Mathf.Clamp01(
                elapsedTime / placementDuration);

            float smoothProgress =
                Mathf.SmoothStep(0f, 1f, progress);

            placedObject.transform.position =
                Vector3.Lerp(
                    startPosition,
                    endPosition,
                    smoothProgress);

            placedObject.transform.rotation =
                Quaternion.Slerp(
                    startRotation,
                    endRotation,
                    smoothProgress);

            yield return null;
        }

        if (placedObject != null)
        {
            placedObject.transform.SetPositionAndRotation(
                endPosition,
                endRotation);

            placedObject.transform.SetParent(
                tablePlacementPoint,
                true);

            SetObjectCollidersEnabled(objectColliders, true);

            PlacedObject = placedObject;
        }

        isPlacingObject = false;
    }

    private Vector3 GetTableSurfacePosition(
        GameObject placedObject,
        Transform tablePlacementPoint,
        Collider tableSurfaceCollider)
    {
        Vector3 position = tablePlacementPoint.position;

        Collider objectCollider =
            placedObject.GetComponentInChildren<Collider>();

        if (objectCollider == null)
        {
            return position;
        }

        float paperHalfHeight =
            objectCollider.bounds.extents.y;

        if (tableSurfaceCollider != null)
        {
            position.y =
                tableSurfaceCollider.bounds.max.y +
                paperHalfHeight;
        }
        else
        {
            // When no tabletop collider is assigned, the placement
            // point is treated as the tabletop surface.
            position.y += paperHalfHeight;
        }

        return position;
    }

    private void SetObjectCollidersEnabled(
        Collider[] colliders,
        bool enabled)
    {
        foreach (Collider objectCollider in colliders)
        {
            if (objectCollider != null)
            {
                objectCollider.enabled = enabled;
            }
        }
    }

    public void DepartAndDisappear(
        Vector3 direction,
        float distance,
        float duration)
    {
        StartCoroutine(DepartRoutine(
            direction,
            Mathf.Max(0f, distance),
            Mathf.Max(0.01f, duration)));
    }

    private IEnumerator DepartRoutine(
        Vector3 direction,
        float distance,
        float duration)
    {
        isMoving = false;

        direction.y = 0f;

        if (direction.sqrMagnitude <= 0.001f)
        {
            direction = Vector3.forward;
        }

        direction.Normalize();

        Vector3 startPosition = transform.position;
        Vector3 endPosition = startPosition + direction * distance;
        float elapsedTime = 0f;

        while (elapsedTime < duration)
        {
            elapsedTime += Time.deltaTime;

            float progress = Mathf.Clamp01(
                elapsedTime / duration);

            transform.position =
                Vector3.Lerp(startPosition, endPosition, progress);

            transform.forward = direction;

            yield return null;
        }

        transform.position = endPosition;
        Destroy(gameObject);
    }

    public bool TakePlacedObject()
    {
        if (PlacedObject == null)
        {
            return false;
        }

        Transform holdPoint = itemHoldPoint != null
            ? itemHoldPoint
            : transform;

        PlacedObject.transform.SetParent(
            holdPoint,
            true);

        PlacedObject.transform.localPosition =
            Vector3.zero;

        PlacedObject.transform.localRotation =
            Quaternion.identity;

        Rigidbody objectRigidbody =
            PlacedObject.GetComponentInChildren<Rigidbody>();

        if (objectRigidbody != null)
        {
            objectRigidbody.isKinematic = true;
            objectRigidbody.useGravity = false;
            objectRigidbody.linearVelocity = Vector3.zero;
            objectRigidbody.angularVelocity = Vector3.zero;
        }

        isHoldingObject = true;

        return true;
    }

    public IEnumerator RetrievePlacedObject(float retrievalDuration)
    {
        if (PlacedObject == null)
        {
            yield break;
        }

        Transform holdPoint = itemHoldPoint != null
            ? itemHoldPoint
            : transform;

        GameObject retrievedObject = PlacedObject;

        Collider[] objectColliders =
            retrievedObject.GetComponentsInChildren<Collider>();

        SetObjectCollidersEnabled(
            objectColliders,
            false);

        Rigidbody objectRigidbody =
            retrievedObject.GetComponentInChildren<Rigidbody>();

        if (objectRigidbody != null)
        {
            objectRigidbody.isKinematic = true;
            objectRigidbody.useGravity = false;
            objectRigidbody.linearVelocity = Vector3.zero;
            objectRigidbody.angularVelocity = Vector3.zero;
        }

        retrievedObject.transform.SetParent(
            holdPoint,
            true);

        Vector3 startLocalPosition =
            retrievedObject.transform.localPosition;

        Quaternion startLocalRotation =
            retrievedObject.transform.localRotation;

        float elapsedTime = 0f;
        float duration = Mathf.Max(
            0.1f,
            retrievalDuration);

        while (elapsedTime < duration)
        {
            if (retrievedObject == null)
            {
                yield break;
            }

            elapsedTime += Time.deltaTime;

            float progress = Mathf.Clamp01(
                elapsedTime / duration);

            float smoothProgress =
                Mathf.SmoothStep(0f, 1f, progress);

            Vector3 animatedLocalPosition =
                Vector3.Lerp(
                    startLocalPosition,
                    Vector3.zero,
                    smoothProgress);

            animatedLocalPosition += Vector3.up *
                (itemArcHeight *
                 Mathf.Sin(smoothProgress * Mathf.PI));

            retrievedObject.transform.localPosition =
                animatedLocalPosition;

            retrievedObject.transform.localRotation =
                Quaternion.Slerp(
                    startLocalRotation,
                    Quaternion.identity,
                    smoothProgress);

            yield return null;
        }

        if (retrievedObject == null)
        {
            yield break;
        }

        retrievedObject.transform.localPosition =
            Vector3.zero;

        retrievedObject.transform.localRotation =
            Quaternion.identity;

        SetObjectCollidersEnabled(
            objectColliders,
            true);

        isHoldingObject = true;
    }

    private void LateUpdate()
    {
        if (!isHoldingObject ||
            PlacedObject == null)
        {
            return;
        }

        Transform holdPoint = itemHoldPoint != null
            ? itemHoldPoint
            : transform;

        PlacedObject.transform.SetPositionAndRotation(
            holdPoint.position,
            holdPoint.rotation);
    }

    public List<MissionStage> MissionStages =>
        missionStages;

    public int MissionStageCount =>
        missionStages.Count;

    public bool IsMissionStageComplete(int stageIndex)
    {
        return stageIndex < currentMissionStageIndex;
    }
}

[System.Serializable]
public class MissionStage
{
    [Header("Stage")]
    [SerializeField] private string stageName;

    [SerializeField, TextArea(2, 5)]
    private string objective;

    [Header("Assigned Object")]
    [SerializeField] private UnityEngine.Object assignedThing;

    [SerializeField] private string requiredTag;

    [Header("Completion")]
    [SerializeField] private UnityEvent onStageCompleted;

    public string StageName => stageName;
    public string Objective => objective;
    public UnityEngine.Object AssignedThing => assignedThing;
    public string RequiredTag => requiredTag;

    public void Complete()
    {
        onStageCompleted?.Invoke();
    }
}