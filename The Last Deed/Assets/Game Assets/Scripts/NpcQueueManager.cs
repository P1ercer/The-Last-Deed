using System.Collections;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

namespace GameAssets.Scripts
{
    public class NpcQueueManager : MonoBehaviour
    {
        [Header("NPC")]
        [SerializeField] private NpcBehavior npcPrefab;
        [SerializeField] private List<NpcBehavior> npcPrefabs =
            new List<NpcBehavior>();
        [SerializeField] private int startingNpcCount = 4;
        [SerializeField] private float distanceBetweenNpcs = 1.5f;

        [Header("NPC Names")]
        [SerializeField] private List<string> npcNames =
            new List<string>();
        [SerializeField] private bool randomizeNpcNames = true;

        [Header("Queue Positions")]
        [SerializeField] private Transform frontOfTable;
        [SerializeField] private Transform spawnPoint;
        [SerializeField] private Transform queueDirection;

        [Header("Table Object")]
        [SerializeField] private GameObject decisionObjectPrefab;
        [SerializeField] private Transform tablePlacementPoint;
        [SerializeField] private Collider tableSurfaceCollider;
        [SerializeField] private float objectPlacementDuration = 1.25f;

        [Header("NPC Departure")]
        [SerializeField] private float departureDistance = 3f;
        [SerializeField] private float departureDuration = 2f;

        [Header("Decision Settings")]
        [SerializeField] private float decisionCooldown = 0.25f;

        [Header("Events")]
        [SerializeField] private UnityEvent onNpcAccepted;
        [SerializeField] private UnityEvent onNpcDeclined;

        [Header("Queue Direction Gizmo")]
        [SerializeField] private bool showQueueDirectionGizmo = true;
        [SerializeField] private Color queueDirectionColor = Color.blue;
        [SerializeField] private float queueDirectionArrowLength = 2f;
        [SerializeField] private float queueDirectionArrowHeadLength = 0.4f;
        [SerializeField] private float queueDirectionArrowHeadWidth = 0.2f;

        [Header("VR Dialogue")]
        [SerializeField] private Transform vrEyes;
        [SerializeField] private TMP_Text npcNameText;
        [SerializeField] private TMP_Text dialogueText;
        [SerializeField] private string defaultDialogueText =
            "I have something important for you.";
        [SerializeField] private float secondsPerCharacter = 0.05f;
        [SerializeField] private float dialogueDuration = 2f;
        [SerializeField] private GameObject dialoguePanelPrefab;
        [SerializeField] private Vector3 dialogueLocalPosition =
            new Vector3(0f, 0f, 1.5f);

        [Header("NPC Retrieval")]
        [SerializeField] private float objectRetrievalDuration = 1.25f;

        [Header("Accepted NPC Scene")]
        [SerializeField] private string acceptedNpcSceneName;

        private readonly List<NpcBehavior> npcs =
            new List<NpcBehavior>();

        private float nextDecisionTime;

        private bool dialogueStarted;
        private bool dialogueFinished;
        private bool isResolving;

        public static NpcBehavior AcceptedNpc
        {
            get;
            private set;
        }

        private void Start()
        {
            if (npcPrefab == null ||
                frontOfTable == null ||
                spawnPoint == null ||
                decisionObjectPrefab == null ||
                tablePlacementPoint == null)
            {
                Debug.LogError(
                    "NpcQueueManager requires an NPC prefab, Front Of Table, " +
                    "Spawn Point, decision object prefab, and table placement point.",
                    this);

                enabled = false;
                return;
            }

            if (tableSurfaceCollider == null)
            {
                Debug.LogWarning(
                    "NpcQueueManager is using Table Placement Point as the " +
                    "fallback tabletop surface.",
                    this);
            }

            startingNpcCount = Mathf.Max(1, startingNpcCount);
            distanceBetweenNpcs = Mathf.Max(0.1f, distanceBetweenNpcs);

            for (int i = 0; i < startingNpcCount; i++)
            {
                SpawnNpc(i);
            }
        }

