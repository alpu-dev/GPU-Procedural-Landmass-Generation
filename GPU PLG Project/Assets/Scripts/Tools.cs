using UnityEngine;

namespace VectorTools
{
    public static class VectorTools
    {
        public static int[] ToArray(this Vector3Int v)
        {
            return new int[] { v.x, v.y, v.z };
        }
    }
}