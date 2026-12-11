using DG.Tweening;
using UnityEngine;

namespace Gameplay.Rotation
{
    [DefaultExecutionOrder(50)]
    public class CameraHeightClamp : MonoBehaviour
    {
        [SerializeField] private Transform pivot;

        [Header("Lowest Height")]
        [SerializeField] private bool useMinimumHeight = true;
        [SerializeField] private float minimumHeight = 0f;

        [Header("Highest Height")]
        [SerializeField] private bool useMaximumHeight = false;
        [SerializeField] private float maximumHeight = 20f;

        [Header("Changing Limits")]
        [SerializeField] private float limitChangeDuration = 0.5f;
        [SerializeField] private Ease limitChangeEase = Ease.InOutSine;

        [Header("Scene View")]
        [SerializeField] private float guideLineWidth = 30f;

        public float MinimumHeight => minimumHeight;
        public float MaximumHeight => maximumHeight;

        private Tween minimumTween;
        private Tween maximumTween;

        void Start()
        {
            if (pivot == null && Camera.main != null)
                pivot = Camera.main.transform.parent;

            if (pivot == null)
            {
                Debug.LogWarning("CameraHeightClamp: No camera pivot was found. Drag the CameraPivot into the Pivot field.", this);
                enabled = false;
            }
        }

        void LateUpdate()
        {
            Vector3 pivotPosition = pivot.position;
            float clampedHeight = pivotPosition.y;

            if (useMaximumHeight)
                clampedHeight = Mathf.Min(clampedHeight, maximumHeight);

            if (useMinimumHeight)
                clampedHeight = Mathf.Max(clampedHeight, minimumHeight);

            if (clampedHeight == pivotPosition.y)
                return;

            pivotPosition.y = clampedHeight;
            pivot.position = pivotPosition;
        }

        void OnDestroy()
        {
            DOTween.Kill(this);
        }

        public void SetMinimumHeight(float newHeight)
        {
            SetMinimumHeight(newHeight, limitChangeDuration);
        }

        public void SetMinimumHeight(float newHeight, float duration)
        {
            useMinimumHeight = true;

            if (minimumTween != null && minimumTween.IsActive())
                minimumTween.Kill();

            if (duration <= 0f)
            {
                minimumHeight = newHeight;
                return;
            }

            minimumTween = DOTween.To(() => minimumHeight, value => minimumHeight = value, newHeight, duration)
                .SetEase(limitChangeEase)
                .SetTarget(this);
        }

        public void SetMaximumHeight(float newHeight)
        {
            SetMaximumHeight(newHeight, limitChangeDuration);
        }

        public void SetMaximumHeight(float newHeight, float duration)
        {
            useMaximumHeight = true;

            if (maximumTween != null && maximumTween.IsActive())
                maximumTween.Kill();

            if (duration <= 0f)
            {
                maximumHeight = newHeight;
                return;
            }

            maximumTween = DOTween.To(() => maximumHeight, value => maximumHeight = value, newHeight, duration)
                .SetEase(limitChangeEase)
                .SetTarget(this);
        }

        public void SetMinimumHeightFrom(Transform marker)
        {
            if (marker != null)
                SetMinimumHeight(marker.position.y);
        }

        public void SetMaximumHeightFrom(Transform marker)
        {
            if (marker != null)
                SetMaximumHeight(marker.position.y);
        }

        public void SetMinimumEnabled(bool isEnabled)
        {
            useMinimumHeight = isEnabled;
        }

        public void SetMaximumEnabled(bool isEnabled)
        {
            useMaximumHeight = isEnabled;
        }

        void OnDrawGizmosSelected()
        {
            Vector3 center = pivot != null ? pivot.position : transform.position;
            float halfWidth = guideLineWidth * 0.5f;

            if (useMinimumHeight)
            {
                Gizmos.color = Color.cyan;
                Gizmos.DrawLine(new Vector3(center.x - halfWidth, minimumHeight, center.z), new Vector3(center.x + halfWidth, minimumHeight, center.z));
                Gizmos.DrawLine(new Vector3(center.x, minimumHeight, center.z - halfWidth), new Vector3(center.x, minimumHeight, center.z + halfWidth));
            }

            if (useMaximumHeight)
            {
                Gizmos.color = Color.magenta;
                Gizmos.DrawLine(new Vector3(center.x - halfWidth, maximumHeight, center.z), new Vector3(center.x + halfWidth, maximumHeight, center.z));
                Gizmos.DrawLine(new Vector3(center.x, maximumHeight, center.z - halfWidth), new Vector3(center.x, maximumHeight, center.z + halfWidth));
            }
        }
    }
}