        private void Update()
        {
            if (npcs.Count == 0)
            {
                return;
            }

            NpcBehavior currentNpc = npcs[0];

            if (currentNpc == null ||
                currentNpc.IsMoving ||
                currentNpc.IsPlacingObject)
            {
                return;
            }

            if (currentNpc.PlacedObject == null)
            {
                currentNpc.PlaceObjectOnTable(
                    decisionObjectPrefab,
                    tablePlacementPoint,
                    tableSurfaceCollider,
                    objectPlacementDuration);

                return;
            }

            if (!dialogueStarted)
            {
                StartCoroutine(BeginNpcDialogue(currentNpc));
            }
        }

        private void SpawnNpc(int queueIndex)
        {
            NpcBehavior selectedPrefab =
                GetRandomNpcPrefab();

            if (selectedPrefab == null)
            {
                Debug.LogError(
                    "NpcQueueManager requires at least one NPC prefab.",
                    this);

                return;
            }

            Vector3 spawnPosition = spawnPoint.position;

            if (queueIndex > 0)
            {
                spawnPosition += GetQueueDirection() *
                                 (queueIndex * distanceBetweenNpcs);
            }

            NpcBehavior npc = Instantiate(
                selectedPrefab,
                spawnPosition,
                selectedPrefab.transform.rotation);

            AssignNpcName(npc);

            npcs.Add(npc);
            npc.MoveTo(GetQueuePosition(queueIndex));
            npc.FaceDirection(-GetQueueDirection());
        }

        private NpcBehavior GetRandomNpcPrefab()
        {
            if (npcPrefabs.Count > 0)
            {
                int randomIndex =
                    Random.Range(0, npcPrefabs.Count);

                return npcPrefabs[randomIndex];
            }

            return npcPrefab;
        }

        private void AssignNpcName(NpcBehavior npc)
        {
            if (!randomizeNpcNames ||
                npcNames.Count == 0)
            {
                return;
            }

            NpcDialogue npcDialogue =
                npc.GetComponent<NpcDialogue>();

            if (npcDialogue == null)
            {
                return;
            }

            int randomIndex =
                Random.Range(0, npcNames.Count);

            npcDialogue.SetNpcName(
                npcNames[randomIndex]);
        }

        private Vector3 GetQueuePosition(int queueIndex)
        {
            return frontOfTable.position +
                   GetQueueDirection() *
                   (queueIndex * distanceBetweenNpcs);
        }

        private Vector3 GetQueueDirection()
        {
            Transform directionTransform = queueDirection != null
                ? queueDirection
                : frontOfTable;

            if (directionTransform == null)
            {
                return Vector3.forward;
            }

            Vector3 direction = directionTransform.forward;
            direction.y = 0f;

            if (direction.sqrMagnitude <= 0.001f)
            {
                return Vector3.forward;
            }

            return direction.normalized;
        }

        private void MoveQueueForward()
        {
            Vector3 facingDirection = -GetQueueDirection();

            for (int i = 0; i < npcs.Count; i++)
            {
                if (npcs[i] != null)
                {
                    npcs[i].MoveTo(GetQueuePosition(i));    
                    npcs[i].FaceDirection(facingDirection);
                }
            }
        }

