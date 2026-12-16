using UnityEditor;
using UnityEngine;
using SekiroLike.Campaign;

namespace SekiroLike.EditorTools
{
    internal static class DuelPresentationMenu
    {
        [MenuItem("SekiroLike/Duel/Chỉnh chữ và cảnh phim")]
        static void SelectPresentation()
        {
            var settings = Resources.Load<DuelPresentation>("DuelPresentation");
            Selection.activeObject = settings;
            EditorGUIUtility.PingObject(settings);
        }
    }
}
