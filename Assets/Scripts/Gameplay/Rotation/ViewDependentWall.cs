using UnityEngine;

namespace Gameplay.Rotation
{
    public class ViewDependentWall : MonoBehaviour
    {
        public enum FaceOnBehavior
        {
            ActLikeBuilding,
            Ignore
        }

        public enum EdgeOnBehavior
        {
            Flatten,
            OnlyBlockOwnDepth
        }

        [SerializeField] private FaceOnBehavior whenSeenFaceOn = FaceOnBehavior.ActLikeBuilding;
        [SerializeField] private EdgeOnBehavior whenSeenEdgeOn = EdgeOnBehavior.Flatten;

        public bool IgnoredWhenFaceOn => whenSeenFaceOn == FaceOnBehavior.Ignore;
        public bool OnlyBlocksOwnDepthWhenEdgeOn => whenSeenEdgeOn == EdgeOnBehavior.OnlyBlockOwnDepth;
    }
}
