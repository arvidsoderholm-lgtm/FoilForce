using UnityEngine;

namespace FoilForce
{
    /// <summary>Vinden över banan. Den kommer rakt från märke 1 (norr, +z) och varierar lite i styrka och riktning.</summary>
    public static class Vind
    {
        /// <summary>Medelvind i knop. Ändras i pausmenyn.</summary>
        public static float Knop = 14f;
        public static float ByAndel = 0.08f;     // byar, andel av medelvinden
        public static float VridGrader = 4f;     // hur mycket vinden vrider

        public const float MsTillKnop = 1.94384f;

        /// <summary>Vindens hastighet (dit den blåser) vid platsen p och tiden t.</summary>
        public static Vector3 Vid(Vector3 p, float t)
        {
            float by = Mathf.Sin(p.x * 0.013f + t * 0.21f) * 0.6f + Mathf.Sin(p.z * 0.017f + (t * 0.37f) + 1.7f) * 0.4f;
            float vrid = (Mathf.Sin(t * 0.047f) * 0.7f + Mathf.Sin(p.x * 0.006f + t * 0.11f) * 0.3f) * VridGrader * Mathf.Deg2Rad;
            float v = Knop / MsTillKnop * (1f + ByAndel * by);
            return new Vector3(Mathf.Sin(vrid) * v, 0f, -Mathf.Cos(vrid) * v);
        }
    }
}
