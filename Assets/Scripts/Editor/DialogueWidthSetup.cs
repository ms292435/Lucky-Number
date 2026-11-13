using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace LuckyNumber.EditorTools
{
    /// <summary>
    /// Menu « Lucky Number > Boîte de dialogue à la largeur de la scène » : la boîte de dialogue suit en direct
    /// la largeur de la scène principale (MainScene), comme elle s'étire avec la fenêtre. Le texte (Line) s'étire
    /// avec la boîte en gardant ses marges actuelles à gauche et à droite ; l'étiquette, la pointe et les boutons
    /// restent accrochés à leurs bords. Garde la hauteur de la boîte. Peut être relancé sans risque.
    /// </summary>
    public static class DialogueWidthSetup
    {
        [MenuItem("Lucky Number/Boîte de dialogue à la largeur de la scène", false, 19)]
        static void Setup()
        {
            var ui = Object.FindAnyObjectByType<GameUI>(FindObjectsInactive.Include);
            var box = ui != null ? ui.transform.Find("DialogueBox") as RectTransform : null;
            var main = ui != null ? ui.transform.Find("MainScene") as RectTransform : null;
            if (box == null || main == null)
            {
                EditorUtility.DisplayDialog("Lucky Number", "DialogueBox ou MainScene introuvable sous l'objet UI.", "OK");
                return;
            }
            Undo.RegisterFullObjectHierarchyUndo(box.gameObject, "Boîte de dialogue à la largeur de la scène");

            // Marges actuelles du texte, mesurées avant de changer la boîte.
            var line = box.Find("Line") as RectTransform;
            float boxWidth = box.rect.width, left = 0f, right = 0f, top = 0f, height = 0f;
            if (line != null)
            {
                Vector3[] c = new Vector3[4];
                line.GetWorldCorners(c);
                Vector2 bl = box.InverseTransformPoint(c[0]), tr = box.InverseTransformPoint(c[2]);
                left = bl.x - box.rect.xMin;
                right = box.rect.xMax - tr.x;
                top = box.rect.yMax - tr.y;
                height = tr.y - bl.y;
            }

            // Boîte : collée en bas, hauteur conservée, largeur copiée en direct sur MainScene.
            float boxHeight = box.rect.height;
            box.anchorMin = new Vector2(main.anchorMin.x, 0f);
            box.anchorMax = new Vector2(main.anchorMax.x, 0f);
            box.pivot = new Vector2(0.5f, 0f);
            box.offsetMin = new Vector2(main.offsetMin.x, 0f);
            box.offsetMax = new Vector2(main.offsetMax.x, boxHeight);
            var match = box.GetComponent<MatchWidthOf>() ?? Undo.AddComponent<MatchWidthOf>(box.gameObject);
            match.target = main;
            EditorUtility.SetDirty(match);

            // Texte : étiré sur la largeur de la boîte, mêmes marges qu'avant.
            if (line != null)
            {
                line.anchorMin = new Vector2(0f, 1f);
                line.anchorMax = new Vector2(1f, 1f);
                line.pivot = new Vector2(0f, 1f);
                line.offsetMin = new Vector2(Mathf.Round(left), -Mathf.Round(top + height));
                line.offsetMax = new Vector2(-Mathf.Round(right), -Mathf.Round(top));
            }

            EditorSceneManager.MarkSceneDirty(box.gameObject.scene);
            Selection.activeGameObject = box.gameObject;
            Debug.Log($"[Lucky Number] Boîte de dialogue à la largeur de la scène (texte : marges {left:0} / {right:0} px, l'ancienne boîte faisait {boxWidth:0} px). Pense à sauvegarder la scène.");
        }
    }
}
