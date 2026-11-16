using UnityEditor;
using UnityEngine;

namespace Ranch.Editeur
{
    // La chaise à bascule (prefab Ferme/ChaiseABascule, créé une fois, jamais écrasé) : menu « Ranch > Créer le prefab
    // de la chaise à bascule ». Aucune scène n'est touchée : on la pose où l'on veut (sous le porche…).
    public static partial class ConstructeurScene
    {
        const string PrefabChaiseABascule = "ChaiseABascule";
        // Rayon des patins (m) : la chaise roule dessus (ChaiseABascule.rayonPatins).
        const float RayonPatins = 1.2f;

        [OutilRanch("Ranch/Créer le prefab de la chaise à bascule")]
        public static void CreerPrefabChaiseABascule()
        {
            bool existait = TrouverPrefab(PrefabChaiseABascule);
            var prefab = PrefabModele(PrefabChaiseABascule, ConstruireModeleChaiseABascule, DossierFerme);
            AssetDatabase.SaveAssets();
            Selection.activeObject = prefab;
            EditorGUIUtility.PingObject(prefab);
            Debug.Log(existait
                ? "Ranch : le prefab ChaiseABascule existe déjà, il n'est pas touché."
                : $"Ranch : prefab ChaiseABascule créé dans {DossierPrefabs}/{DossierFerme} (pose-le dans la scène).");
        }

        // Pivot au sol, l'avant de la chaise vers +Z. Tout ce qui bascule est sous « Bascule » : deux patins en arc de
        // cercle, quatre pieds, l'assise, le dossier penché en arrière (montants, barreaux) et les accoudoirs.
        static Transform ConstruireModeleChaiseABascule()
        {
            var bois = MateriauExistant("BoisChaise", new Color(0.42f, 0.27f, 0.15f));
            var racine = new GameObject(PrefabChaiseABascule);
            var t = racine.transform;
            var bascule = Vide("Bascule", t, Vector3.zero);

            const float Cote = 0.25f, HauteurAssise = 0.44f;
            // Les patins : des segments le long de l'arc, posés sur le sol au milieu.
            const int Segments = 8;
            const float AngleMax = 20f, Epaisseur = 0.03f;
            float pas = 2f * AngleMax / Segments, rayonMilieu = RayonPatins - Epaisseur / 2f;
            float longueur = rayonMilieu * pas * Mathf.Deg2Rad + 0.01f;
            foreach (float x in new[] { -Cote, Cote })
                for (int i = 0; i < Segments; i++)
                {
                    float a = -AngleMax + pas * (i + 0.5f);
                    float r = a * Mathf.Deg2Rad;
                    var segment = Bloc(PrimitiveType.Cube, "Patin", bascule,
                        new Vector3(x, RayonPatins - rayonMilieu * Mathf.Cos(r), rayonMilieu * Mathf.Sin(r)),
                        new Vector3(0.035f, Epaisseur, longueur), bois, false);
                    segment.transform.localRotation = Quaternion.Euler(-a, 0f, 0f);
                }

            // Les pieds, du patin à l'assise.
            foreach (float x in new[] { -Cote, Cote })
                foreach (float z in new[] { -0.2f, 0.2f })
                {
                    float bas = RayonPatins - Mathf.Sqrt(RayonPatins * RayonPatins - z * z) + Epaisseur;
                    float haut = HauteurAssise - 0.02f;
                    Bloc(PrimitiveType.Cube, "Pied", bascule, new Vector3(x, (bas + haut) / 2f, z), new Vector3(0.035f, haut - bas, 0.035f), bois, false);
                }
            Bloc(PrimitiveType.Cube, "Assise", bascule, new Vector3(0f, HauteurAssise, 0f), new Vector3(0.54f, 0.04f, 0.48f), bois, false);

            // Le dossier, penché de 15° en arrière.
            var dossier = Vide("Dossier", bascule, new Vector3(0f, HauteurAssise + 0.02f, -0.22f));
            dossier.localRotation = Quaternion.Euler(-15f, 0f, 0f);
            foreach (float x in new[] { -Cote, Cote })
                Bloc(PrimitiveType.Cube, "Montant", dossier, new Vector3(x, 0.34f, 0f), new Vector3(0.04f, 0.68f, 0.04f), bois, false);
            Bloc(PrimitiveType.Cube, "Traverse", dossier, new Vector3(0f, 0.66f, 0f), new Vector3(0.54f, 0.06f, 0.035f), bois, false);
            Bloc(PrimitiveType.Cube, "Traverse", dossier, new Vector3(0f, 0.08f, 0f), new Vector3(0.54f, 0.04f, 0.03f), bois, false);
            foreach (float x in new[] { -0.15f, -0.05f, 0.05f, 0.15f })
                Bloc(PrimitiveType.Cube, "Barreau", dossier, new Vector3(x, 0.37f, 0f), new Vector3(0.05f, 0.54f, 0.015f), bois, false);

            // Les accoudoirs, sur un petit montant à l'avant.
            foreach (float x in new[] { -Cote - 0.02f, Cote + 0.02f })
            {
                Bloc(PrimitiveType.Cube, "Accoudoir", bascule, new Vector3(x, 0.66f, 0f), new Vector3(0.05f, 0.03f, 0.48f), bois, false);
                Bloc(PrimitiveType.Cube, "Support", bascule, new Vector3(x, 0.55f, 0.2f), new Vector3(0.03f, 0.2f, 0.03f), bois, false);
            }

            // Les yeux du joueur assis, adossé.
            var yeux = Vide("Yeux", bascule, new Vector3(0f, 1.15f, -0.1f));

            // Pour la viser et ne pas la traverser (immobile : elle ne suit pas le balancement).
            var prise = racine.AddComponent<BoxCollider>();
            prise.center = new Vector3(0f, 0.55f, -0.05f);
            prise.size = new Vector3(0.62f, 1.1f, 0.9f);

            var chaise = racine.AddComponent<ChaiseABascule>();
            Lier(chaise, "bascule", bascule);
            Lier(chaise, "yeux", yeux);
            Regler(chaise, "rayonPatins", p => p.floatValue = RayonPatins);
            return t;
        }
    }
}
