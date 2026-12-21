using System.Linq;
using UnityEngine;

namespace AccSaber.Consts
{
    internal static class MiscConsts
    {
        public const string ModId = "AccSaber";

        public static Material BORDER_MATERIAL => Resources.FindObjectsOfTypeAll<Material>().Last(x => x.name == "UINoGlowRoundEdge");

        public const char Star = (char)9733;
        public const char Heart = (char)9829;
    }
}
