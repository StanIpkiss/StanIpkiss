using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // Les bâtiments qu'on achète (chez Reed, chez l'éleveur…) et qu'on pose depuis le PC. Enum sérialisé (la sauvegarde l'écrit en nombre) :
    // TOUJOURS AJOUTER À LA FIN.
    // (SupportFoin : une journée seulement, le 2026-12-22 ; compris dans le pâturage depuis, plus de fiche : ignoré au chargement)
    public enum TypeBatiment { Grange, Ecurie, Carriere, SupportFoin }

    // UN BÂTIMENT ACHETÉ ET POSÉ AU PC (audit du 2026-12-02 : la grange, l'écurie et la carrière avaient chacune leur compteur dans la
    // propriété, leur booléen et leurs lignes au PC, leur liste dans la sauvegarde). Livré au stock d'une propriété (ZoneRanch, « en
    // attente »), posé au PC (PosteDeGestion), rangé au stock (il redevient « en attente »), sauvé (Sauvegarde : posés et en attente).
    // AJOUTER UN TYPE :
    //  1. une valeur à la FIN de TypeBatiment ;
    //  2. sa ligne dans `fiches` ci-dessous (noms, description, catégorie au PC, sa classe, son modèle dans ReglagesRanch, son image) ;
    //  3. sa classe, qui hérite de BatimentAchete (ce qu'il a de propre : pourquoi on ne peut pas le ranger, ce qui le suit quand on le
    //     déplace), et son prefab.
    // Le PC, la propriété et la sauvegarde lisent la table : rien d'autre à toucher. Le composant est posé EN JEU (Marquer : posé au PC, ou
    // recréé au chargement), jamais dans un prefab ni une scène.
    public abstract class BatimentAchete : MonoBehaviour
    {
        public abstract TypeBatiment Type { get; }

        static readonly List<BatimentAchete> tous = new List<BatimentAchete>();
        public static IReadOnlyList<BatimentAchete> Tous => tous;

        protected virtual void OnEnable() { if (!tous.Contains(this)) tous.Add(this); }
        protected virtual void OnDisable() => tous.Remove(this);

        // Les bâtiments actifs d'une classe (les écuries…).
        protected static List<T> DuType<T>() where T : BatimentAchete
        {
            var liste = new List<T>();
            foreach (var b in tous) if (b is T t && t) liste.Add(t);
            return liste;
        }

        // Pourquoi on ne peut pas le ranger dans le stock du PC (null : on peut). Phrase courte, en français (traduite à l'affichage).
        public virtual string RefusRanger() => null;

        // Déplacé au PC (Deplacable.Poser), AVANT qu'il bouge : ce qu'il contient le suit (suivre : la nouvelle place d'un point ; tour : la
        // rotation en plus).
        public virtual void SuivreDeplacement(System.Func<Vector3, Vector3> suivre, Quaternion tour) { }

        // ───── LA TABLE : une ligne par type ─────

        public sealed class Fiche
        {
            public TypeBatiment type;
            // dans le stock du PC (« Grange ») ; aussi le nom de l'objet posé (« Grange1 »)
            public string nom;
            // l'élément posé, au survol du PC (« la grange »)
            public string nomAuPC;
            public string description;
            // le filtre du stock du PC
            public string categorie = "Bâtiments";
            // la classe posée sur le bâtiment (hérite de BatimentAchete)
            public System.Type composant;
            // son prefab, et son image au PC (dans ReglagesRanch ; null : aucune)
            public System.Func<ReglagesRanch, GameObject> modele;
            public System.Func<ReglagesRanch, Sprite> image;

            public GameObject Modele(ReglagesRanch r) => r && modele != null ? modele(r) : null;
            public Sprite Image(ReglagesRanch r) => r && image != null ? image(r) : null;
        }

        static readonly Fiche[] fiches =
        {
            // (2026-11-29, Benjamin : « réponse B ») la grange vendue chez Reed : posée vide, sauvée avec son stock
            new Fiche
            {
                type = TypeBatiment.Grange, nom = "Grange", nomAuPC = "la grange",
                description = "Le stock de foin, avec la place de la brouette.",
                composant = typeof(GrangeAchetee),
                modele = r => r.modeleGrange ? r.modeleGrange.transform.root.gameObject : null,   // (la Grange est sur l'enfant « Stock » : tout le prefab)
                image = r => r.imageGrange,
            },
            // (2026-12-02, Docs/BoucleJouable.md) l'écurie de l'éleveur de chevaux : ses box
            new Fiche
            {
                type = TypeBatiment.Ecurie, nom = "Écurie", nomAuPC = "l'écurie",
                description = "Des box pour tes chevaux : un cheval acheté arrive dans un box libre.",
                composant = typeof(EcurieAchetee),
                modele = r => r.modeleEcurie,
            },
            // (2026-12-02) la carrière de l'éleveur : les séances de dressage s'y font (Carriere.LaPlusProche)
            new Fiche
            {
                type = TypeBatiment.Carriere, nom = "Carrière", nomAuPC = "la carrière",
                description = "Le manège de sable pour dresser tes chevaux : saut, sprint, arrêt glissé, corde, troupeau.",
                composant = typeof(CarriereAchetee),
                modele = r => r.modeleCarriere,
            },
        };

        public static IReadOnlyList<Fiche> Fiches => fiches;

        public static Fiche FicheDe(TypeBatiment type)
        {
            foreach (var f in fiches) if (f.type == type) return f;
            return null;
        }

        // ───── Poser ─────

        // Un bâtiment neuf de ce type (posé au PC, ou recréé au chargement) : le modèle, à cette place, avec ce nom ; null : pas de modèle.
        public static BatimentAchete Creer(TypeBatiment type, ReglagesRanch r, Vector3 position, Quaternion rotation, string nom)
        {
            var modele = FicheDe(type)?.Modele(r);
            if (!modele) return null;
            var objet = Instantiate(modele, position, rotation);
            objet.name = nom;
            return Marquer(objet, type);
        }

        // Pose le composant de son type sur un bâtiment : il devient déplaçable au PC (le prefab n'a pas d'emprise : elle est mesurée sur
        // ses maillages, Deplacable.EmpriseDe).
        public static BatimentAchete Marquer(GameObject objet, TypeBatiment type)
        {
            var fiche = FicheDe(type);
            if (!objet || fiche == null) return null;
            var batiment = objet.GetComponent(fiche.composant) as BatimentAchete;
            if (!batiment) batiment = objet.AddComponent(fiche.composant) as BatimentAchete;
            if (!objet.GetComponent<Deplacable>())
            {
                Deplacable.EmpriseDe(objet, out var centre, out var taille);
                objet.AddComponent<Deplacable>().Configurer(fiche.nomAuPC, centre, taille, fiche.Image(ReglagesRanch.Charges), fiche.description);
            }
            return batiment;
        }
    }
}
