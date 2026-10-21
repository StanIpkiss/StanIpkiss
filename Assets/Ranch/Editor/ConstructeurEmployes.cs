using UnityEngine;

namespace Ranch.Editeur
{
    // Les employés : le prefab Employes/Ouvrier (créé une fois, jamais écrasé), un PNJ qu'on embauche. Un ouvrier cherche
    // du travail dans le niveau 1 et le bac à sable, à quelques pas du point de départ du joueur ; embauché, il attend ses
    // ordres devant la maison (donnés au PC, page Salariés). Pour les scènes d'avant : Migrations/AjoutOuvrier.
    public static partial class ConstructeurScene
    {
        const string DossierEmployes = "Employes", PrefabOuvrier = "Ouvrier";

        // Un ouvrier agricole : un corps (capsule) en bleu de travail, un chapeau de paille, et sa main (où il porte le seau).
        static Transform ConstruireModeleOuvrier(ReglagesRanch reglages)
        {
            var bleu = MateriauExistant("BleuDeTravail", new Color(0.22f, 0.32f, 0.55f));
            var paille = MateriauExistant("Foin", new Color(0.9f, 0.78f, 0.25f));
            var peau = MateriauExistant("Peau", new Color(0.87f, 0.68f, 0.55f));
            var racine = new GameObject(PrefabOuvrier);
            var t = racine.transform;
            Bloc(PrimitiveType.Capsule, "Corps", t, new Vector3(0f, 0.85f, 0f), new Vector3(0.7f, 0.85f, 0.7f), bleu);
            Bloc(PrimitiveType.Sphere, "Tete", t, new Vector3(0f, 1.82f, 0f), new Vector3(0.36f, 0.36f, 0.36f), peau, false);
            Bloc(PrimitiveType.Cylinder, "BordChapeau", t, new Vector3(0f, 1.98f, 0f), new Vector3(0.75f, 0.015f, 0.75f), paille, false);
            Bloc(PrimitiveType.Cylinder, "Chapeau", t, new Vector3(0f, 2.06f, 0f), new Vector3(0.36f, 0.08f, 0.36f), paille, false);
            // Le seau pend à sa main droite, le fond à mi-cuisse.
            var main = Vide("Main", t, new Vector3(0.45f, 0.35f, 0.1f));

            var employe = racine.AddComponent<Employe>();
            Lier(employe, "reglages", reglages);
            Lier(employe, "main", main);
            Lier(employe, "visage", PhotographierVisage(racine, PrefabOuvrier));
            return t;
        }

        // La photo de sa tête et de son chapeau (le corps est retiré de la copie photographiée) : son visage au PC.
        static Sprite PhotographierVisage(GameObject modele, string nom) =>
            Photographier(modele, "Visage" + nom, copie =>
            {
                var corps = copie.transform.Find("Corps");
                if (corps) Object.DestroyImmediate(corps.gameObject);
            });

        // Dans la carte principale, l'ouvrier cherche du travail en ville : sur le trottoir de Main Street, devant le diner,
        // tourné vers la rue. Rien s'il y est déjà.
        static readonly Vector3 OuvrierEnVille = new Vector3(108f, 0f, -11f);

        static void AjouterOuvrierEnVille(ReglagesRanch reglages)
        {
            if (Object.FindAnyObjectByType<Employe>(FindObjectsInactive.Include)) return;
            var ouvrier = InstancierPrefab(PrefabOuvrier, () => ConstruireModeleOuvrier(reglages), OuvrierEnVille,
                Quaternion.LookRotation(Vector3.back), DossierEmployes);
            ouvrier.name = PrefabOuvrier;
        }

        // L'ouvrier à embaucher, à quelques pas devant et à droite du joueur, tourné vers lui. Rien s'il y est déjà.
        static void AjouterOuvrierPresDuJoueur(ReglagesRanch reglages)
        {
            if (Object.FindAnyObjectByType<Employe>(FindObjectsInactive.Include)) return;
            var joueur = Object.FindAnyObjectByType<Joueur>(FindObjectsInactive.Include);
            if (!joueur) return;
            var j = joueur.transform;
            Vector3 devant = new Vector3(j.forward.x, 0f, j.forward.z).normalized;
            if (devant.sqrMagnitude < 0.01f) devant = Vector3.forward;
            Vector3 position = j.position + devant * 4f + Vector3.Cross(Vector3.up, devant) * 2f;
            position.y = j.position.y;
            var ouvrier = InstancierPrefab(PrefabOuvrier, () => ConstruireModeleOuvrier(reglages), position,
                Quaternion.LookRotation(-devant), DossierEmployes);
            ouvrier.name = PrefabOuvrier;
        }
    }
}
