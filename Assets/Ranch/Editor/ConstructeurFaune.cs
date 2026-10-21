using UnityEditor;
using UnityEngine;

namespace Ranch.Editeur
{
    // Les cervidés de la forêt du fleuve (script Cervide) : Cerf (bois à quatre andouillers), Biche (sans bois, plus
    // petite) et Wapiti (plus grand, crinière sombre, grands bois). Des prefabs de Prefabs/Animaux, construits une fois
    // en formes simples, la tête vers +Z, le pivot au sol ; le cou (« Tete ») pivote pour brouter, tout le modèle
    // (« Corps ») bondit au galop. Pas de collider : ils passent à travers les arbres et ne gênent personne.
    public static partial class ConstructeurScene
    {
        static GameObject PrefabCervide(string nom) => PrefabModele(nom, () => ConstruireModeleCervide(nom), DossierAnimaux);

        static Transform ConstruireModeleCervide(string nom)
        {
            bool wapiti = nom == "Wapiti", biche = nom == "Biche";
            float k = wapiti ? 1.3f : biche ? 0.88f : 1f;
            var racine = new GameObject(nom).transform;
            var corps = Vide("Corps", racine, Vector3.zero);
            var robe = wapiti ? MateriauExistant("RobeWapiti", new Color(0.62f, 0.48f, 0.31f)) : MateriauExistant("RobeCerf", new Color(0.5f, 0.33f, 0.19f));
            var sombre = wapiti ? MateriauExistant("CriniereWapiti", new Color(0.27f, 0.17f, 0.1f)) : MateriauExistant("RobeCerfSombre", new Color(0.32f, 0.21f, 0.12f));
            var clair = MateriauExistant("CroupeCerf", new Color(0.9f, 0.86f, 0.76f));
            var bois = MateriauExistant("BoisDeCerf", new Color(0.78f, 0.7f, 0.55f));
            var museau = MateriauExistant("MuseauCerf", new Color(0.12f, 0.1f, 0.09f));

            // Le tronc (une capsule couchée), la croupe claire, la queue.
            float dos = 1.05f * k, longueur = 1.5f * k;
            var tronc = Bloc(PrimitiveType.Capsule, "Tronc", corps, new Vector3(0f, dos - 0.28f * k, 0f), new Vector3(0.55f * k, longueur / 2f, 0.62f * k), robe, false);
            tronc.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            Bloc(PrimitiveType.Sphere, "Croupe", corps, new Vector3(0f, dos - 0.22f * k, -longueur / 2f + 0.12f * k), new Vector3(0.42f * k, 0.4f * k, 0.2f * k), clair, false);
            Bloc(PrimitiveType.Cube, "Queue", corps, new Vector3(0f, dos - 0.12f * k, -longueur / 2f + 0.02f * k), new Vector3(0.09f * k, 0.16f * k, 0.06f * k), sombre, false);

            // Les pattes, fines et longues.
            float hautPatte = dos - 0.45f * k;
            foreach (var (x, z) in new[] { (0.16f, 0.5f), (-0.16f, 0.5f), (0.16f, -0.5f), (-0.16f, -0.5f) })
                Bloc(PrimitiveType.Cylinder, "Patte", corps, new Vector3(x * k, hautPatte / 2f, z * longueur / 1.2f),
                    new Vector3(0.09f * k, hautPatte / 2f, 0.09f * k), sombre, false);

            // Le cou et la tête, sur un pivot à la base du cou (il se baisse pour brouter).
            var tete = Vide("Tete", corps, new Vector3(0f, dos - 0.12f * k, longueur / 2f - 0.15f * k));
            var cou = Bloc(PrimitiveType.Cylinder, "Cou", tete, new Vector3(0f, 0.29f * k, 0.2f * k), new Vector3(0.22f * k, 0.35f * k, 0.24f * k), wapiti ? sombre : robe, false);
            cou.transform.localRotation = Quaternion.Euler(35f, 0f, 0f);
            Vector3 bout = new Vector3(0f, 0.6f * k, 0.42f * k);
            Bloc(PrimitiveType.Cube, "Tete", tete, bout + new Vector3(0f, 0f, 0.12f * k), new Vector3(0.2f * k, 0.22f * k, 0.42f * k), robe, false);
            Bloc(PrimitiveType.Cube, "Museau", tete, bout + new Vector3(0f, -0.03f * k, 0.34f * k), new Vector3(0.14f * k, 0.13f * k, 0.06f * k), museau, false);
            foreach (float x in new[] { -1f, 1f })
            {
                var oreille = Bloc(PrimitiveType.Cube, "Oreille", tete, bout + new Vector3(x * 0.14f * k, 0.12f * k, -0.02f * k), new Vector3(0.16f * k, 0.07f * k, 0.03f * k), robe, false);
                oreille.transform.localRotation = Quaternion.Euler(0f, 0f, x * 25f);
                if (biche) continue;
                // Les bois : une perche qui monte en arrière et en dehors, et ses andouillers vers l'avant.
                float grand = wapiti ? 1.45f : 1f;
                var perche = Bloc(PrimitiveType.Cylinder, "Bois", tete, bout + new Vector3(x * 0.15f * k, 0.32f * k * grand, -0.08f * k),
                    new Vector3(0.04f * k, 0.24f * k * grand, 0.04f * k), bois, false);
                perche.transform.localRotation = Quaternion.Euler(-25f, 0f, -x * 28f);
                int andouillers = wapiti ? 3 : 2;
                for (int a = 1; a <= andouillers; a++)
                {
                    float t = a / (andouillers + 0.5f);
                    var andouiller = Bloc(PrimitiveType.Cylinder, "Andouiller", tete,
                        bout + new Vector3(x * (0.08f + 0.2f * t * grand) * k, (0.1f + 0.42f * t * grand) * k, (0.05f - 0.12f * t) * k),
                        new Vector3(0.03f * k, 0.1f * k * grand, 0.03f * k), bois, false);
                    andouiller.transform.localRotation = Quaternion.Euler(50f, 0f, -x * 15f);
                }
            }

            var cervide = racine.gameObject.AddComponent<Ranch.Cervide>();
            Lier(cervide, "tete", tete);
            Lier(cervide, "corps", corps);
            // Un wapiti est plus lourd : il fuit un peu moins vite et de moins loin ; une biche, plus craintive.
            if (wapiti)
            {
                Regler(cervide, "vitesseFuite", p => p.floatValue = 8f);
                Regler(cervide, "distanceFuite", p => p.floatValue = 24f);
            }
            if (biche) Regler(cervide, "distanceFuite", p => p.floatValue = 32f);
            return racine;
        }
    }
}
