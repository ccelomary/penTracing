using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace PenTracing
{
    public class PenTracingController : MonoBehaviour
    {
        [Header("Input")]
        [Tooltip("Pointer position (new Input System). Bind to <Pointer>/position.")]
        [SerializeField] private InputActionReference positionAction;
        [Tooltip("Pointer press (new Input System). Bind to <Pointer>/press.")]
        [SerializeField] private InputActionReference pressAction;

        [Header("Drawing")]
        [SerializeField] private Camera drawingCamera;
        [SerializeField] private LineRenderer strokePrefab;
        [SerializeField] private Transform strokeRoot;
        [SerializeField] private float minPointDistance = 0.01f;

        [Header("Tracing Guide")]
        [Tooltip("Optional guide points for the current letter. Used for simple accuracy checks.")]
        [SerializeField] private Transform[] guidePoints;
        [SerializeField] private float guideTolerance = 0.05f;

        [Header("Lesson")]
        [SerializeField] private string[] lessonLetters = { "A", "B", "C" };
        [SerializeField] private int currentLessonIndex;

        private readonly List<Vector3> currentPoints = new List<Vector3>();
        private readonly List<LineRenderer> strokes = new List<LineRenderer>();
        private LineRenderer activeStroke;
        private bool isDrawing;

        private void OnEnable()
        {
            if (positionAction != null)
            {
                positionAction.action.Enable();
            }

            if (pressAction != null)
            {
                pressAction.action.Enable();
                pressAction.action.started += OnPressStarted;
                pressAction.action.canceled += OnPressCanceled;
            }
        }

        private void OnDisable()
        {
            if (positionAction != null)
            {
                positionAction.action.Disable();
            }

            if (pressAction != null)
            {
                pressAction.action.started -= OnPressStarted;
                pressAction.action.canceled -= OnPressCanceled;
                pressAction.action.Disable();
            }
        }

        private void Update()
        {
            if (!isDrawing || positionAction == null || drawingCamera == null)
            {
                return;
            }

            Vector2 screenPosition = positionAction.action.ReadValue<Vector2>();
            Vector3 worldPosition = ScreenToWorld(screenPosition);

            if (currentPoints.Count == 0 || Vector3.Distance(currentPoints[currentPoints.Count - 1], worldPosition) >= minPointDistance)
            {
                AddPoint(worldPosition);
            }
        }

        public void ClearStrokes()
        {
            foreach (LineRenderer stroke in strokes)
            {
                if (stroke != null)
                {
                    Destroy(stroke.gameObject);
                }
            }

            strokes.Clear();
            currentPoints.Clear();
            activeStroke = null;
            isDrawing = false;
        }

        public void NextLesson()
        {
            currentLessonIndex = Mathf.Clamp(currentLessonIndex + 1, 0, lessonLetters.Length - 1);
            ClearStrokes();
        }

        public string CurrentLetter()
        {
            if (lessonLetters == null || lessonLetters.Length == 0)
            {
                return string.Empty;
            }

            return lessonLetters[Mathf.Clamp(currentLessonIndex, 0, lessonLetters.Length - 1)];
        }

        public bool IsTracingAccurate()
        {
            if (guidePoints == null || guidePoints.Length == 0 || currentPoints.Count == 0)
            {
                return false;
            }

            foreach (Transform guide in guidePoints)
            {
                if (guide == null)
                {
                    continue;
                }

                bool closeEnough = false;
                foreach (Vector3 point in currentPoints)
                {
                    if (Vector3.Distance(point, guide.position) <= guideTolerance)
                    {
                        closeEnough = true;
                        break;
                    }
                }

                if (!closeEnough)
                {
                    return false;
                }
            }

            return true;
        }

        private void OnPressStarted(InputAction.CallbackContext context)
        {
            BeginStroke();
        }

        private void OnPressCanceled(InputAction.CallbackContext context)
        {
            EndStroke();
        }

        private void BeginStroke()
        {
            if (strokePrefab == null)
            {
                return;
            }

            LineRenderer newStroke = Instantiate(strokePrefab, strokeRoot != null ? strokeRoot : transform);
            newStroke.positionCount = 0;

            strokes.Add(newStroke);
            activeStroke = newStroke;
            currentPoints.Clear();
            isDrawing = true;
        }

        private void EndStroke()
        {
            isDrawing = false;
            activeStroke = null;
        }

        private void AddPoint(Vector3 point)
        {
            currentPoints.Add(point);

            if (activeStroke == null)
            {
                return;
            }

            activeStroke.positionCount = currentPoints.Count;
            activeStroke.SetPositions(currentPoints.ToArray());
        }

        private Vector3 ScreenToWorld(Vector2 screenPosition)
        {
            Vector3 position = new Vector3(screenPosition.x, screenPosition.y, Mathf.Abs(drawingCamera.transform.position.z));
            return drawingCamera.ScreenToWorldPoint(position);
        }
    }
}
