using System.Collections.Generic;
using UnityEngine;

namespace Gameplay.Rotation
{
    public class SwingPoint : MonoBehaviour
    {
        private static readonly List<SwingPoint> activePoints = new List<SwingPoint>();

        public static IReadOnlyList<SwingPoint> ActivePoints => activePoints;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            activePoints.Clear();
        }

        void OnEnable()
        {
            activePoints.Add(this);
        }

        void OnDisable()
        {
            activePoints.Remove(this);
        }

        void OnDrawGizmos()
        {
            Gizmos.color = new Color(1f, 0.6f, 0.1f, 1f);
            Gizmos.DrawWireCube(transform.position, Vector3.one * 1.1f);
        }
    }
}
