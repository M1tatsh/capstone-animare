using System.Collections.Generic;
using UnityEngine;

namespace Gameplay.Player
{
    public static class FormUnlockMemory
    {
        private static readonly HashSet<PlayerForm> rememberedForms = new HashSet<PlayerForm>();

        public static IEnumerable<PlayerForm> RememberedForms
        {
            get { return rememberedForms; }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnStart()
        {
            rememberedForms.Clear();
        }

        public static void Remember(PlayerForm form)
        {
            rememberedForms.Add(form);
        }

        public static void Clear()
        {
            rememberedForms.Clear();
        }
    }
}
