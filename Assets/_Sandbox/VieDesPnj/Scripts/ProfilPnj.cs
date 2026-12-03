using UnityEngine;

namespace Ranch
{
    // La fiche d'un personnage créé à la main (2026-11-09, demande de Benjamin : « créer mes perso moi-même, surtout les importants »).
    // C'est le « ProfilPnj » de Docs/Pnj.md (3.1) : pour l'instant son nom et son apparence ; les traits, la fiche « qui je suis »,
    // le domicile et le travail viendront avec leurs étapes. Données FIXES : le jeu ne la modifie jamais.
    // Se règle dans le créateur (« Ranch > PNJ > Nouveau personnage ») : en Play, le personnage change en direct ; la fiche étant un
    // asset, ce qui est réglé en Play reste.
    [CreateAssetMenu(menuName = "Ranch/PNJ/Personnage", fileName = "Personnage")]
    public class ProfilPnj : ScriptableObject
    {
        // Le dossier des fiches (2026-11-09, demande de Benjamin) ; chaque fichier porte le nom du personnage (RenommagePersonnages).
        public const string Dossier = "Assets/Ranch/CreatorPersonnages";   // (avant le 2026-11-10 : Assets/Ranch/NPC)

        [Tooltip("Son nom (un nom propre : pas traduit).")]
        public string nom = "Sans nom";
        [Tooltip("Identifiant stable (sa mémoire, ses dialogues) : ne change pas quand on le renomme. Donné tout seul.")]
        public string identifiant;
        public CataloguePiecesPnj catalogue;
        [Tooltip("Son dialogue (éditeur visuel « Ranch > Dialogues ») : ce qu'il dit quand le joueur lui parle.")]
        public GrapheDialogue dialogue;
        [Tooltip("Le prefab du PNJ qui porte ce personnage (Prefabs/NPC) : « Terminer » dans le créateur y met son apparence. Vide : personne.")]
        public GameObject porteur;
        [Tooltip("Pour qui il travaille (2026-11-26, Benjamin : « les gens du clan des Hill, on ne peut pas les recruter ») : Aucun = un habitant libre.")]
        public Clan clan = Clan.Aucun;
        [Tooltip("(2026-12-03) Sa TENUE DE CLAN (Prefabs/NPC/TenuesClans, faites par Benjamin dans Clans.fbx) : un personnage complet, de la tête "
                 + "aux pieds, avec ses couleurs (et les tatouages des Reed). Remplie : il la porte à la place des pièces ci-dessous. Vide : les pièces.")]
        public GameObject tenueDeClan;

        [Header("Pièces (vide = aucune)")]
        public GameObject tete;
        public GameObject haut;
        public GameObject pantalon;
        public GameObject chaussures;
        public GameObject chapeau;
        public GameObject cheveux;
        public GameObject barbe;
        public GameObject lunettes;

        [Header("Couleurs (alpha 0 = couleur d'origine du vêtement)")]
        [Tooltip("N° de la teinte dans les peaux du catalogue ; -1 = « peauLibre ».")]
        public int peau;
        public Color peauLibre = new Color32(0xC0, 0x8B, 0x6B, 0xFF);
        public Color couleurCheveux = new Color32(0x3A, 0x2A, 0x20, 0xFF);
        public Color couleurHaut;
        public Color couleurPantalon;
        public Color couleurChaussures;
        public Color couleurChapeau;

        [Header("Morphologie")]
        [Range(0.85f, 1.15f)] public float taille = 1f;
        [Range(-1f, 1f)] public float corpulence;
        [Range(-1f, 1f)] public float carrure;
        [Range(0f, 1f)] public float muscle;
        [Range(0.9f, 1.1f)] public float tailleTete = 1f;

        [Header("Caractère (0 à 100)")]
        [Tooltip("Son caractère : ce qu'il fait s'il voit un délit (témoin), plus tard ses choix (Docs/Pnj.md, traits).")]
        public CaracterePnj caractere = new CaracterePnj();

        // Change à chaque retouche dans l'inspecteur : le personnage en Play se rhabille.
        public int Version { get; private set; }
        void OnValidate()
        {
            if (string.IsNullOrEmpty(identifiant))
            {
                identifiant = Guid();
#if UNITY_EDITOR
                UnityEditor.EditorUtility.SetDirty(this);   // gardé dans la fiche : sa mémoire le retrouvera à chaque partie
#endif
            }
            Version++;
        }

        static string Guid() => System.Guid.NewGuid().ToString("N").Substring(0, 12);

        // L'identifiant de sa mémoire (donné à la volée s'il manque).
        public string Identifiant
        {
            get
            {
                if (string.IsNullOrEmpty(identifiant)) identifiant = Guid();
                return identifiant;
            }
        }
        public void Toucher() => Version++;

        // Le nom d'un PNJ : celui de sa fiche (ApparencePnj sous lui), sinon le nom de l'objet. Pour tous les systèmes (journaux, sous-titres,
        // cible visée, employés) ; avant l'audit du 2026-12-02, c'était CommerceAVendre.NomPnj (le combat dépendait des commerces).
        public static string NomDe(Transform pnj)
        {
            var apparence = pnj.GetComponentInChildren<ApparencePnj>();
            return apparence && apparence.Profil && !string.IsNullOrEmpty(apparence.Profil.nom) ? apparence.Profil.nom : pnj.name;
        }

        public GameObject[] Pieces => new[] { tete, haut, pantalon, chaussures, chapeau, cheveux, barbe, lunettes };

