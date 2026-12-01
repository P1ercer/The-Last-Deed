using UnityEngine;
using UnityEngine.XR;
using UnityEngine.SceneManagement;

namespace GameAssets.Scripts
{
    public class ObjectiveItem : MonoBehaviour
    {
        [Header("Mission")]
        [SerializeField] private string missionName;

        [Header("Right Controller Touch")]
        [SerializeField] private Transform rightController;
        [SerializeField] private float touchDistance = 0.15f;
        [SerializeField] private bool disableAfterCompletion = true;

        [Header("Completion Scene")]
        [SerializeField] private string completionSceneName;

        private InputDevice rightControllerDevice;
        private bool wasPrimaryButtonPressed;
        private bool wasSecondaryButtonPressed;
        private bool hasCompletedObjective;
        private bool sceneLoadStarted;

        private void Awake()
        {
            if (rightController == null)
            {
                Debug.LogWarning(
                    "ObjectiveItem requires the Right Controller reference.",
                    this);
            }
        }

        private void Update()
        {
            UpdateRightControllerDevice();

            if (!rightControllerDevice.isValid ||
                !rightControllerDevice.TryGetFeatureValue(
                    CommonUsages.secondaryButton,
                    out bool isSecondaryButtonPressed))
            {
                wasSecondaryButtonPressed = false;
                return;
            }

            bool wasPressedThisFrame =
                isSecondaryButtonPressed &&
                !wasSecondaryButtonPressed;

            wasSecondaryButtonPressed =
                isSecondaryButtonPressed;

            if (wasPressedThisFrame &&
                IsRightControllerTouching())
            {
                TryCompleteObjective();
            }
        }

        private void UpdateRightControllerDevice()
        {
            if (!rightControllerDevice.isValid)
            {
                rightControllerDevice =
                    InputDevices.GetDeviceAtXRNode(
                        XRNode.RightHand);
            }
        }

        private bool IsRightControllerTouching()
        {
            if (rightController == null)
            {
                return false;
            }

            Collider[] objectiveColliders =
                GetComponentsInChildren<Collider>();

            foreach (Collider objectiveCollider in objectiveColliders)
            {
                if (objectiveCollider == null ||
                    !objectiveCollider.enabled)
                {
                    continue;
                }

                Vector3 closestPoint =
                    objectiveCollider.ClosestPoint(
                        rightController.position);

                if (Vector3.Distance(
                        rightController.position,
                        closestPoint) <= touchDistance)
                {
                    return true;
                }
            }

            return Vector3.Distance(
                rightController.position,
                transform.position) <= touchDistance;
        }

        private void TryCompleteObjective()
        {
            if (hasCompletedObjective ||
                !IsObjectiveItem())
            {
                return;
            }

            NpcBehavior acceptedNpc =
                NpcQueueManager.AcceptedNpc;

            if (acceptedNpc == null ||
                acceptedNpc.IsObjectiveComplete)
            {
                return;
            }

            MissionStage currentStage =
                acceptedNpc.CurrentMissionStage;

            if (currentStage == null ||
                !string.Equals(
                    missionName,
                    acceptedNpc.MissionName,
                    System.StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            hasCompletedObjective = true;

            acceptedNpc.CompleteObjective();

            if (acceptedNpc.IsObjectiveComplete)
            {
                NpcQueueManager.FinishAcceptedMission();
            }

            if (disableAfterCompletion)
            {
                gameObject.SetActive(false);
            }

            LoadCompletionScene();
        }

        private bool IsObjectiveItem()
        {
            Transform currentTransform =
                transform;

            while (currentTransform != null)
            {
                if (currentTransform.tag == "objective item")
                {
                    return true;
                }

                currentTransform =
                    currentTransform.parent;
            }

            return false;
        }

        private void LoadCompletionScene()
        {
            if (sceneLoadStarted)
            {
                return;
            }

            string sceneName =
                completionSceneName == null
                    ? string.Empty
                    : completionSceneName.Trim();

            if (string.IsNullOrEmpty(sceneName))
            {
                return;
            }

            if (SceneManager.GetActiveScene().name ==
                sceneName)
            {
                return;
            }

            sceneLoadStarted = true;

            SceneManager.LoadScene(
                sceneName);
        }
    }
}