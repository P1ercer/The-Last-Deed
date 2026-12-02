using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.XR;

namespace GameAssets.Scripts
{
    public class ObjectiveCanvasController : MonoBehaviour
    {
        [Header("Canvas")]
        [SerializeField] private GameObject objectiveCanvas;
        [SerializeField] private Transform leftController;
        [SerializeField] private Vector3 canvasLocalPosition =
            new Vector3(0f, 0.05f, 0.15f);
        [SerializeField] private Vector3 canvasLocalEulerAngles =
            new Vector3(45f, 0f, 0f);

        [Header("Canvas Text")]
        [SerializeField] private TMP_Text objectiveText;
        [Header("Objective Display")]
        [SerializeField] private Color completedObjectiveColor =
            new Color(0.6f, 0.6f, 0.6f, 1f);

        private bool wasPrimaryButtonPressed;
        private InputDevice leftControllerDevice;

        private void Awake()
        {
            if (objectiveCanvas != null &&
                leftController != null)
            {
                objectiveCanvas.transform.SetParent(
                    leftController,
                    false);

                objectiveCanvas.transform.localPosition =
                    canvasLocalPosition;

                objectiveCanvas.transform.localRotation =
                    Quaternion.Euler(
                        45f,
                        0f,
                        0f);

                objectiveCanvas.SetActive(false);
            }
        }

        private void Update()
        {
            UpdateLeftController();

            if (!leftControllerDevice.isValid ||
                !leftControllerDevice.TryGetFeatureValue(
                    CommonUsages.primaryButton,
                    out bool isPrimaryButtonPressed))
            {
                wasPrimaryButtonPressed = false;
                return;
            }

            bool wasPressedThisFrame =
                isPrimaryButtonPressed &&
                !wasPrimaryButtonPressed;

            wasPrimaryButtonPressed =
                isPrimaryButtonPressed;

            if (wasPressedThisFrame)
            {
                ToggleObjectiveCanvas();
            }

            if (objectiveCanvas != null &&
                objectiveCanvas.activeSelf)
            {
                RefreshObjectiveText();
            }
        }

        private void UpdateLeftController()
        {
            if (!leftControllerDevice.isValid)
            {
                leftControllerDevice =
                    InputDevices.GetDeviceAtXRNode(
                        XRNode.LeftHand);
            }
        }

        private void ToggleObjectiveCanvas()
        {
            if (objectiveCanvas == null)
            {
                return;
            }

            bool shouldShow =
                !objectiveCanvas.activeSelf;

            objectiveCanvas.SetActive(shouldShow);

            if (shouldShow)
            {
                RefreshObjectiveText();
            }
        }

        private void RefreshObjectiveText()
        {
            if (objectiveText == null)
            {
                return;
            }

            NpcBehavior acceptedNpc =
                NpcQueueManager.AcceptedNpc;

            if (acceptedNpc == null)
            {
                objectiveText.text =
                    "No active mission.";

                return;
            }

            StringBuilder text =
                new StringBuilder();

            if (acceptedNpc.MissionStageCount == 0)
            {
                text.AppendLine(
                    acceptedNpc.Objective);

                objectiveText.text =
                    text.ToString();

                return;
            }

            text.AppendLine("MISSION");

            for (int i = 0;
                 i < acceptedNpc.MissionStageCount;
                 i++)
            {
                MissionStage stage =
                    acceptedNpc.MissionStages[i];

                bool isComplete =
                    acceptedNpc.IsMissionStageComplete(i);

                string stageStatus =
                    isComplete ? "[Complete]" : "[Active]";

                string completedColor =
                    ColorUtility.ToHtmlStringRGBA(
                        completedObjectiveColor);

                string stageText =
                    $"{stageStatus} Stage {i + 1}: " +
                    $"{stage.StageName}";

                string objectiveStageText =
                    stage.Objective;

                if (isComplete)
                {
                    stageText =
                        $"<color=#{completedColor}>" +
                        $"{stageText}</color>";

                    objectiveStageText =
                        $"<color=#{completedColor}>" +
                        $"{objectiveStageText}</color>";
                }

                text.AppendLine();

                text.AppendLine(stageText);

                text.AppendLine();

                text.AppendLine(objectiveStageText);
            }

            string objectiveTextValue =
                acceptedNpc.Objective;

            if (acceptedNpc.IsObjectiveComplete)
            {
                string completedColor =
                    ColorUtility.ToHtmlStringRGBA(
                        completedObjectiveColor);

                objectiveTextValue =
                    $"<color=#{completedColor}>" +
                    $"{objectiveTextValue}</color>";
            }

            text.AppendLine(objectiveTextValue);

            objectiveText.text =
                text.ToString();
        }
    }
}