using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ranch.Editeur
{
    // Les maisons des habitants OUVERTES (2026-11-16, Benjamin : « je ne t'ai jamais dit qu'ils doivent disparaître, ils doivent vraiment
    // faire des actions » ; choix : ouvrir leurs maisons). Les maisons du quartier étaient des blocs pleins (« Murs » 9 × 3 × 8 m) : pour
    // la maison de chaque habitant, seulement elle :
    //  - le modèle est détaché de son prefab (les autres maisons du quartier ne changent pas) ;
    //  - le bloc plein devient des murs de 20 cm, avec l'ouverture de la porte (1,20 × 2,50 m) et deux fenêtres OUVERTES (on voit dedans),
    //    un plancher (dessus à 20 cm) et un plafond ;
    //  - une vraie PORTE (prefab Objets/Porte) : le PNJ l'ouvre de la main en passant, le joueur avec [E] ;
    //  - des meubles provisoires en blocs : un lit, une table, un fauteuil, et leur place (où le PNJ se tient, tourné vers le meuble) ;
    //  - son lieu « Chez lui » : Dormir au lit, Manger à table, Se reposer au fauteuil ; plus rien de caché.
    // « Ranch > PNJ > Ouvrir les maisons des habitants » (CartePrincipale, hors Play ; copie de la scène d'avant ; une maison déjà ouverte
    // n'est pas refaite, son lieu est seulement remis à jour). Appelé aussi par la pose des habitants.
    public static partial class ConstructeurScene
    {
        const string SauvegardeMaisons = "Sauvegardes/CartePrincipale-avant-maisons-ouvertes.unity";

        // Dans le repère de la maison (celui du lot) : murs de x −6,5 à 2,5, z −4 à 4, hauteur 3 ; façade en z 4.
        const float MaisonXMin = -6.5f, MaisonXMax = 2.5f, MaisonZMin = -4f, MaisonZMax = 4f, MaisonHaut = 3f;
        const float MurMaison = 0.2f, SolMaison = 0.2f, XPorteMaison = -2f, LargeurPorteMaison = 1.2f, HauteurPorteMaison = 2.5f;
        static readonly (float x, float largeur)[] FenetresMaison = { (-5f, 1.3f), (1f, 1.3f) };
        const float BasFenetre = 1f, HautFenetre = 2.2f;

        [OutilRanch("Ranch/PNJ/Ouvrir les maisons des habitants")]
        public static void OuvrirMaisonsHabitants()
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogError("PNJ : sortir du mode Play d'abord."); return; }
            if (scene.name != "CartePrincipale") { Debug.LogError("PNJ : ouvrir la scène CartePrincipale d'abord."); return; }
            if (!string.IsNullOrEmpty(scene.path) && File.Exists(scene.path) && !File.Exists(SauvegardeMaisons))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(SauvegardeMaisons));
                File.Copy(scene.path, SauvegardeMaisons);
            }
            int ouvertes = 0, lieux = 0;
            foreach (var cerveau in Object.FindObjectsByType<CerveauPnj>(FindObjectsInactive.Include, FindObjectsSortMode.InstanceID))
            {
                var maison = cerveau.Maison;
                if (!maison) { Debug.LogWarning($"PNJ : {cerveau.name} n'a pas de maison.", cerveau); continue; }
                var lot = LotLePlusProche(maison.transform.position);
                if (!lot) continue;
                if (OuvrirMaison(lot, maison, out bool faite)) lieux++;
                if (faite) ouvertes++;
            }
            EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log($"PNJ : {ouvertes} maison(s) ouverte(s), {lieux} lieu(x) « Chez lui » remis à jour (lit, table, fauteuil). "
                      + $"Copie de la scène d'avant : {SauvegardeMaisons}. Enregistrer la scène (Ctrl+S).");
        }

        static Transform LotLePlusProche(Vector3 p)
        {
            Transform meilleur = null;
            float d = float.MaxValue;
            foreach (var lot in QuartierResidentiel.Lots())
            {
                float e = (lot.position - p).sqrMagnitude;
                if (e < d) { d = e; meilleur = lot; }
            }
            return d < 20f * 20f ? meilleur : null;
        }

        // La maison du lot, ouverte et meublée ; son lieu réglé sur ses meubles. Faux : pas de maison trouvée.
        public static bool OuvrirMaison(Transform lot, LieuActif lieu, out bool faite)
        {
            faite = false;
            Transform maison = null;
            foreach (Transform enfant in lot)
                if (enfant.Find("Porche") && (enfant.Find("Murs") || enfant.Find("Interieur"))) { maison = enfant; break; }
            if (!maison) { Debug.LogWarning($"PNJ : pas de maison trouvée dans {lot.name} ({lot.position}).", lot); return false; }

            var interieur = maison.Find("Interieur");
            if (!interieur)
            {
                // (2026-11-17) tout passe par Undo : Ctrl+Z défait aussi l'ouverture de la maison
                var racinePrefab = PrefabUtility.GetOutermostPrefabInstanceRoot(maison.gameObject);
                if (racinePrefab) PrefabUtility.UnpackPrefabInstance(racinePrefab, PrefabUnpackMode.Completely, InteractionMode.UserAction);
                interieur = Amenager(maison);
                Undo.RegisterCreatedObjectUndo(interieur.gameObject, "Intérieur de la maison");
                faite = true;
            }

            // le passage d'entrée (2026-11-16 : le chemin A* prenait le porche de 30 cm pour un mur) : pied du porche, seuil, dedans
            var entree = new List<Transform>();
            foreach (var (nom, local, hauteur) in new[]
                     {
                         ("Entree1_PiedDuPorche", new Vector3(XPorteMaison, 0f, 6.6f), -1f),
                         ("Entree2_Seuil", new Vector3(XPorteMaison, 0.3f, 4.6f), 0.3f),
                         ("Entree3_Dedans", new Vector3(XPorteMaison, SolMaison, 3f), SolMaison),
                     })
            {
                var t = interieur.Find(nom);
                if (!t)
                {
                    t = new GameObject(nom).transform;
                    t.SetParent(interieur, false);
                    t.localPosition = local;
                    if (hauteur < 0f) t.position = QuartierResidentiel.AuSol(t.position, maison.position.y);   // le sol du jardin
                    Undo.RegisterCreatedObjectUndo(t.gameObject, "Passage d'entrée");
                }
                entree.Add(t);
            }
            Undo.RecordObject(lieu, "Lieu « Chez lui »");
            Undo.RecordObject(lieu.transform, "Lieu « Chez lui »");
            lieu.DefinirEntree(entree);

            var lit = interieur.Find("PlaceLit");
            var table = interieur.Find("PlaceTable");
            var fauteuil = interieur.Find("PlaceFauteuil");
            lieu.transform.SetPositionAndRotation(QuartierResidentiel.DevantPorte(lot), Quaternion.LookRotation(-lot.forward));
            lieu.Configurer("Chez lui", true, new List<Transform> { lit, table, fauteuil },
                new OffreAction
                {
                    nom = "Dormir", repos = 14f, duree = new Vector2(360f, 540f), place = lit,
                    creneaux = new[] { new Vector2(21.5f, 6f) }, bonusCreneau = 2f, horsCreneau = 0.15f,
                },
                new OffreAction
                {
                    nom = "Manger chez lui", faim = 70f, duree = new Vector2(20f, 40f), place = table,
                    creneaux = new[] { new Vector2(7f, 9f), new Vector2(12f, 14f), new Vector2(19f, 21f) }, bonusCreneau = 1f,
                },
                new OffreAction { nom = "Se reposer chez lui", repos = 10f, duree = new Vector2(30f, 60f), place = fauteuil });
            EditorUtility.SetDirty(lieu);
            return true;
        }

        static Transform Amenager(Transform maison)
        {
            var murs = maison.Find("Murs");
            var materiauMur = murs ? murs.GetComponent<Renderer>().sharedMaterial : MatBlanc;
            // le bloc plein, la fausse porte, les vitres et cadres plaqués sur le mur s'en vont
            var aRetirer = new List<GameObject>();
            foreach (Transform t in maison)
                if (t.name == "Murs" || t.name == "Porte" || t.name == "Fenetre" || t.name == "Encadrement") aRetirer.Add(t.gameObject);
            foreach (var g in aRetirer) Undo.DestroyObjectImmediate(g);

            var interieur = new GameObject("Interieur").transform;
            interieur.SetParent(maison, false);
            float e = MurMaison, cx = (MaisonXMin + MaisonXMax) / 2f, cz = (MaisonZMin + MaisonZMax) / 2f;
            float largeur = MaisonXMax - MaisonXMin, profondeur = MaisonZMax - MaisonZMin, h = MaisonHaut;

            // murs : fond, côtés, façade découpée (porte, fenêtres)
            Bloc(PrimitiveType.Cube, "MurFond", interieur, new Vector3(cx, h / 2f, MaisonZMin + e / 2f), new Vector3(largeur, h, e), materiauMur);
            Bloc(PrimitiveType.Cube, "MurCote", interieur, new Vector3(MaisonXMin + e / 2f, h / 2f, cz), new Vector3(e, h, profondeur), materiauMur);
            Bloc(PrimitiveType.Cube, "MurCote", interieur, new Vector3(MaisonXMax - e / 2f, h / 2f, cz), new Vector3(e, h, profondeur), materiauMur);
            var trous = new List<(float x0, float x1, float y0, float y1)>
            {
                (XPorteMaison - LargeurPorteMaison / 2f, XPorteMaison + LargeurPorteMaison / 2f, 0f, SolMaison + HauteurPorteMaison),
            };
            foreach (var (x, l) in FenetresMaison) trous.Add((x - l / 2f, x + l / 2f, BasFenetre, HautFenetre));
            var coupes = new List<float> { MaisonXMin, MaisonXMax };
            foreach (var t in trous) { coupes.Add(t.x0); coupes.Add(t.x1); }
            coupes.Sort();
            float zFacade = MaisonZMax - e / 2f;
            for (int i = 0; i < coupes.Count - 1; i++)
            {
                float x0 = coupes[i], x1 = coupes[i + 1];
                if (x1 - x0 < 0.01f) continue;
                float xm = (x0 + x1) / 2f;
                var trou = trous.Find(t => xm > t.x0 && xm < t.x1);
                if (trou.x1 <= trou.x0)
                {
                    Bloc(PrimitiveType.Cube, "Facade", interieur, new Vector3(xm, h / 2f, zFacade), new Vector3(x1 - x0, h, e), materiauMur);
                    continue;
                }
                if (trou.y0 > 0.01f)
                    Bloc(PrimitiveType.Cube, "FacadeBas", interieur, new Vector3(xm, trou.y0 / 2f, zFacade), new Vector3(x1 - x0, trou.y0, e), materiauMur);
                Bloc(PrimitiveType.Cube, "FacadeHaut", interieur, new Vector3(xm, (trou.y1 + h) / 2f, zFacade), new Vector3(x1 - x0, h - trou.y1, e), materiauMur);
            }
            // cadres blancs des fenêtres (sans vitre : on voit dedans), sans collider
            foreach (var (x, l) in FenetresMaison)
            {
                float yc = (BasFenetre + HautFenetre) / 2f, hf = HautFenetre - BasFenetre, z = MaisonZMax + 0.01f;
                Bloc(PrimitiveType.Cube, "Cadre", interieur, new Vector3(x, BasFenetre - 0.05f, z), new Vector3(l + 0.2f, 0.1f, 0.06f), MatBlanc, false);
                Bloc(PrimitiveType.Cube, "Cadre", interieur, new Vector3(x, HautFenetre + 0.05f, z), new Vector3(l + 0.2f, 0.1f, 0.06f), MatBlanc, false);
                Bloc(PrimitiveType.Cube, "Cadre", interieur, new Vector3(x - l / 2f - 0.05f, yc, z), new Vector3(0.1f, hf, 0.06f), MatBlanc, false);
                Bloc(PrimitiveType.Cube, "Cadre", interieur, new Vector3(x + l / 2f + 0.05f, yc, z), new Vector3(0.1f, hf, 0.06f), MatBlanc, false);
            }

            // plancher (dessus à 20 cm : sous le porche, 30 cm) et plafond
            var plancher = MateriauExistant("PlancherMaison", new Color(0.5f, 0.38f, 0.26f));
            Bloc(PrimitiveType.Cube, "Plancher", interieur, new Vector3(cx, SolMaison / 2f, cz), new Vector3(largeur - 2f * e, SolMaison, profondeur - 2f * e), plancher);
            Bloc(PrimitiveType.Cube, "Plafond", interieur, new Vector3(cx, h - 0.05f, cz), new Vector3(largeur - 2f * e, 0.1f, profondeur - 2f * e), MatBlanc, false);

            // la porte (prefab, jamais écrasé) dans l'ouverture, au ras du plancher
            var prefabPorte = TrouverPrefab("Porte");
            if (prefabPorte)
            {
                var porte = (GameObject)PrefabUtility.InstantiatePrefab(prefabPorte, interieur);
                porte.name = "Porte";
                porte.transform.SetLocalPositionAndRotation(new Vector3(XPorteMaison, SolMaison, zFacade), Quaternion.identity);
            }
            else Debug.LogWarning("PNJ : prefab Porte introuvable (« Ranch > Construire la porte (prefab) ») : ouverture sans porte.");

            // les meubles (provisoires) et la place de chaque action, sur le plancher
            var bois = MateriauExistant("BoisMeuble", new Color(0.42f, 0.28f, 0.17f));
            var drap = MateriauExistant("DrapLit", new Color(0.88f, 0.86f, 0.8f));
            var tissu = MateriauExistant("TissuFauteuil", new Color(0.45f, 0.22f, 0.18f));
            float s = SolMaison;
            // le lit, contre le mur du fond, à droite
            Bloc(PrimitiveType.Cube, "Lit", interieur, new Vector3(1.4f, s + 0.175f, -2.7f), new Vector3(1.5f, 0.35f, 2.1f), bois);
            Bloc(PrimitiveType.Cube, "Matelas", interieur, new Vector3(1.4f, s + 0.42f, -2.65f), new Vector3(1.4f, 0.14f, 2f), drap, false);
            Bloc(PrimitiveType.Cube, "TeteDeLit", interieur, new Vector3(1.4f, s + 0.45f, -3.72f), new Vector3(1.5f, 0.9f, 0.08f), bois, false);
            Place(interieur, "PlaceLit", new Vector3(0.2f, s, -2.6f), Vector3.right);
            // la table, à gauche, contre le fond
            Bloc(PrimitiveType.Cube, "Table", interieur, new Vector3(-4.6f, s + 0.375f, -2.4f), new Vector3(1.4f, 0.75f, 0.9f), bois);
            Place(interieur, "PlaceTable", new Vector3(-4.6f, s, -1.35f), Vector3.back);
            // le fauteuil, devant à droite, tourné vers la pièce
            Bloc(PrimitiveType.Cube, "Fauteuil", interieur, new Vector3(1.55f, s + 0.225f, 1.9f), new Vector3(0.9f, 0.45f, 0.9f), tissu);
            Bloc(PrimitiveType.Cube, "DossierFauteuil", interieur, new Vector3(1.95f, s + 0.65f, 1.9f), new Vector3(0.15f, 0.9f, 0.9f), tissu, false);
            Place(interieur, "PlaceFauteuil", new Vector3(0.6f, s, 1.9f), Vector3.left);
            return interieur;
        }

        static void Place(Transform parent, string nom, Vector3 position, Vector3 face)
        {
            var t = new GameObject(nom).transform;
            t.SetParent(parent, false);
            t.SetLocalPositionAndRotation(position, Quaternion.LookRotation(face));
        }
    }
}
