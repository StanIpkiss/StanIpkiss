using System.IO;
using UnityEditor;
using UnityEngine;

namespace Ranch.Editeur
{
    // Les commerces de Beckwood qu'on peut voir dedans et où l'on entre (2026-11-09, demande de Benjamin : « améliorer la maquette, très
    // simple » ; il ajoutera les vrais bâtiments plus tard). Au rez-de-chaussée : une vraie ouverture de porte (1,40 × 2,50 m) à la place
    // du panneau de porte, et une pièce vide (sol, murs, comptoir). Les étages restent pleins. Pour les PNJ (Docs/Pnj.md) : des repères
    // vides dans la pièce, « PorteDehors » (sur le trottoir), « PorteDedans », « PlaceCommercant » (derrière le comptoir, tourné vers la porte).
    // Migration « Ranch > Migrations > Commerces : porte et pièce au rez-de-chaussée » : modifie les prefabs Prefabs/Ville/Commerce*
    // (sauf la station de lavage), copie de chaque prefab avant dans Sauvegardes/Commerces-avant-porte/ ; relançable (un prefab déjà
    // aménagé n'est pas touché). Le générateur (ConstruireModeleCommerce) fait la même chose pour un nouveau prefab.
    public static partial class ConstructeurScene
    {
        public const float LargeurPorteCommerce = 1.4f;   // 1,40 m : le calcul de chemin des PNJ (grille 0,5 m, corps 0,35 m) y passe
        const float HauteurPorteCommerce = 2.5f, HauteurPieceCommerce = 3.8f, EpaisseurMurCommerce = 0.2f;
        const string DossierSauvegardeCommerces = "Sauvegardes/Commerces-avant-porte";

