using UnityEngine;

namespace Ranch
{
    // Le débogage du cheval (Benjamin, 2026-10-30 : « un debug pour équiper le cheval ») : dans l'inspecteur du Cheval, en Play, cocher ÉQUIPE tout de suite,
    // sans mini-jeu, décocher RETIRE : la selle (sur le dos), le licol (sur la tête), la longe (clipsée au licol et tenue par le joueur ; il faut le licol, posé
    // au besoin). Seule la case changée agit (une selle mise en jouant n'est pas retirée parce qu'une autre case a bougé). Les objets viennent des prefabs
    // de Assets/Ranch/Prefabs/Objets (InventaireJoueur.Nouveau). Cheval l'applique dans son Update.
    [System.Serializable]
    public class DebogageCheval
    {
        [Tooltip("En Play : cocher met la selle sur le dos, décocher la retire (elle disparaît).")]
        public bool selle;
        [Tooltip("En Play : cocher met le licol, décocher le retire (et la longe avec).")]
        public bool licol;
        [Tooltip("En Play : cocher clipse une longe au licol (mis au besoin) et la met dans la main du joueur ; décocher la détache et la retire.")]
        public bool longeEnMain;

        bool selleAvant, licolAvant, longeAvant, aAppliquer;
        Longe longe;

        // L'inspecteur a changé une case (Cheval.OnValidate) : appliqué à la prochaine image (créer des objets dans OnValidate est interdit).
        public void Demander() => aAppliquer = Application.isPlaying;

        public void Appliquer(Cheval cheval)
        {
            if (!aAppliquer) return;
            aAppliquer = false;
            var mains = Object.FindAnyObjectByType<Mains>();
            if (!mains || !mains.Inventaire) { Debug.LogWarning("Ranch (débogage du cheval) : pas de joueur dans la scène.", cheval); return; }

            if (selle != selleAvant)
            {
                if (selle && !cheval.EstSelle && mains.Inventaire.Nouveau(TypeObjet.Selle) is Selle neuve) cheval.PoserSelle(neuve);
                else if (!selle && cheval.EstSelle) cheval.EnleverSelle();
            }
            if ((licol && !licolAvant) || (longeEnMain && !longeAvant)) MettreLicol(cheval, mains);
            if (longeEnMain != longeAvant || (!licol && licolAvant))
            {
                // La longe part avant le licol (elle y est clipsée).
                if ((!longeEnMain || !licol) && longe)
                {
                    longe.Detacher();
                    mains.Inventaire.Retirer(longe);
                    Object.Destroy(longe.gameObject);
                    longe = null;
                    longeEnMain = false;
                }
                else if (longeEnMain && !longe && !cheval.Longe) MettreLonge(cheval, mains);
            }
            if (!licol && licolAvant) EnleverLicol(cheval);
            if (longeEnMain) licol = true;
            selleAvant = selle;
            licolAvant = licol;
            longeAvant = longeEnMain;
        }

        void MettreLicol(Cheval cheval, Mains mains)
        {
            if (!(mains.Inventaire.Nouveau(TypeObjet.Licol) is Licol objet)) return;
            var piece = objet.PieceSurLeCheval;
            Object.Destroy(objet.gameObject);
            if (!piece) { Debug.LogWarning("Ranch (débogage du cheval) : le prefab Licol n'a pas sa pièce sur le cheval.", cheval); return; }
            var equipement = cheval.GetComponent<EquipementCheval>() ?? cheval.gameObject.AddComponent<EquipementCheval>();
            if (!equipement.Porte(piece.name)) equipement.Equiper(piece);
            nomLicol = piece.name;
        }

        string nomLicol = "Licol_Simple";

        void EnleverLicol(Cheval cheval)
        {
            if (cheval.Longe) cheval.Longe.Detacher();
            var equipement = cheval.GetComponent<EquipementCheval>();
            if (equipement && equipement.Porte(nomLicol)) equipement.Retirer(nomLicol);
        }

        void MettreLonge(Cheval cheval, Mains mains)
        {
            var equipement = cheval.GetComponent<EquipementCheval>();
            var anneau = equipement ? (equipement.Attache("Attache_Licol_G") ?? equipement.Attache("Attache_Licol_D")) : null;
            if (!anneau) { Debug.LogWarning("Ranch (débogage du cheval) : le licol n'a pas d'anneau pour la longe.", cheval); longeEnMain = false; return; }
            if (!(mains.Inventaire.Nouveau(TypeObjet.Longe) is Longe neuve)) { longeEnMain = false; return; }
            if (!mains.Inventaire.Prendre(neuve))
            {
                Debug.LogWarning("Ranch (débogage du cheval) : inventaire plein, pas de place pour la longe.", cheval);
                Object.Destroy(neuve.gameObject);
                longeEnMain = false;
                return;
            }
            neuve.Attacher(cheval, anneau, mains);
            longe = neuve;
        }
    }
}
