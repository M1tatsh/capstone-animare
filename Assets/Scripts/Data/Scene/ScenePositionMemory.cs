using System.Collections.Generic;
using UnityEngine;

namespace Data.Scene
{
    public static class ScenePositionMemory
    {
        private static readonly Dictionary<string, Vector3> positionsBySceneName = new Dictionary<string, Vector3>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnStart()
        {
            positionsBySceneName.Clear();
        }

        public static void Remember(string sceneName, Vector3 position)
        {
            positionsBySceneName[sceneName] = position;
        }

        public static bool TryTake(string sceneName, out Vector3 position)
        {
            if (!positionsBySceneName.TryGetValue(sceneName, out position))
                return false;

            positionsBySceneName.Remove(sceneName);
            return true;
        }

        public static void Clear()
        {
            positionsBySceneName.Clear();
        }
    }
}
