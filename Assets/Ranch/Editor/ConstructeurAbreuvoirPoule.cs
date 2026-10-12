using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Ranch.Editeur
{
    // L'abreuvoir des poules (prefab Poulailler/AbreuvoirPoule, créé une fois, jamais écrasé) : un petit bac bas en
    // métal. Mêmes scripts que l'abreuvoir des vaches (Abreuvoir, et Versement pour le remplir au seau), à la
    // taille d'un poulailler. Il prend les matériaux existants sans changer leurs couleurs.
    // Pour les poulaillers d'avant : Migrations/AjoutAbreuvoirPoule (menu « Ranch > Migrations »).
    public static partial class ConstructeurScene
    {
        const string PrefabAbreuvoirPoule = "AbreuvoirPoule";

        static GameObject PrefabAbreuvoirDesPoules(ReglagesRanch reglages) =>
            PrefabModele(PrefabAbreuvoirPoule, () => ConstruireModeleAbreuvoirPoule(reglages), DossierPoulailler);

        // Bac de 60 × 25 cm, 12 cm de haut, orienté comme celui des vaches (on verse côté -Z, la caméra regarde
        // le jet de profil depuis le bout +X).
        static Transform ConstruireModeleAbreuvoirPoule(ReglagesRanch reglages)
        {
            const float longueur = 0.6f, largeur = 0.25f, hauteur = 0.12f, epaisseur = 0.02f;
            var metal = MateriauExistant("Metal", new Color(0.55f, 0.57f, 0.6f));
            var eau = MateriauExistant("Eau", new Color(0.2f, 0.55f, 0.95f));
            var particules = AssetDatabase.LoadAssetAtPath<Material>(CheminMateriauParticules);
            var filet = AssetDatabase.LoadAssetAtPath<Material>(DossierMateriaux + "/FiletEau.mat");
            if (!filet && particules) filet = MateriauFilet(particules);

            var racine = new GameObject(PrefabAbreuvoirPoule);
            var t = racine.transform;
            Bloc(PrimitiveType.Cube, "Fond", t, new Vector3(0f, epaisseur / 2f, 0f), new Vector3(longueur, epaisseur, largeur), metal);
            Bloc(PrimitiveType.Cube, "BordNord", t, new Vector3(0f, hauteur / 2f, (largeur - epaisseur) / 2f), new Vector3(longueur, hauteur, epaisseur), metal);
            Bloc(PrimitiveType.Cube, "BordSud", t, new Vector3(0f, hauteur / 2f, -(largeur - epaisseur) / 2f), new Vector3(longueur, hauteur, epaisseur), metal);
            Bloc(PrimitiveType.Cube, "BordOuest", t, new Vector3(-(longueur - epaisseur) / 2f, hauteur / 2f, 0f), new Vector3(epaisseur, hauteur, largeur - 2f * epaisseur), metal);
            Bloc(PrimitiveType.Cube, "BordEst", t, new Vector3((longueur - epaisseur) / 2f, hauteur / 2f, 0f), new Vector3(epaisseur, hauteur, largeur - 2f * epaisseur), metal);
            var surface = Bloc(PrimitiveType.Cube, "SurfaceEau", t, new Vector3(0f, hauteur / 2f, 0f),
                new Vector3(longueur - 2f * epaisseur - 0.005f, 0.01f, largeur - 2f * epaisseur - 0.005f), eau, false);

            var abreuvoir = racine.AddComponent<Abreuvoir>();
            Lier(abreuvoir, "reglages", reglages);
            Lier(abreuvoir, "surfaceEau", surface.transform);
            Regler(abreuvoir, "hauteurSurfaceVide", p => p.floatValue = epaisseur + 0.005f);
            Regler(abreuvoir, "hauteurSurfacePleine", p => p.floatValue = hauteur - 0.015f);
            Regler(abreuvoir, "longueurAuge", p => p.floatValue = longueur);
            // Un demi-seau, vite rempli.
            Regler(abreuvoir, "contenance", p => p.floatValue = 20f);
            Regler(abreuvoir, "tempsRemplissage", p => p.floatValue = 1.5f);

            // Le versement au seau, comme pour les vaches, à l'échelle du petit bac.
            var repere = Vide("RepereVersement", t, new Vector3(longueur / 2f - 0.15f, 0f, 0f));
            repere.localRotation = Quaternion.Euler(0f, 180f, 0f);
            var objetJet = new GameObject("Jet");
            objetJet.transform.SetParent(t, false);
            var ligne = objetJet.AddComponent<LineRenderer>();
            if (filet) ligne.sharedMaterial = filet;
            ligne.useWorldSpace = true;
            ligne.numCapVertices = 3;
            ligne.startColor = ligne.endColor = new Color(0.6f, 0.82f, 1f, 0.9f);
            ligne.shadowCastingMode = ShadowCastingMode.Off;
            ligne.positionCount = 0;
            var eclaboussures = Particules("Eclaboussures", t, new Vector3(0f, hauteur, 0f), particules,
                new Color(0.72f, 0.87f, 1f, 0.9f), duree: new Vector2(0.3f, 0.6f), vitesse: new Vector2(0.6f, 1.4f),
                taille: new Vector2(0.015f, 0.04f), gravite: 1.2f, angleCone: 35f, rayonCone: 0.03f, debit: 0f);
            var son = objetJet.AddComponent<AudioSource>();
            son.playOnAwake = false;
            son.spatialBlend = 0f;

            var versement = racine.AddComponent<Versement>();
            Lier(versement, "reglages", reglages);
            Lier(versement, "repere", repere);
            Lier(versement, "abreuvoir", abreuvoir);
            Lier(versement, "jet", ligne);
            Lier(versement, "eclaboussures", eclaboussures);
            Lier(versement, "sonEau", son);
            Regler(versement, "demiLargeurInterieure", p => p.floatValue = largeur / 2f - epaisseur);
            Regler(versement, "demiLargeurExterieure", p => p.floatValue = largeur / 2f);
            Regler(versement, "hauteurBords", p => p.floatValue = hauteur);
            Regler(versement, "distanceOutil", p => p.floatValue = 0.35f);
            Regler(versement, "limitesHauteur", p => p.vector2Value = new Vector2(0.25f, 1f));
            Regler(versement, "hauteurDepart", p => p.floatValue = 0.45f);
            Regler(versement, "limitesInclinaison", p => p.vector2Value = new Vector2(-30f, 150f));
            Regler(versement, "positionCadrage", p => p.vector3Value = new Vector3(-1f, 0.75f, 0.25f));
            Regler(versement, "pointVise", p => p.vector3Value = new Vector3(0f, 0.2f, 0.25f));
            return t;
        }

        // L'abreuvoir du poulailler, dans l'enclos devant à droite (en face de la mangeoire), tourné pour qu'on
        // verse et qu'on regarde depuis l'intérieur de l'enclos. Posé sur un emplacement du poulailler, à sa place
        // exacte : le prefab imbriqué n'a aucune position à retenir.
        static void AjouterAbreuvoirPoule(Transform poulailler, Vector2 taille, GameObject modele)
        {
            var emplacement = Vide("EmplacementAbreuvoir", poulailler, new Vector3(taille.x / 2f - 0.6f, 0f, -taille.y / 2f + 0.6f));
            emplacement.localRotation = Quaternion.Euler(0f, 180f, 0f);
            var abreuvoir = (GameObject)PrefabUtility.InstantiatePrefab(modele, emplacement);
            abreuvoir.name = PrefabAbreuvoirPoule;
        }
    }
}
