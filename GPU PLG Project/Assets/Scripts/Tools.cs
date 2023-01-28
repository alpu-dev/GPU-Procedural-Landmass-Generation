using System.Collections.Generic;
using UnityEngine;

namespace VectorTools
{
    public static class VectorTools
    {
        public static int[] ToArray(this Vector2Int v)
        {
            return new int[] { v.x, v.y };
        }
        public static int[] ToArray(this Vector3Int v)
        {
            return new int[] { v.x, v.y, v.z };
        }
    }
}

namespace ListsExtensionsNamespace
{
    public static class ListsExtensions
    {
        /// <summary>
        /// Extracts the data needed by CurveKeys from Keyframes.
        /// </summary>
        /// <param name="keyframes">Array of Keyframes where data will be obtained from.</param>
        /// <returns>List of CurveKeys.</returns>
        private static List<CurveKey> ToCurveKey(this Keyframe[] keyframes)
        {
            List<CurveKey> curveKeys = new List<CurveKey>();
            CurveKey curveKey;

            foreach (Keyframe keyframe in keyframes)
            {
                curveKey.time = keyframe.time;
                curveKey.value = keyframe.value;
                curveKey.inTangent = keyframe.inTangent;
                curveKey.outTangent = keyframe.outTangent;
                curveKeys.Add(curveKey);
            }

            return curveKeys;
        }
    }
}