        [MenuItem("Ranch/Migrations/Commerces : porte et pièce au rez-de-chaussée")]
        public static void MigrerCommercesOuverts()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogError("Commerces : sortir du mode Play d'abord."); return; }
            Directory.CreateDirectory(DossierSauvegardeCommerces);
            int amenages = 0, deja = 0, sautes = 0;
            foreach (var guid in AssetDatabase.FindAssets("Commerce t:Prefab", new[] { $"{DossierRanch}/Prefabs/{DossierVille}" }))
            {
                string chemin = AssetDatabase.GUIDToAssetPath(guid);
                if (!Path.GetFileName(chemin).StartsWith("Commerce")) continue;
                var contenu = PrefabUtility.LoadPrefabContents(chemin);
                try
                {
                    if (contenu.transform.Find("PieceRdc")) { deja++; continue; }
                    if (!contenu.transform.Find("Porte")) { sautes++; continue; }   // la station de lavage : pas de porte
                    string copie = Path.Combine(DossierSauvegardeCommerces, Path.GetFileName(chemin));
                    if (!File.Exists(copie)) File.Copy(chemin, copie);
                    if (AmenagerRezDeChaussee(contenu.transform))
                    {
                        PrefabUtility.SaveAsPrefabAsset(contenu, chemin);
                        amenages++;
                    }
                    else sautes++;
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(contenu);
                }
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"Commerces : {amenages} aménagés (porte + pièce), {deja} déjà faits, {sautes} sans porte. Copies d'avant : {DossierSauvegardeCommerces}/ " +
                      "(pour revenir en arrière : recopier ces fichiers dans Assets/Ranch/Prefabs/Ville/).");
        }

        // Le rez-de-chaussée d'un commerce (racine du prefab, façade vers +Z) : le bloc « Murs » ne garde que les étages, une pièce creuse
        // le remplace en bas, le panneau de porte devient une ouverture, le socle s'arrête de part et d'autre. Faux si ce n'est pas un commerce.
        static bool AmenagerRezDeChaussee(Transform racine)
        {
            var murs = racine.Find("Murs");
            var porte = racine.Find("Porte");
            if (!murs || !porte || racine.Find("PieceRdc")) return false;
            var materiauMur = murs.GetComponent<Renderer>().sharedMaterial;
            float largeur = murs.localScale.x, hauteur = murs.localScale.y, profondeur = murs.localScale.z;
            float avant = profondeur / 2f, xPorte = porte.localPosition.x, e = EpaisseurMurCommerce, h0 = HauteurPieceCommerce;
            float demiPorte = LargeurPorteCommerce / 2f;

            // les étages : le bloc plein ne commence qu'au plafond de la pièce
            murs.localPosition = new Vector3(0f, (h0 + hauteur) / 2f, 0f);
            murs.localScale = new Vector3(largeur, hauteur - h0, profondeur);

            var piece = new GameObject("PieceRdc").transform;
            piece.SetParent(racine, false);
            var sol = MateriauExistant("SolCommerce", new Color(0.42f, 0.33f, 0.24f));
            var comptoir = MateriauExistant("ComptoirCommerce", new Color(0.36f, 0.24f, 0.15f));
            Bloc(PrimitiveType.Cube, "MurFond", piece, new Vector3(0f, h0 / 2f, -avant + e / 2f), new Vector3(largeur, h0, e), materiauMur);
            foreach (float cote in new[] { -1f, 1f })
                Bloc(PrimitiveType.Cube, "MurCote", piece, new Vector3(cote * (largeur / 2f - e / 2f), h0 / 2f, 0f), new Vector3(e, h0, profondeur), materiauMur);
            float gauche = xPorte - demiPorte, droite = xPorte + demiPorte;
            Bloc(PrimitiveType.Cube, "FacadeGauche", piece, new Vector3((-largeur / 2f + gauche) / 2f, h0 / 2f, avant - e / 2f), new Vector3(gauche + largeur / 2f, h0, e), materiauMur);
            Bloc(PrimitiveType.Cube, "FacadeDroite", piece, new Vector3((droite + largeur / 2f) / 2f, h0 / 2f, avant - e / 2f), new Vector3(largeur / 2f - droite, h0, e), materiauMur);
            Bloc(PrimitiveType.Cube, "DessusPorte", piece, new Vector3(xPorte, (HauteurPorteCommerce + h0) / 2f, avant - e / 2f), new Vector3(LargeurPorteCommerce, h0 - HauteurPorteCommerce, e), materiauMur);
            Bloc(PrimitiveType.Cube, "Sol", piece, new Vector3(0f, 0.05f, 0f), new Vector3(largeur - 2f * e, 0.1f, profondeur - 2f * e), sol);
            // le comptoir, face à la porte, à 3,5 m du fond : le commerçant se tient entre lui et le mur du fond
            float largeurComptoir = Mathf.Min(largeur - 2f, 4f);
            Bloc(PrimitiveType.Cube, "Comptoir", piece, new Vector3(xPorte, 0.5f, -avant + 3.5f), new Vector3(largeurComptoir, 1f, 0.7f), comptoir);

            // repères pour les PNJ
            Repere(piece, "PorteDehors", new Vector3(xPorte, 0f, avant + 1.2f), Vector3.back);
            // dans la pièce, les pieds sur le sol (dessus du plancher à 0,1 m)
            Repere(piece, "PorteDedans", new Vector3(xPorte, 0.1f, avant - 1.2f), Vector3.forward);   // tourné vers la porte (il ouvre, il ferme)
            Repere(piece, "PlaceCommercant", new Vector3(xPorte, 0.1f, -avant + 2.4f), Vector3.forward);

            // le panneau de porte devient une ouverture ; le socle (bande basse de la façade) s'arrête de part et d'autre
            Object.DestroyImmediate(porte.gameObject);
            var socle = racine.Find("Socle");
            if (socle)
            {
                var m = socle.GetComponent<Renderer>().sharedMaterial;
                Vector3 p = socle.localPosition, s = socle.localScale;
                Bloc(PrimitiveType.Cube, "Socle", racine, new Vector3((-largeur / 2f + gauche) / 2f, p.y, p.z), new Vector3(gauche + largeur / 2f, s.y, s.z), m, false);
                Bloc(PrimitiveType.Cube, "Socle", racine, new Vector3((droite + largeur / 2f) / 2f, p.y, p.z), new Vector3(largeur / 2f - droite, s.y, s.z), m, false);
                Object.DestroyImmediate(socle.gameObject);
            }
            return true;
        }

        static void Repere(Transform parent, string nom, Vector3 position, Vector3 regard)
        {
            var t = new GameObject(nom).transform;
            t.SetParent(parent, false);
            t.SetLocalPositionAndRotation(position, Quaternion.LookRotation(regard));
        }
    }
}
