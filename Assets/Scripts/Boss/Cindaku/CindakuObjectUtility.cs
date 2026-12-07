using UnityEngine;

namespace Gurindam.Boss.Cindaku
{
    /// <summary>
    /// EditMode-safe Unity object destruction helper.
    /// </summary>
    internal static class CindakuObjectUtility
    {
        public static void SafeDestroy(Object obj)
        {
            if (obj == null)
            {
                return;
            }

            if (Application.isPlaying)
            {
                Object.Destroy(obj);
            }
            else
            {
                Object.DestroyImmediate(obj);
            }
        }
    }
}
