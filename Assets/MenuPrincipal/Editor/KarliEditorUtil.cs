using TMPro;
using UnityEditor;
using UnityEngine;

namespace Karli.EditorUtil
{
    public static class KarliEditorUtil
    {
        /// <summary>
        /// Los textos 3D (TextMeshPro) usan RectTransform, que guarda la posición dos veces
        /// (m_LocalPosition y m_AnchoredPosition). Si no coinciden, al cargar la escena desde otra
        /// los textos aparecen fuera de lugar. Esto las iguala antes de guardar.
        /// </summary>
        public static void SincronizarTextos()
        {
            var textos = Object.FindObjectsByType<TextMeshPro>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var t in textos)
            {
                var rt = t.rectTransform;
                Vector3 pos = rt.localPosition;
                Quaternion rot = rt.localRotation;
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition3D = pos;
                rt.localPosition = pos;
                rt.localRotation = rot;
                t.ForceMeshUpdate();
                EditorUtility.SetDirty(rt);
                EditorUtility.SetDirty(t);
            }
        }
    }
}
