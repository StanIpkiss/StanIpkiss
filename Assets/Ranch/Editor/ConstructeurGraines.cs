using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Ranch.Editeur
{
    // Les graines des poules : la fiche Nourritures/Graines, les sacs (prefabs Objets/SacGraines5kg, 10kg, 20kg,
    // vendus au magasin d'alimentation, listés dans les réglages) et la mangeoire (prefab Poulailler/Mangeoire,
    // posée dans chaque poulailler). Tout est créé une fois, jamais écrasé.
    // Pour les poulaillers et réglages d'avant les graines : Migrations/AjoutGraines.
    public static partial class ConstructeurScene
    {
        const string PrefabMangeoire = "Mangeoire";

        // Les sacs : nom du prefab, type, kg, prix, dimensions (largeur, hauteur, épaisseur).
        static readonly (string nom, TypeObjet type, float kg, int prix, Vector3 taille)[] Sacs =
        {
            ("SacGraines5kg", TypeObjet.SacGraines5, 5f, 20, new Vector3(0.24f, 0.32f, 0.12f)),
            ("SacGraines10kg", TypeObjet.SacGraines10, 10f, 30, new Vector3(0.28f, 0.4f, 0.15f)),
            ("SacGraines20kg", TypeObjet.SacGraines20, 20f, 40, new Vector3(0.34f, 0.5f, 0.18f)),
        };

        // Les graines, comptées en kg. Valeurs de départ (à régler sur la fiche) : un repas d'une poule adulte
        // (sa jauge de 0 à 100) prend environ 170 g, un sac de 5 kg nourrit donc une poule une trentaine de repas ;
        // 1 kg mangé fait prendre environ 1,5 kg à un poussin (avec la vitesse de prise de poids de la poule).
        static Nourriture FicheGraines()
        {
            CreerDossier(DossierRanch, "Nourritures");
            return FicheNourriture("Graines", TypeNourriture.Graines, QualiteNourriture.Moyenne,
                valeur: 15f, gain: 30f, EffetSante.Neutre, sante: 0f, prix: 0f, conservation: 3000f, encombrement: 1f);
        }

        // Les sacs de graines (créés s'ils n'existent pas), dans l'ordre des tailles.
        static SacGraines[] PrefabsSacs(Nourriture graines)
        {
            var sacs = new SacGraines[Sacs.Length];
            for (int i = 0; i < Sacs.Length; i++)
            {
                var (nom, type, kg, prix, taille) = Sacs[i];
                sacs[i] = PrefabModele(nom, () => ConstruireModeleSac(nom, type, kg, prix, taille, graines), DossierObjets).GetComponent<SacGraines>();
            }
            return sacs;
        }

        // Un sac en toile (pivot sous le sac), le haut replié, une bande verte : plus il contient, plus il est grand.
        static Transform ConstruireModeleSac(string nom, TypeObjet type, float kg, int prix, Vector3 taille, Nourriture graines)
        {
            var toile = MateriauExistant("SacToile", new Color(0.8f, 0.7f, 0.5f));
            var bande = MateriauExistant("SacBande", new Color(0.3f, 0.55f, 0.25f));
            var racine = new GameObject(nom);
            var t = racine.transform;
            Bloc(PrimitiveType.Cube, "Corps", t, new Vector3(0f, taille.y * 0.45f, 0f), new Vector3(taille.x, taille.y * 0.9f, taille.z), toile, false);
            Bloc(PrimitiveType.Cube, "Repli", t, new Vector3(0f, taille.y * 0.93f, 0f), new Vector3(taille.x * 0.92f, taille.y * 0.1f, taille.z * 0.5f), toile, false)
                .transform.localRotation = Quaternion.Euler(8f, 0f, 0f);
            Bloc(PrimitiveType.Cube, "Bande", t, new Vector3(0f, taille.y * 0.5f, 0f), new Vector3(taille.x + 0.004f, taille.y * 0.2f, taille.z + 0.004f), bande, false);

            var prise = racine.AddComponent<BoxCollider>();
            prise.center = new Vector3(0f, taille.y / 2f, 0f);
            prise.size = taille;

            var sac = racine.AddComponent<SacGraines>();
            Regler(sac, "type", p => p.enumValueIndex = System.Array.IndexOf(System.Enum.GetValues(typeof(TypeObjet)), type));
            Lier(sac, "graines", graines);
            Regler(sac, "contenance", p => p.floatValue = kg);
            Regler(sac, "prix", p => p.intValue = prix);
            // En main, en bas à droite de l'écran (le haut du sac à peine visible).
            Regler(sac, "positionEnMain", p => p.vector3Value = new Vector3(0.3f, -0.3f - taille.y * 0.6f, 0.7f));
            Lier(sac, "prise", prise);
            Lier(sac, "image", Photographier(racine, nom));
            return t;
        }

        // La mangeoire : un bac en bois sur pieds (pivot au sol, long axe X), avec les graines visibles dedans.
        static Transform ConstruireModeleMangeoire(ReglagesRanch reglages)
        {
            var bois = MateriauExistant("BoisSombre", new Color(0.33f, 0.21f, 0.12f));
            var grain = MateriauExistant("Graines", new Color(0.85f, 0.7f, 0.3f));
            const float Longueur = 0.7f, Largeur = 0.26f, HauteurFond = 0.12f, Bord = 0.07f;
            var racine = new GameObject(PrefabMangeoire);
            var t = racine.transform;
            foreach (var (x, z) in new[] { (-1f, -1f), (1f, -1f), (-1f, 1f), (1f, 1f) })
                Bloc(PrimitiveType.Cube, "Pied", t, new Vector3(x * (Longueur / 2f - 0.04f), HauteurFond / 2f, z * (Largeur / 2f - 0.03f)),
                    new Vector3(0.04f, HauteurFond, 0.04f), bois, false);
            Bloc(PrimitiveType.Cube, "Fond", t, new Vector3(0f, HauteurFond, 0f), new Vector3(Longueur, 0.02f, Largeur), bois, false);
            foreach (var z in new[] { -1f, 1f })
                Bloc(PrimitiveType.Cube, "Bord", t, new Vector3(0f, HauteurFond + Bord / 2f, z * Largeur / 2f), new Vector3(Longueur, Bord, 0.02f), bois, false);
            foreach (var x in new[] { -1f, 1f })
                Bloc(PrimitiveType.Cube, "Bout", t, new Vector3(x * Longueur / 2f, HauteurFond + Bord / 2f, 0f), new Vector3(0.02f, Bord, Largeur), bois, false);

            // Les graines : un pivot au fond du bac, étiré en hauteur selon ce qui reste (Lot.Afficher).
            var niveau = Vide("NiveauGraines", t, new Vector3(0f, HauteurFond + 0.01f, 0f));
            Bloc(PrimitiveType.Cube, "Graines", niveau, new Vector3(0f, Bord * 0.4f, 0f), new Vector3(Longueur - 0.04f, Bord * 0.8f, Largeur - 0.04f), grain, false);
            niveau.gameObject.SetActive(false);

            var prise = racine.AddComponent<BoxCollider>();
            prise.center = new Vector3(0f, (HauteurFond + Bord) / 2f, 0f);
            prise.size = new Vector3(Longueur, HauteurFond + Bord, Largeur);

            var mangeoire = racine.AddComponent<Mangeoire>();
            Lier(mangeoire, "niveauGraines", niveau);
            AjouterRemplissage(mangeoire, reglages);
            return t;
        }

        // Le mini-jeu du remplissage, sur la mangeoire : son repère (tourné pour que la caméra la voie de côté, le
        // sac penchant le long du bac) et ses réglages de départ.
        static void AjouterRemplissage(Mangeoire mangeoire, ReglagesRanch reglages)
        {
            var repere = Vide("RepereRemplissage", mangeoire.transform, Vector3.zero);
            repere.localRotation = Quaternion.Euler(0f, 90f, 0f);
            var remplissage = mangeoire.gameObject.AddComponent<RemplissageMangeoire>();
            Lier(remplissage, "reglages", reglages);
            Lier(remplissage, "repere", repere);
            Lier(remplissage, "materiauTrait", MateriauExistant("TraitCoupe", new Color(0.12f, 0.1f, 0.08f)));
            Lier(remplissage, "materiauGraines", MateriauExistant("Graines", new Color(0.85f, 0.7f, 0.3f)));
            // Le sac au-dessus du bac (hauteur de son fond), penché d'un côté ou de l'autre ; la caméra sur le côté.
            Regler(remplissage, "distanceOutil", p => p.floatValue = 0f);
            Regler(remplissage, "limitesHauteur", p => p.vector2Value = new Vector2(0.28f, 0.75f));
            Regler(remplissage, "hauteurDepart", p => p.floatValue = 0.4f);
            Regler(remplissage, "limitesInclinaison", p => p.vector2Value = new Vector2(-160f, 160f));
            Regler(remplissage, "positionCadrage", p => p.vector3Value = new Vector3(-1.05f, 0.8f, 0f));
            Regler(remplissage, "pointVise", p => p.vector3Value = new Vector3(0f, 0.38f, 0f));
        }

        // La mangeoire du poulailler, dans l'enclos devant à gauche (loin de l'entrée). Elle est posée sur un
        // emplacement du poulailler, à sa place exacte : le prefab imbriqué n'a aucune position à retenir.
        static void AjouterMangeoire(Transform poulailler, Vector2 taille, GameObject modele)
        {
            var emplacement = Vide("EmplacementMangeoire", poulailler, new Vector3(-taille.x / 2f + 0.6f, 0f, -taille.y / 2f + 0.6f));
            var mangeoire = (GameObject)PrefabUtility.InstantiatePrefab(modele, emplacement);
            mangeoire.name = PrefabMangeoire;
        }

        // Les sacs vendus, listés dans les réglages (seulement si la liste est vide : une liste réglée n'est pas touchée).
        static bool LierSacsAuxReglages(ReglagesRanch reglages, SacGraines[] sacs)
        {
            var objet = new SerializedObject(reglages);
            var liste = objet.FindProperty("sacsGraines");
            if (liste.arraySize > 0) return false;
            liste.arraySize = sacs.Length;
            for (int i = 0; i < sacs.Length; i++) liste.GetArrayElementAtIndex(i).objectReferenceValue = sacs[i];
            objet.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(reglages);
            return true;
        }

        // Tout ce qu'il faut pour les graines (fiche, sacs, mangeoire, réglages) ; « faits » reçoit ce qui a été créé.
        static GameObject PreparerGraines(ReglagesRanch reglages, List<string> faits)
        {
            if (!AssetDatabase.LoadAssetAtPath<Nourriture>($"{DossierNourritures}/Graines.asset")) faits.Add("fiche Graines");
            var graines = FicheGraines();
            foreach (var (nom, _, _, _, _) in Sacs) if (!TrouverPrefab(nom)) faits.Add(nom);
            var sacs = PrefabsSacs(graines);
            if (!TrouverPrefab(PrefabMangeoire)) faits.Add(PrefabMangeoire);
            var mangeoire = PrefabModele(PrefabMangeoire, () => ConstruireModeleMangeoire(reglages), DossierPoulailler);
            if (LierSacsAuxReglages(reglages, sacs)) faits.Add("sacs dans les réglages");
            return mangeoire;
        }
    }
}