        public bool AcceptNpc()
        {
            if (!CanMakeDecision())
            {
                Debug.LogWarning(
                    "AcceptNpc was rejected because the NPC is not ready for a decision.",
                    this);

                return false;
            }

            NpcBehavior acceptedNpc = npcs[0];

            AcceptedNpc = acceptedNpc;

            Debug.Log(
                $"Accepted NPC: {acceptedNpc.gameObject.name}\n" +
                $"Objective: {acceptedNpc.Objective}",
                acceptedNpc);

            acceptedNpc.transform.SetParent(null, true);
            DontDestroyOnLoad(acceptedNpc.gameObject);

            string sceneName = acceptedNpcSceneName == null
                ? string.Empty
                : acceptedNpcSceneName.Trim();

            if (!string.IsNullOrEmpty(sceneName))
            {
                acceptedNpcSceneName = sceneName;

                StartCoroutine(
                    LoadAcceptedNpcScene());
            }
            else
            {
                Debug.LogError(
                    "NpcQueueManager requires an accepted NPC scene name.",
                    this);
            }

            acceptedNpc.CompleteObjective();

            onNpcAccepted?.Invoke();

            return true;
        }

        public bool DeclineNpc()
        {
            if (!CanMakeDecision())
            {
                return false;
            }

            ResolveCurrentNpc();
            onNpcDeclined?.Invoke();

            return true;
        }

        private bool CanMakeDecision()
        {
            if (npcs.Count == 0 ||
                npcs[0] == null ||
                npcs[0].PlacedObject == null ||
                npcs[0].IsPlacingObject ||
                isResolving ||
                !dialogueFinished ||
                Time.time < nextDecisionTime)
            {
                return false;
            }

            nextDecisionTime = Time.time + decisionCooldown;
            return true;
        }

        private void ResolveCurrentNpc()
        {
            if (isResolving || npcs.Count == 0)
            {
                return;
            }

            isResolving = true;

            StartCoroutine(
                ResolveCurrentNpcRoutine(npcs[0]));
        }

        private IEnumerator ResolveCurrentNpcRoutine(
            NpcBehavior currentNpc)
        {
            if (currentNpc != null)
            {
                yield return currentNpc.RetrievePlacedObject(
                    objectRetrievalDuration);
            }

            if (npcs.Count > 0 &&
                npcs[0] == currentNpc)
            {
                npcs.RemoveAt(0);
            }

            dialogueStarted = false;
            dialogueFinished = false;
            isResolving = false;

            if (currentNpc != null)
            {
                currentNpc.DepartAndDisappear(
                    -GetQueueDirection(),
                    departureDistance,
                    departureDuration);
            }

            SpawnNpc(npcs.Count);
            MoveQueueForward();
        }

        public NpcBehavior GetCurrentNpc()
        {
            if (npcs.Count == 0)
            {
                return null;
            }

            return npcs[0];
        }

        public GameObject GetCurrentDecisionObject()
        {
            NpcBehavior currentNpc = GetCurrentNpc();

            if (currentNpc == null)
            {
                return null;
            }

            return currentNpc.PlacedObject;
        }

        private IEnumerator BeginNpcDialogue(NpcBehavior currentNpc)
        {
            dialogueStarted = true;
            dialogueFinished = false;

            if (vrEyes != null)
            {
                Vector3 directionToPlayer =
                    vrEyes.position - currentNpc.transform.position;

                currentNpc.FaceDirection(directionToPlayer);
            }

            NpcDialogue npcDialogue =
                currentNpc.GetComponent<NpcDialogue>();

            if (npcNameText != null)
            {
                npcNameText.text = npcDialogue != null
                    ? npcDialogue.NpcName
                    : "NPC";

                npcNameText.gameObject.SetActive(true);
            }

            if (dialogueText == null)
            {
                Debug.LogWarning(
                    "NpcQueueManager requires a TMP dialogue text reference.",
                    this);

                dialogueFinished = true;
                yield break;
            }

            string dialogueToDisplay =
                GetDialogueText(currentNpc);

            dialogueText.gameObject.SetActive(true);
            dialogueText.text = string.Empty;

            float characterDelay = Mathf.Max(
                0.01f,
                secondsPerCharacter);

            foreach (char character in dialogueToDisplay)
            {
                dialogueText.text += character;
                yield return new WaitForSeconds(characterDelay);
            }

            yield return new WaitForSeconds(
                Mathf.Max(0.01f, dialogueDuration));

            dialogueText.gameObject.SetActive(false);

            if (npcNameText != null)
            {
                npcNameText.gameObject.SetActive(false);
            }

            dialogueFinished = true;
        }

