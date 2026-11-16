using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Ranch.Editeur
{
    // Les vignettes des pièces (menu de création des personnages, plus tard la boutique de vêtements) : « Ranch > PNJ > Faire les
    // vignettes des pièces ». Chaque pièce du catalogue est photographiée seule, de trois quarts face, sur un fond crème, dans une
    // scène d'aperçu à part (PreviewRenderUtility : la scène ouverte n'est pas touchée). PNG 256 × 256 dans _Sandbox/VieDesPnj/Vignettes,
    // importés en sprites, rangés dans le catalogue (vignettes). Refaites à chaque lancement.
    public static class VignettesPieces
    {
        const string CheminCatalogue = "Assets/_Sandbox/VieDesPnj/CataloguePiecesPnj.asset";
        const string Dossier = "Assets/_Sandbox/VieDesPnj/Vignettes";
        const int Taille = 256;
        // de trois quarts, un peu au-dessus ; le personnage regarde vers +Z dans ses pièces (vérifié sur la première vignette)
        static readonly Vector3 Regard = new Vector3(0.55f, 0.25f, 1f);

        [OutilRanch("Ranch/PNJ/Faire les vignettes des pièces")]
        public static void Faire()
        {
            var catalogue = AssetDatabase.LoadAssetAtPath<CataloguePiecesPnj>(CheminCatalogue);
            if (!catalogue) { Debug.LogError("PNJ : catalogue introuvable."); return; }
            Directory.CreateDirectory(Dossier);
            var pieces = new List<GameObject>();
            foreach (CataloguePiecesPnj.Emplacement e in System.Enum.GetValues(typeof(CataloguePiecesPnj.Emplacement)))
                if (e != CataloguePiecesPnj.Emplacement.Aucun)
                    foreach (var p in catalogue.PiecesDe(e) ?? new GameObject[0])
                        if (p && !pieces.Contains(p)) pieces.Add(p);

            var apercu = new PreviewRenderUtility();
            try
            {
                apercu.camera.fieldOfView = 18f;
                apercu.camera.nearClipPlane = 0.01f;
                apercu.camera.farClipPlane = 50f;
                apercu.camera.clearFlags = CameraClearFlags.SolidColor;
                apercu.camera.backgroundColor = StyleRanch.CremeClair;
                apercu.lights[0].intensity = 1.3f;
                apercu.lights[0].transform.rotation = Quaternion.Euler(35f, 20f, 0f);
                apercu.lights[1].intensity = 0.6f;
                apercu.ambientColor = new Color(0.45f, 0.45f, 0.45f);

                int faites = 0;
                foreach (var piece in pieces)
                {
                    EditorUtility.DisplayProgressBar("Vignettes des pièces", piece.name, (float)faites / pieces.Count);
                    var copie = Object.Instantiate(piece);
                    try
                    {
                        // les chapeaux de cowboy ont leurs couleurs dans les sommets : leur matériau à couleurs de sommets
                        if (catalogue.EstCowboy(piece) && catalogue.materiauCouleurs)
                            foreach (var r in copie.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                            {
                                var mats = r.sharedMaterials;
                                for (int i = 0; i < mats.Length; i++) mats[i] = catalogue.materiauCouleurs;
                                r.sharedMaterials = mats;
                            }
                        apercu.AddSingleGO(copie);
                        if (!Boite(copie, out var boite)) continue;
                        float rayon = boite.extents.magnitude;
                        float distance = rayon / Mathf.Sin(apercu.camera.fieldOfView * 0.5f * Mathf.Deg2Rad) * 1.05f;
                        apercu.camera.transform.position = boite.center + Regard.normalized * distance;
                        apercu.camera.transform.LookAt(boite.center);

                        apercu.BeginStaticPreview(new Rect(0, 0, Taille, Taille));
                        apercu.Render(true);
                        var texture = apercu.EndStaticPreview();
                        string chemin = $"{Dossier}/{piece.name}.png";
                        File.WriteAllBytes(chemin, texture.EncodeToPNG());
                        Object.DestroyImmediate(texture);
                        faites++;
                    }
                    finally
                    {
                        Object.DestroyImmediate(copie);
                    }
                }
                AssetDatabase.Refresh();

                var liste = new List<CataloguePiecesPnj.Vignette>();
                foreach (var piece in pieces)
                {
                    string chemin = $"{Dossier}/{piece.name}.png";
                    // sprite UNIQUE (sans le mode « Single », Unity ne crée aucun sprite : 0 vignette rangée, 2026-11-09)
                    if (AssetImporter.GetAtPath(chemin) is TextureImporter importeur
                        && (importeur.textureType != TextureImporterType.Sprite || importeur.spriteImportMode != SpriteImportMode.Single))
                    {
                        importeur.textureType = TextureImporterType.Sprite;
                        importeur.spriteImportMode = SpriteImportMode.Single;
                        importeur.mipmapEnabled = false;
                        importeur.SaveAndReimport();
                    }
                    var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(chemin);
                    if (sprite) liste.Add(new CataloguePiecesPnj.Vignette { piece = piece, image = sprite });
                }
                catalogue.vignettes = liste.ToArray();
                EditorUtility.SetDirty(catalogue);
                AssetDatabase.SaveAssets();
                Debug.Log($"PNJ : {liste.Count} vignettes faites dans {Dossier}.");
            }
            finally
            {
                EditorUtility.ClearProgressBar();
                apercu.Cleanup();
            }
        }

        // La boîte de la pièce au repos (maillage × transform de chaque rendu).
        static bool Boite(GameObject copie, out Bounds boite)
        {
            boite = default;
            bool premiere = true;
            foreach (var r in copie.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (!r.sharedMesh) continue;
                var b = r.sharedMesh.bounds;
                for (int i = 0; i < 8; i++)
                {
                    var coin = r.transform.TransformPoint(b.center + Vector3.Scale(b.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1)));
                    if (premiere) { boite = new Bounds(coin, Vector3.zero); premiere = false; }
                    else boite.Encapsulate(coin);
                }
            }
            return !premiere;
        }
    }
}
