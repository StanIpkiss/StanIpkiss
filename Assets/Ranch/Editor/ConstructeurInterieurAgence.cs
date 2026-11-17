using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ranch.Editeur
{
    // L'intérieur de l'AGENCE DES FOX (le pavillon vitré près de leur villa, prefab Ville/AgenceFox), TRÈS SIMPLE en attendant les vrais
    // bâtiments (2026-11-13, Benjamin : « un petit intérieur de l'immobilier, un bureau du patron, des murs, très simple »).
    // Prefab Ville/InterieurAgenceFox, aux mesures du pavillon (22 × 16 m, 4,2 m de haut, porte à 3 m à gauche du milieu) ; repère : origine
    // = milieu de la façade au sol, +Z vers le parking, la pièce vers −Z.
    //   façade : vitres (avec collider) de part et d'autre d'une ouverture de 2,6 m ; jambages et bandeaux de béton blanc ;
    //   accueil (z 0 → −10) : comptoir de la secrétaire (point « PosteSecretaire ») ; cloison à z −10, porte du bureau à x 4 ;
    //   bureau du patron (z −10 → −16) : son bureau, sa place derrière (« PlacePatron ») ; BureauPatron (chemin, pièce).
    // « Ranch > Migrations > Agence des Fox : intérieur et bureau du patron (carte ouverte) » :
    //   1. retire l'intérieur posé par erreur dans FOX REALTY (Main Street) ;
    //   2. fait le prefab InterieurAgenceFox s'il manque ; s'il est l'ancien (sans « Vitre gauche ») : REFUS, rien n'est fait (2026-11-17) ;
    //   3. dans le prefab AgenceFox (copie avant dans Sauvegardes/Avant-agence-fox_<date>/) : le bloc plein « Pavillon », la vitre
    //      « Facade » et le panneau noir « Porte » sont remplacés par l'intérieur. Relançable (ce qui est fait reste).
    public static partial class ConstructeurScene
    {
        const string NomInterieurAgence = "InterieurAgenceFox";
        // le pavillon dans le repère du prefab AgenceFox : centre x −3, façade z −4, 22 × 16 m, 4,2 m de haut
        static readonly Vector3 PlaceInterieurDansAgence = new Vector3(-3f, 0f, -4f);
        const float LargeurPavillon = 22f, ProfondeurPavillon = 16f, HauteurPavillon = 4.2f, XEntreeAgence = -3f, LargeurEntreeAgence = 2.6f,
            ZCloisonAgence = -10f, XBureauPatron = 4f;

        [OutilRanch("Ranch/Migrations/Agence des Fox : intérieur et bureau du patron (carte ouverte)")]
        public static void PoserInterieurAgenceFox()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogError("Ranch : sortir du mode Play d'abord."); return; }
            var bilan = new System.Text.StringBuilder();

            // Un ancien prefab InterieurAgenceFox (sans « Vitre gauche ») n'est plus supprimé pour être refait (2026-11-17) : il a pu être
            // retouché à la main. On s'arrête AVANT toute modification et Benjamin décide (le mettre de côté lui-même, puis relancer).
            var interieur = TrouverPrefab(NomInterieurAgence);
            if (interieur && !interieur.transform.Find("Vitre gauche"))
            {
                string cheminInterieur = AssetDatabase.GetAssetPath(interieur);
                string refus = $"Le prefab {cheminInterieur} est l'ancien (sans « Vitre gauche ») : il n'est plus supprimé automatiquement " +
                               "(il a pu être retouché). Pour le refaire : déplace-le hors du projet (ou supprime-le), puis relance cet outil. Rien n'a été fait.";
                Debug.LogWarning("Ranch : " + refus);
                if (!Application.isBatchMode) EditorUtility.DisplayDialog("Intérieur de l'agence", refus, "OK");
                return;
            }

            // 1. l'intérieur posé par erreur en ville
            var enVille = GameObject.Find("FOX REALTY");
            var errone = enVille ? enVille.transform.Find(NomInterieurAgence) : null;
            if (errone)
            {
                Undo.DestroyObjectImmediate(errone.gameObject);
                EditorSceneManager.MarkSceneDirty(enVille.scene);
                bilan.Append("intérieur retiré de FOX REALTY (Main Street) ; ");
            }

            // 2. le prefab de l'intérieur, fait s'il manque (jamais écrasé : voir plus haut)
            if (!interieur)
            {
                interieur = PrefabModele(NomInterieurAgence, ConstruireInterieurAgence, DossierVille);
                bilan.Append("prefab InterieurAgenceFox fait ; ");
            }

            // 3. le pavillon de l'agence creusé
            var agence = TrouverPrefab("AgenceFox");
            if (!agence) { Debug.LogError("Ranch : prefab AgenceFox introuvable (Prefabs/Ville)."); return; }
            string chemin = AssetDatabase.GetAssetPath(agence);
            var contenu = PrefabUtility.LoadPrefabContents(chemin);
            try
            {
                if (contenu.transform.Find(NomInterieurAgence)) bilan.Append("l'agence a déjà son intérieur.");
                else
                {
                    // copie datée à chaque passage (avant : une seule copie, jamais refaite)
                    string copie = SauvegardeAvant.Faire("agence-fox", chemin);
                    if (copie == null)
                    {
                        Debug.LogError($"Ranch : copie de sécurité de {chemin} impossible : l'agence n'est pas touchée.");
                        return;
                    }
                    foreach (string nom in new[] { "Pavillon", "Facade", "Porte" })
                    {
                        var ancien = contenu.transform.Find(nom);
                        if (ancien) Object.DestroyImmediate(ancien.gameObject);
                    }
                    var piece = (GameObject)PrefabUtility.InstantiatePrefab(interieur, contenu.transform);
                    piece.transform.SetLocalPositionAndRotation(PlaceInterieurDansAgence, Quaternion.identity);
                    PrefabUtility.SaveAsPrefabAsset(contenu, chemin);
                    bilan.Append($"pavillon de l'agence creusé, intérieur posé (copie d'avant : {copie}).");
                }
            }
            finally { PrefabUtility.UnloadPrefabContents(contenu); }
            Debug.Log("Ranch : agence des Fox : " + bilan + " Mets la SecretaireFox sur « PosteSecretaire » et le PatronFox sur « PlacePatron », puis Ctrl+S.");
        }

        static Transform ConstruireInterieurAgence()
        {
            var t = new GameObject(NomInterieurAgence).transform;
            var sol = MateriauExistant("SolAgence", new Color(0.62f, 0.5f, 0.36f));
            var blanc = MateriauExistant("BetonClair", new Color(0.85f, 0.85f, 0.83f));
            var bois = MateriauExistant("BoisBureauAgence", new Color(0.32f, 0.2f, 0.12f));
            var orange = MateriauExistant("OrangeFox", new Color(0.85f, 0.45f, 0.12f));
            float l = LargeurPavillon, p = ProfondeurPavillon, h = HauteurPavillon, e = 0.2f;
            float porteG = XEntreeAgence - LargeurEntreeAgence / 2f, porteD = XEntreeAgence + LargeurEntreeAgence / 2f;

            Bloc(PrimitiveType.Cube, "Sol", t, new Vector3(0f, 0.05f, -p / 2f), new Vector3(l, 0.1f, p), sol);
            Bloc(PrimitiveType.Cube, "Mur gauche", t, new Vector3(-l / 2f + e / 2f, h / 2f, -p / 2f), new Vector3(e, h, p), blanc);
            Bloc(PrimitiveType.Cube, "Mur droit", t, new Vector3(l / 2f - e / 2f, h / 2f, -p / 2f), new Vector3(e, h, p), blanc);
            Bloc(PrimitiveType.Cube, "Mur du fond", t, new Vector3(0f, h / 2f, -p + e / 2f), new Vector3(l, h, e), blanc);

            // la façade : des vitres (on ne passe pas au travers) de part et d'autre de l'entrée, jambages et bandeaux de béton
            float bas = 0.3f, haut = 3.7f, bordVitre = 10f;
            Bloc(PrimitiveType.Cube, "Vitre gauche", t, new Vector3((-bordVitre + porteG) / 2f, (bas + haut) / 2f, -e / 2f), new Vector3(porteG + bordVitre, haut - bas, 0.04f), MatVitre);
            Bloc(PrimitiveType.Cube, "Vitre droite", t, new Vector3((porteD + bordVitre) / 2f, (bas + haut) / 2f, -e / 2f), new Vector3(bordVitre - porteD, haut - bas, 0.04f), MatVitre);
            Bloc(PrimitiveType.Cube, "Imposte", t, new Vector3(XEntreeAgence, (2.7f + haut) / 2f, -e / 2f), new Vector3(LargeurEntreeAgence, haut - 2.7f, 0.04f), MatVitre);
            Bloc(PrimitiveType.Cube, "Jambage gauche", t, new Vector3(-l / 2f + (l / 2f - bordVitre) / 2f, h / 2f, -e / 2f), new Vector3(l / 2f - bordVitre, h, e), blanc);
            Bloc(PrimitiveType.Cube, "Jambage droit", t, new Vector3(l / 2f - (l / 2f - bordVitre) / 2f, h / 2f, -e / 2f), new Vector3(l / 2f - bordVitre, h, e), blanc);
            Bloc(PrimitiveType.Cube, "Bandeau haut", t, new Vector3(0f, (haut + h) / 2f, -e / 2f), new Vector3(l, h - haut, e), blanc);
            Bloc(PrimitiveType.Cube, "Allège gauche", t, new Vector3((-bordVitre + porteG) / 2f, bas / 2f, -e / 2f), new Vector3(porteG + bordVitre, bas, e), blanc);
            Bloc(PrimitiveType.Cube, "Allège droite", t, new Vector3((porteD + bordVitre) / 2f, bas / 2f, -e / 2f), new Vector3(bordVitre - porteD, bas, e), blanc);

            // la cloison du bureau (jusqu'au plafond), sa porte de 1,2 m à x = 4
            float xb = XBureauPatron, zc = ZCloisonAgence;
            Bloc(PrimitiveType.Cube, "Cloison (gauche)", t, new Vector3((-l / 2f + xb - 0.6f) / 2f, h / 2f, zc), new Vector3(xb - 0.6f + l / 2f, h, e), blanc);
            Bloc(PrimitiveType.Cube, "Cloison (droite)", t, new Vector3((xb + 0.6f + l / 2f) / 2f, h / 2f, zc), new Vector3(l / 2f - xb - 0.6f, h, e), blanc);
            Bloc(PrimitiveType.Cube, "Linteau", t, new Vector3(xb, (2.5f + h) / 2f, zc), new Vector3(1.2f, h - 2.5f, e), blanc);

            // l'accueil : le comptoir de la secrétaire, face à l'entrée, une bande orange (la couleur des Fox)
            Bloc(PrimitiveType.Cube, "Comptoir", t, new Vector3(-7f, 0.6f, -4.5f), new Vector3(3f, 1f, 0.7f), bois);
            Bloc(PrimitiveType.Cube, "Bande du comptoir", t, new Vector3(-7f, 0.85f, -4.14f), new Vector3(3f, 0.12f, 0.02f), orange, false);
            // le bureau du patron
            Bloc(PrimitiveType.Cube, "Bureau du patron", t, new Vector3(2f, 0.475f, -13.2f), new Vector3(2.4f, 0.75f, 1.1f), bois);

            var poste = new GameObject("PosteSecretaire").transform;
            poste.SetParent(t, false);
            poste.localPosition = new Vector3(-7f, 0.1f, -5.3f);
            var place = new GameObject("PlacePatron").transform;
            place.SetParent(t, false);
            place.localPosition = new Vector3(2f, 0.1f, -14.4f);

            // le chemin de la secrétaire : de son poste, par la porte du bureau, jusque dans le bureau (à côté de la porte)
            var chemin = new GameObject("Chemin vers le bureau").transform;
            chemin.SetParent(t, false);
            var points = new[] { new Vector3(-4f, 0.1f, -6.2f), new Vector3(xb, 0.1f, -8.8f), new Vector3(xb, 0.1f, -11.2f), new Vector3(xb + 2f, 0.1f, -12.4f) };
            var etapes = new Transform[points.Length];
            for (int i = 0; i < points.Length; i++)
            {
                etapes[i] = new GameObject($"Point {i + 1}").transform;
                etapes[i].SetParent(chemin, false);
                etapes[i].localPosition = points[i];
            }

            var bureau = t.gameObject.AddComponent<BureauPatron>();
            var so = new SerializedObject(bureau);
            var tableau = so.FindProperty("chemin");
            tableau.arraySize = etapes.Length;
            for (int i = 0; i < etapes.Length; i++) tableau.GetArrayElementAtIndex(i).objectReferenceValue = etapes[i];
            so.FindProperty("centreBureau").vector3Value = new Vector3(0f, 1.3f, (zc - p) / 2f);
            so.FindProperty("tailleBureau").vector3Value = new Vector3(l - 0.4f, 2.4f, p + zc - 0.4f);
            so.ApplyModifiedPropertiesWithoutUndo();
            return t;
        }
    }
}