        private string GetDialogueText(NpcBehavior currentNpc)
        {
            NpcDialogue npcDialogue =
                currentNpc.GetComponent<NpcDialogue>();

            if (npcDialogue == null ||
                npcDialogue.LineCount == 0)
            {
                return defaultDialogueText;
            }

            StringBuilder dialogueBuilder =
                new StringBuilder();

            for (int i = 0; i < npcDialogue.LineCount; i++)
            {
                string line = npcDialogue.GetLine(i);

                if (string.IsNullOrWhiteSpace(line))
                {
                    continue;
                }

                if (dialogueBuilder.Length > 0)
                {
                    dialogueBuilder.AppendLine();
                }

                dialogueBuilder.Append(line);
            }

            return dialogueBuilder.Length > 0
                ? dialogueBuilder.ToString()
                : defaultDialogueText;
        }

        private void OnDrawGizmos()
        {
            //lit just to show which way the queue is facing for the devs
            if (!showQueueDirectionGizmo)
            {
                return;
            }

            Vector3 arrowStart = frontOfTable != null
                ? frontOfTable.position
                : transform.position;

            Vector3 direction = GetQueueDirection();
            Vector3 sideDirection =
                Vector3.Cross(Vector3.up, direction).normalized;

            Vector3 arrowEnd =
                arrowStart + direction * queueDirectionArrowLength;

            Vector3 arrowHeadBase =
                arrowEnd - direction * queueDirectionArrowHeadLength;

            Vector3 leftArrowHead =
                arrowHeadBase + sideDirection * queueDirectionArrowHeadWidth;

            Vector3 rightArrowHead =
                arrowHeadBase - sideDirection * queueDirectionArrowHeadWidth;

            Gizmos.color = queueDirectionColor;

            Gizmos.DrawLine(arrowStart, arrowEnd);
            Gizmos.DrawLine(arrowEnd, leftArrowHead);
            Gizmos.DrawLine(arrowEnd, rightArrowHead);
            Gizmos.DrawSphere(arrowStart, 0.05f);
        }

        private IEnumerator LoadAcceptedNpcScene()
        {
            string sceneName = acceptedNpcSceneName == null
                ? string.Empty
                : acceptedNpcSceneName.Trim();

            if (string.IsNullOrEmpty(sceneName))
            {
                Debug.LogError(
                    "Accepted NPC scene name is empty.",
                    this);

                yield break;
            }

            Time.timeScale = 1f;

            Debug.Log(
                $"Starting async load for scene '{sceneName}'.",
                this);

            AsyncOperation loadOperation =
                SceneManager.LoadSceneAsync(
                    sceneName,
                    LoadSceneMode.Single);

            if (loadOperation == null)
            {
                Debug.LogError(
                    $"Unity could not start loading scene '{sceneName}'.",
                    this);

                yield break;
            }

            loadOperation.allowSceneActivation = true;

            float elapsedTime = 0f;
            const float loadTimeout = 30f;

            while (!loadOperation.isDone)
            {
                elapsedTime += Time.unscaledDeltaTime;

                Debug.Log(
                    $"Loading '{sceneName}': " +
                    $"{loadOperation.progress * 100f:0}% complete.",
                    this);

                if (elapsedTime >= loadTimeout)
                {
                    Debug.LogError(
                        $"Scene '{sceneName}' did not finish loading within " +
                        $"{loadTimeout} seconds. Check Awake, OnEnable, and Start " +
                        "methods in the destination scene.",
                        this);

                    yield break;
                }

                yield return null;
            }

            Debug.Log(
                $"Scene '{sceneName}' loaded successfully.",
                this);
        }
    }
}