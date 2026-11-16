using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ranch.Editeur
{
    // Migration « Repères des lieux (carte ouverte) » (2026-11-12, Benjamin : sur la carte de l'agence « il faut qu'on voie les endroits,
    // qu'il y ait les noms ») : un repère de la carte (RepereCarte : nom, couleur ; déjà dessiné dans la vue Scene, et lu par la carte de
    // l'agence des Fox) sur chaque grand lieu de la carte qui n'en a pas : au centre de ce qu'il dessine (ses rendus), posé sur le sol ; un
    // lieu introuvable dans la scène est posé d'après le plan du générateur. Les domaines des clans ont déjà le leur (AjouterReperesClans).
    // Relançable : un lieu qui a déjà son repère est laissé tel quel. Ctrl+Z défait.
    public static partial class ConstructeurScene
    {
        static readonly Color CremeRepere = new Color(0.98f, 0.94f, 0.86f);

        [OutilRanch("Ranch/Migrations/Repères des lieux (carte ouverte)")]
        public static void AjouterReperesLieux()
        {
            // (objet de la scène, nom affiché, couleur, place sur le plan si l'objet manque)
            var lieux = new (string objet, string nom, Color couleur, LieuCarte plan)[]
            {
                ("Beckwood", "Beckwood", Clans.Couleur(Clan.Hill), BeckwoodCarte),
                ("Route commerciale", "Route commerciale", Clans.Couleur(Clan.Hill), RouteCommercialeCarte),
                ("Quartier résidentiel", "Résidences", Clans.Couleur(Clan.Fox), ResidentielCarte),
                ("Équipements", "École et sports", CremeRepere, EquipementsCarte),
                ("Zone agricole et industrielle", "Zone industrielle", CremeRepere, IndustrielCarte),
                ("Casse auto", "Casse auto", Clans.Couleur(Clan.Reed), CasseCarte),
                ("Ranch du fleuve", "Ranch du fleuve", CremeRepere, RanchFleuveCarte),
                ("Agence des Fox", "Agence des Fox", Clans.Couleur(Clan.Fox), AgenceFoxCarte),
                ("Ferme de Stanley", "Ferme de Stanley", CremeRepere, FermeStanleyCarte),
                (NomHameau, "Hameau du désert", Clans.Couleur(Clan.Reed), new LieuCarte(NomHameau, HameauX, HameauY, HameauLargeur, HameauProfondeur)),
            };
            Undo.SetCurrentGroupName("Repères des lieux");
            int groupe = Undo.GetCurrentGroup();
            int poses = 0;
            var manquants = new List<string>();
            foreach (var (nomObjet, nom, couleur, plan) in lieux)
            {
                if (RepereExistant(nom)) continue;
                var objet = GameObject.Find(nomObjet);
                Vector3 centre;
                Transform parent;
                if (objet)
                {
                    parent = objet.transform;
                    centre = CentreDesRendus(objet.transform, out bool trouve);
                    if (!trouve) centre = objet.transform.position;
                }
                else
                {
                    parent = null;
                    centre = plan.Centre;
                    manquants.Add(nomObjet);
                }
                centre.y = TerritoireClan.Sol(centre, centre.y);
                var repereObjet = new GameObject("Repère " + nom);
                Undo.RegisterCreatedObjectUndo(repereObjet, "Repère " + nom);
                if (parent) repereObjet.transform.SetParent(parent, true);
                repereObjet.transform.position = centre;
                var repere = repereObjet.AddComponent<RepereCarte>();
                repere.nom = nom;
                repere.couleur = couleur;
                repere.hauteur = 25f;
                poses++;
            }
            Undo.CollapseUndoOperations(groupe);
            if (poses > 0) EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Debug.Log($"Ranch : {poses} repère(s) de lieu posé(s)" +
                      (manquants.Count > 0 ? $" ({string.Join(", ", manquants)} : introuvables dans la scène, posés d'après le plan)" : "") +
                      (poses > 0 ? ". Enregistre la scène." : ", rien à faire."));
        }

        static bool RepereExistant(string nom)
        {
            foreach (var r in Object.FindObjectsByType<RepereCarte>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (r.nom == nom) return true;
            return false;
        }

        static Vector3 CentreDesRendus(Transform racine, out bool trouve)
        {
            trouve = false;
            var boite = new Bounds();
            foreach (var r in racine.GetComponentsInChildren<Renderer>(true))
            {
                if (!trouve) { boite = r.bounds; trouve = true; }
                else boite.Encapsulate(r.bounds);
            }
            return boite.center;
        }
    }
}