        public GameObject PieceDe(CataloguePiecesPnj.Emplacement e) => e switch
        {
            CataloguePiecesPnj.Emplacement.Tete => tete,
            CataloguePiecesPnj.Emplacement.Haut => haut,
            CataloguePiecesPnj.Emplacement.Pantalon => pantalon,
            CataloguePiecesPnj.Emplacement.Chaussures => chaussures,
            CataloguePiecesPnj.Emplacement.Chapeau => chapeau,
            CataloguePiecesPnj.Emplacement.Cheveux => cheveux,
            CataloguePiecesPnj.Emplacement.Barbe => barbe,
            CataloguePiecesPnj.Emplacement.Lunettes => lunettes,
            _ => null,
        };

        public void Mettre(CataloguePiecesPnj.Emplacement e, GameObject piece)
        {
            switch (e)
            {
                case CataloguePiecesPnj.Emplacement.Tete: tete = piece; break;
                case CataloguePiecesPnj.Emplacement.Haut: haut = piece; break;
                case CataloguePiecesPnj.Emplacement.Pantalon: pantalon = piece; break;
                case CataloguePiecesPnj.Emplacement.Chaussures: chaussures = piece; break;
                case CataloguePiecesPnj.Emplacement.Chapeau: chapeau = piece; break;
                case CataloguePiecesPnj.Emplacement.Cheveux: cheveux = piece; break;
                case CataloguePiecesPnj.Emplacement.Barbe: barbe = piece; break;
                case CataloguePiecesPnj.Emplacement.Lunettes: lunettes = piece; break;
            }
            Version++;
        }

        // La couleur réglable d'un vêtement (alpha 0 : sa couleur d'origine).
        public Color CouleurVetement(CataloguePiecesPnj.Emplacement e) => e switch
        {
            CataloguePiecesPnj.Emplacement.Haut => couleurHaut,
            CataloguePiecesPnj.Emplacement.Pantalon => couleurPantalon,
            CataloguePiecesPnj.Emplacement.Chaussures => couleurChaussures,
            CataloguePiecesPnj.Emplacement.Chapeau => couleurChapeau,
            _ => Color.clear,
        };

        public void MettreCouleurVetement(CataloguePiecesPnj.Emplacement e, Color c)
        {
            switch (e)
            {
                case CataloguePiecesPnj.Emplacement.Haut: couleurHaut = c; break;
                case CataloguePiecesPnj.Emplacement.Pantalon: couleurPantalon = c; break;
                case CataloguePiecesPnj.Emplacement.Chaussures: couleurChaussures = c; break;
                case CataloguePiecesPnj.Emplacement.Chapeau: couleurChapeau = c; break;
            }
            Version++;
        }

        public Color Peau()
        {
            if (peau >= 0 && catalogue && catalogue.peaux != null && peau < catalogue.peaux.Length) return catalogue.peaux[peau];
            return peauLibre;
        }

        // La couleur voulue pour cette pièce (Color.clear : sa couleur d'origine).
        public Color CouleurDe(GameObject piece)
        {
            Color c = Color.clear;
            if (piece == haut) c = couleurHaut;
            else if (piece == pantalon) c = couleurPantalon;
            else if (piece == chaussures) c = couleurChaussures;
            else if (piece == chapeau) c = couleurChapeau;
            return c.a > 0f ? new Color(c.r, c.g, c.b, 1f) : Color.clear;
        }

        // Une base tirée au hasard (comme un PNJ ordinaire), à retoucher ensuite.
        public void TirerAuHasard(int graine)
        {
            if (!catalogue) return;
            var hasard = new System.Random(graine);
            tete = haut = pantalon = chaussures = chapeau = cheveux = barbe = lunettes = null;
            foreach (var p in catalogue.Tirer(hasard))
            {
                switch (catalogue.EmplacementDe(p))
                {
                    case CataloguePiecesPnj.Emplacement.Tete: tete = p; break;
                    case CataloguePiecesPnj.Emplacement.Haut: haut = p; break;
                    case CataloguePiecesPnj.Emplacement.Pantalon: pantalon = p; break;
                    case CataloguePiecesPnj.Emplacement.Chaussures: chaussures = p; break;
                    case CataloguePiecesPnj.Emplacement.Chapeau: chapeau = p; break;
                    case CataloguePiecesPnj.Emplacement.Cheveux: cheveux = p; break;
                    case CataloguePiecesPnj.Emplacement.Barbe: barbe = p; break;
                    case CataloguePiecesPnj.Emplacement.Lunettes: lunettes = p; break;
                }
            }
            int n = catalogue.peaux != null ? catalogue.peaux.Length : 0;
            peau = n > 0 ? hasard.Next(n) : -1;
            couleurCheveux = CataloguePiecesPnj.Une(catalogue.CheveuxPourPeau(peau), hasard, couleurCheveux);
            couleurHaut = CataloguePiecesPnj.Une(catalogue.couleursHauts, hasard, Color.clear);
            couleurPantalon = CataloguePiecesPnj.Une(catalogue.couleursPantalons, hasard, Color.clear);
            couleurChaussures = CataloguePiecesPnj.Une(catalogue.couleursChaussures, hasard, Color.clear);
            couleurChapeau = chapeau && catalogue.EstCowboy(chapeau) ? Color.clear : CataloguePiecesPnj.Une(catalogue.couleursChapeaux, hasard, Color.clear);
            taille = Mathf.Lerp(0.95f, 1.05f, (float)hasard.NextDouble());
            corpulence = ((float)hasard.NextDouble() + (float)hasard.NextDouble()) - 1f;
            carrure = ((float)hasard.NextDouble() + (float)hasard.NextDouble()) - 1f;
            muscle = 0f;
            tailleTete = 1f;
            Version++;
        }
    }
}
