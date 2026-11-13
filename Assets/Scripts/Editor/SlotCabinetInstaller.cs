using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace LuckyNumber.EditorTools
{
    /// <summary>
    /// Menu « Lucky Number > Installer le caisson de la machine à sous » : pose ton dessin
    /// (Assets/Art/UI/Table/slot_cabinet.png) autour des rouleaux du mini-jeu.
    /// Les fenêtres transparentes du dessin sont repérées automatiquement, et les trois rouleaux sont placés
    /// et dimensionnés exactement dedans. Le caisson passe devant les rouleaux (les fenêtres laissent voir les symboles,
    /// les clics passent au travers) ; l'indication du haut et le résultat du bas sont décalés s'ils le chevauchent.
    /// Première fois : le caisson est posé à la taille du dessin, sa fenêtre du milieu sur le rouleau du milieu.
    /// Ensuite, déplace ou redimensionne « Cabinet » comme tu veux et relance le menu : les rouleaux suivent.
    /// </summary>
    public static class SlotCabinetInstaller
    {
        const string SpritePath = "Assets/Art/UI/Table/slot_cabinet.png";

        [MenuItem("Lucky Number/Installer le caisson de la machine à sous", false, 19)]
        static void Install()
        {
            var view = Object.FindAnyObjectByType<SlotMachineView>(FindObjectsInactive.Include);
            var content = view != null ? view.transform.Find("Content") as RectTransform : null;
            var reels = new RectTransform[3];
            for (int i = 0; i < 3 && content != null; i++) reels[i] = content.Find($"Reel{i + 1}") as RectTransform;
            if (content == null || System.Array.Exists(reels, r => r == null))
            {
                EditorUtility.DisplayDialog("Lucky Number", "Machine à sous introuvable (SlotMachineView > Content > Reel1..3).", "OK");
                return;
            }

            var holes = FindHoles(SpritePath, out Vector2Int size);
            if (holes.Count < 3)
            {
                EditorUtility.DisplayDialog("Lucky Number",
                    $"Je ne trouve pas trois fenêtres transparentes dans {SpritePath} (trouvées : {holes.Count}). " +
                    "Les fenêtres doivent être entièrement transparentes et entourées par le dessin.", "OK");
                return;
            }
            holes = holes.GetRange(0, 3);

            AssetDatabase.ImportAsset(SpritePath);
            if (AssetImporter.GetAtPath(SpritePath) is TextureImporter importer && importer.textureType != TextureImporterType.Sprite)
            {
                PixelArtImporter.Apply(importer);
                importer.SaveAndReimport();
            }
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(SpritePath);

            Undo.RegisterFullObjectHierarchyUndo(content.gameObject, "Installer le caisson de la machine à sous");

            // Caisson : coin haut-gauche comme repère (positions entières, pixel art net).
            var cabinet = content.Find("Cabinet") as RectTransform;
            // Dessin remplacé par un autre de taille différente : on repart de sa taille réelle
            // (une taille gardée seulement si c'est un multiple exact du dessin, ex. ×2).
            bool keepsSize = cabinet != null && IsWholeMultiple(cabinet.rect.size, size);
            if (cabinet == null || !keepsSize)
            {
                if (cabinet == null)
                {
                    cabinet = GameUIBuilder.Node("Cabinet", content);
                    Undo.RegisterCreatedObjectUndo(cabinet.gameObject, "Installer le caisson de la machine à sous");
                }
                cabinet.anchorMin = cabinet.anchorMax = new Vector2(0.5f, 0.5f);
                cabinet.pivot = new Vector2(0f, 1f);
                cabinet.sizeDelta = size;
                var mid = reels[1];
                Vector2 midTopLeft = mid.anchoredPosition + new Vector2(-mid.rect.width * 0.5f, mid.rect.height * 0.5f);
                cabinet.anchoredPosition = new Vector2(Mathf.Round(midTopLeft.x - holes[1].x), Mathf.Round(midTopLeft.y + holes[1].y));
            }
            var image = cabinet.GetComponent<Image>() ?? cabinet.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.raycastTarget = false;   // les clics sur les rouleaux passent au travers

            // Rouleaux dans les fenêtres (en tenant compte d'un éventuel redimensionnement du caisson).
            Vector2 scale = new Vector2(cabinet.rect.width / size.x, cabinet.rect.height / size.y);
            Vector2 topLeft = cabinet.anchoredPosition - new Vector2(cabinet.pivot.x * cabinet.rect.width, (cabinet.pivot.y - 1f) * cabinet.rect.height);
            for (int i = 0; i < 3; i++)
            {
                var h = holes[i];
                var reel = reels[i];
                Undo.RecordObject(reel, "Installer le caisson de la machine à sous");
                Vector2 holeSize = new Vector2(h.width * scale.x, h.height * scale.y);
                reel.sizeDelta = holeSize;
                reel.anchoredPosition = new Vector2(topLeft.x + h.x * scale.x + holeSize.x * reel.pivot.x,
                                                    topLeft.y - h.y * scale.y - holeSize.y * (1f - reel.pivot.y));
            }

            // Ligne gagnante sur toute la largeur des rouleaux, à leur milieu.
            var payline = content.Find("Payline") as RectTransform;
            if (payline != null)
            {
                Undo.RecordObject(payline, "Installer le caisson de la machine à sous");
                float left = reels[0].anchoredPosition.x - reels[0].rect.width * 0.5f;
                float right = reels[2].anchoredPosition.x + reels[2].rect.width * 0.5f;
                payline.sizeDelta = new Vector2(right - left, payline.sizeDelta.y);
                payline.anchoredPosition = new Vector2((left + right) * 0.5f, reels[1].anchoredPosition.y);
            }

            // Ordre d'affichage : rouleaux et ligne gagnante, puis le caisson, puis les textes.
            int after = Mathf.Max(reels[0].GetSiblingIndex(), reels[1].GetSiblingIndex(), reels[2].GetSiblingIndex(),
                                  payline != null ? payline.GetSiblingIndex() : 0);
            cabinet.SetSiblingIndex(after);
            if (cabinet.GetSiblingIndex() < after) cabinet.SetSiblingIndex(after + 1);

            // Textes au-dessus et au-dessous du caisson, sans chevauchement.
            float cabTop = topLeft.y, cabBottom = topLeft.y - cabinet.rect.height, half = content.rect.height * 0.5f;
            if (content.Find("Hint") is RectTransform hint)
            {
                float bottom = -half + 0f; // non utilisé si l'ancre n'est pas en haut
                if (Mathf.Approximately(hint.anchorMin.y, 1f))
                {
                    bottom = half + hint.anchoredPosition.y - hint.rect.height * hint.pivot.y;
                    if (bottom < cabTop + 2f)
                    {
                        Undo.RecordObject(hint, "Installer le caisson de la machine à sous");
                        hint.anchoredPosition += new Vector2(0f, cabTop + 2f - bottom);
                    }
                }
            }
            if (content.Find("Result") is RectTransform result && Mathf.Approximately(result.anchorMin.y, 0f))
            {
                float top = -half + result.anchoredPosition.y + result.rect.height * (1f - result.pivot.y);
                if (top > cabBottom - 2f)
                {
                    Undo.RecordObject(result, "Installer le caisson de la machine à sous");
                    result.anchoredPosition -= new Vector2(0f, top - (cabBottom - 2f));
                }
            }

            EditorSceneManager.MarkSceneDirty(content.gameObject.scene);
            Selection.activeGameObject = cabinet.gameObject;
            Debug.Log($"[Lucky Number] Caisson de la machine à sous installé, rouleaux placés dans ses fenêtres. Pense à sauvegarder la scène.");
        }

        static bool IsWholeMultiple(Vector2 current, Vector2Int native)
        {
            float kx = current.x / native.x, ky = current.y / native.y;
            return Mathf.Approximately(kx, ky) && Mathf.Approximately(kx, Mathf.Round(kx)) && kx >= 1f;
        }

        /// <summary>
        /// Zones entièrement transparentes du dessin, entourées par le dessin (pas reliées au bord), de plus de 500 pixels,
        /// triées de gauche à droite. Coordonnées depuis le coin haut-gauche de l'image.
        /// </summary>
        static List<RectInt> FindHoles(string path, out Vector2Int size)
        {
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            tex.LoadImage(File.ReadAllBytes(path));
            int w = tex.width, h = tex.height;
            size = new Vector2Int(w, h);
            var pixels = tex.GetPixels32();
            Object.DestroyImmediate(tex);

            bool Clear(int x, int y) => pixels[(h - 1 - y) * w + x].a == 0; // y depuis le haut
            var seen = new bool[w * h];
            var holes = new List<RectInt>();
            var stack = new Stack<Vector2Int>();
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                if (seen[y * w + x] || !Clear(x, y)) continue;
                int minX = x, maxX = x, minY = y, maxY = y, count = 0;
                bool border = false;
                seen[y * w + x] = true;
                stack.Push(new Vector2Int(x, y));
                while (stack.Count > 0)
                {
                    var p = stack.Pop();
                    count++;
                    if (p.x == 0 || p.y == 0 || p.x == w - 1 || p.y == h - 1) border = true;
                    minX = Mathf.Min(minX, p.x); maxX = Mathf.Max(maxX, p.x);
                    minY = Mathf.Min(minY, p.y); maxY = Mathf.Max(maxY, p.y);
                    foreach (var d in new[] { Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down })
                    {
                        var n = p + d;
                        if (n.x < 0 || n.y < 0 || n.x >= w || n.y >= h || seen[n.y * w + n.x] || !Clear(n.x, n.y)) continue;
                        seen[n.y * w + n.x] = true;
                        stack.Push(n);
                    }
                }
                if (!border && count >= 500) holes.Add(new RectInt(minX, minY, maxX - minX + 1, maxY - minY + 1));
            }
            holes.Sort((a, b) => a.x.CompareTo(b.x));
            return holes;
        }
    }
}
