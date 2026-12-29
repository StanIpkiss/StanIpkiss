using UnityEngine;

namespace Ranch
{
    // Base de tous les acheteurs de bêtes (abattoir, boucher…) : un PNJ immobile qui n'achète que la bête
    // qu'on lui apporte (au licol ou dans la benne de la camionnette, à portée de lui).
    // [E] ouvre sa fiche : caractéristiques, calcul du prix, bouton « Vendre ». Chaque acheteur a ses prix, réglés
    // dans ReglagesRanch (section Vente des bêtes).
    public abstract class Acheteur : MonoBehaviour, IInteractif
    {
        [SerializeField] protected ReglagesRanch reglages;
        [SerializeField] Remorque remorque;
        [SerializeField] MenuVente menu;
        // Anciens prix (avant ReglagesRanch) : copiés une fois dans les réglages par la migration « Mettre tous les
        // prix dans les réglages », qui les passe alors à -1. À supprimer avec elle.
#pragma warning disable 0414
        [SerializeField, HideInInspector] float prixParKgVache = -1f;
        [SerializeField, HideInInspector] float prixParKgTaureau = -1f;
#pragma warning restore 0414

        // Son prix au kilo pour cette bête (celui de son prefab : Vache ou Taureau).
        protected abstract float PrixAuKg(Bovin bete);

        Bovin beteAuPrixImpose;
        int prixImpose;

        // Son nom dans les phrases (« Montrer Gaston à l'abattoir »).
        public abstract string NomAffiche { get; }
        // Le titre de sa fiche de vente.
        public abstract string Titre { get; }
        // Pourquoi il ne prend pas cette bête (null : il la prend).
        public virtual string Refus(Bovin bete) => null;
        // Ce qu'il paie pour cette bête.
        protected abstract int PrixPropose(Bovin bete);
        // Le calcul du prix, montré sur sa fiche.
        public abstract string DetailPrix(Bovin bete);

        // ───── pour le menu de vente des commerces (MenuBoucher : boucher, puis abattoir, 2026-11-11) ─────
        // Un acheteur sans exigences (l'abattoir) n'a qu'un « palier » : il prend tout, à son prix ; le boucher a les siens (Boucher).

        [Tooltip("Le nom de sa boutique, en haut de son menu (vide : le nom par défaut, « Boucherie de Beckwood », « Abattoir de Beckwood »…).")]
        [SerializeField] string nomBoutique = "";
        public string NomBoutique => string.IsNullOrEmpty(nomBoutique) ? NomBoutiqueParDefaut : nomBoutique;
        protected virtual string NomBoutiqueParDefaut => Titre;
        public ReglagesRanch Reglages => reglages;

        // (2026-12-07, Benjamin : « il faut que j'aille voir le vendeur ») Une commande de bêtes acceptée chez lui (CommandesBetes) : une
        // colonne de plus, la dernière, « Commande » (CommandesBetes.PalierCommande : ce que demande la commande, et son prix). Les
        // méthodes publiques ci-dessous la reconnaissent ; ses paliers à lui passent par les « …Propre » que chaque acheteur règle.
        Boucher.Palier[] paliersSimples, avecCommande, avecCommandeDe;
        CommandesBetes.PalierCommande avecCommandePour;

        public Boucher.Palier[] LesPaliers
        {
            get
            {
                var propres = PaliersPropres;
                var commande = CommandesBetes.PalierPour(this);
                if (commande == null) return propres;
                if (avecCommande == null || avecCommandeDe != propres || avecCommandePour != commande)
                {
                    avecCommande = new Boucher.Palier[propres.Length + 1];
                    System.Array.Copy(propres, avecCommande, propres.Length);
                    avecCommande[propres.Length] = commande;
                    avecCommandeDe = propres;
                    avecCommandePour = commande;
                }
                return avecCommande;
            }
        }

        protected virtual Boucher.Palier[] PaliersPropres =>
            paliersSimples ??= new[] { new Boucher.Palier("Toutes bêtes", -1f, -1f, new Vector2(0f, 100000f), NiveauElevage.Mauvais, 1f) };

        public bool SanteRemplie(Bovin bete, Boucher.Palier p) => p is CommandesBetes.PalierCommande c ? c.SanteOk(bete) : SanteRemplieAuPalier(bete, p);
        public bool PoidsRempli(Bovin bete, Boucher.Palier p) => p is CommandesBetes.PalierCommande c ? c.PoidsOk(bete) : PoidsRempliAuPalier(bete, p);
        public bool AgeRempli(Bovin bete, Boucher.Palier p) => p is CommandesBetes.PalierCommande c ? c.AgeOk(bete) : AgeRempliAuPalier(bete, p);
        public bool QualiteRemplie(Bovin bete, Boucher.Palier p) => p is CommandesBetes.PalierCommande c ? c.QualiteOk(bete) : QualiteRemplieAuPalier(bete, p);
        public bool PalierAtteint(Bovin bete, Boucher.Palier p) => p is CommandesBetes.PalierCommande c ? c.Atteint(bete) : PalierAtteintPropre(bete, p);
        // Ce qu'il paierait pour cette bête à ce palier (la commande : son prix par bête).
        public int PrixAuPalier(Bovin bete, Boucher.Palier p) => p is CommandesBetes.PalierCommande c ? c.Prix : PrixAuPalierPropre(bete, p);
        // Ce qu'il demande dans le tableau (0 santé, 1 poids, 2 âge, 3 qualité), en français (le menu le traduit).
        public string TexteExigence(int critere, Boucher.Palier p) => p is CommandesBetes.PalierCommande c ? c.Texte(critere) : TexteExigencePropre(critere, p);

        protected virtual bool SanteRemplieAuPalier(Bovin bete, Boucher.Palier p) => true;
        protected virtual bool PoidsRempliAuPalier(Bovin bete, Boucher.Palier p) => true;
        protected virtual bool AgeRempliAuPalier(Bovin bete, Boucher.Palier p) => true;
        protected virtual bool QualiteRemplieAuPalier(Bovin bete, Boucher.Palier p) => true;
        protected virtual bool PalierAtteintPropre(Bovin bete, Boucher.Palier p) => Refus(bete) == null;
        protected virtual int PrixAuPalierPropre(Bovin bete, Boucher.Palier p) => PrixPropose(bete);
        protected virtual string TexteExigencePropre(int critere, Boucher.Palier p) => critere switch
        {
            0 => "Toute santé",
            1 => "Tout poids",
            2 => "Tout âge",
            _ => "Toute qualité",
        };
        // Les phrases de son menu (traduites par le menu).
        public virtual string PhraseDonne => "Il vous en donne {0}.";
        public virtual string BoutonVendre => "Vendre";

        // Le tableau de la fiche de vente : une ligne par caractéristique de la bête. Un acheteur exigeant
        // y ajoute une colonne par palier (voir Boucher).
        public virtual string Tableau(Bovin bete) =>
            Ligne("Santé", $"{bete.Sante:0}") +
            Ligne("Poids", $"{bete.Poids:0} kg") +
            Ligne("Âge", $"{bete.AgeMois:0} mois") +
            Ligne("Qualité", $"{bete.Qualite:0} · {reglages.QualiteElevage(bete)}");

        protected static string Genre(Bovin bete) => bete.SexeBete == Bovin.Sexe.Taureau ? "taureau" : "vache";

        protected const string CouleurOk = CouleursTexte.Ok, CouleurManque = CouleursTexte.Manque,
            CouleurLibelle = CouleursTexte.Libelle, CouleurOr = CouleursTexte.Or;

        // Une ligne du tableau, en colonnes alignées : libellé, valeur de la bête, puis une colonne par palier.
        protected static string Ligne(string libelle, string valeur, params string[] colonnes)
        {
            var ligne = new System.Text.StringBuilder($"<color={CouleurLibelle}>{libelle}</color><pos=25%>{valeur}");
            for (int i = 0; i < colonnes.Length; i++) ligne.Append($"<pos={52 + i * 25}%>{colonnes[i]}");
            return ligne.Append('\n').ToString();
        }

        protected static string Exigence(bool remplie, string texte) =>
            $"<color={(remplie ? CouleurOk : CouleurManque)}>{texte}</color>";

        // Les liens vers la scène ne peuvent pas être sur le prefab : s'ils ne sont pas faits sur l'instance
        // (prefab glissé à la main, liens annulés…), il trouve lui-même la remorque et la fiche de vente.
        protected virtual void Awake()
        {
            if (!remorque) remorque = FindAnyObjectByType<Remorque>(FindObjectsInactive.Include);
            if (!menu) menu = FindAnyObjectByType<MenuVente>(FindObjectsInactive.Include);
            bool sansMenu = !menu && AvecFicheDeVente;
            if (!remorque || sansMenu)
                Debug.LogWarning($"Ranch : {name} n'a pas trouvé {(!remorque ? "la remorque " : "")}" +
                                 $"{(sansMenu ? "la fiche de vente" : "")} dans la scène.", this);
        }

        // ───── son enclos de vente (EnclosVente, 2026-11-10 ; d'abord le boucher, puis tous les acheteurs : l'abattoir) : avec un enclos à
        // moins de 50 m, il ne regarde QUE les bêtes déposées dedans (le plus proche de lui : deux enclos posés chacun devant sa boutique,
        // ou un seul partagé entre deux boutiques voisines) ; sans enclos, la bête menée ou la remorque, comme avant ─────

        EnclosVente enclos;
        bool enclosCherche;

        public EnclosVente Enclos
        {
            get
            {
                if (!enclos && !enclosCherche) { enclos = EnclosVente.Pres(transform.position); enclosCherche = true; }
                return enclos;
            }
        }

        // La bête menée en priorité, sinon une de la remorque (avec un enclos : la première de l'enclos).
        public virtual Bovin BeteApportee(Mains mains)
        {
            var e = Enclos;
            if (e)
            {
                var dedans = e.Betes(mains);
                return dedans.Count > 0 ? dedans[0] : null;
            }
            if (mains.BeteMenee && APortee(mains.BeteMenee)) return mains.BeteMenee;
            if (!remorque) return null;
            foreach (var bete in remorque.Betes)
                if (bete && APortee(bete)) return bete;
            return null;
        }

        // Le tutoriel fixe le prix d'une bête (le veau : 450 € ou 650 €).
        public void ImposerPrix(Bovin bete, int prix)
        {
            beteAuPrixImpose = bete;
            prixImpose = prix;
        }

        public bool PrixEstImpose(Bovin bete) => bete && bete == beteAuPrixImpose;
        public int Prix(Bovin bete) => PrixEstImpose(bete) ? prixImpose : PrixPropose(bete);
        // Un prix imposé par le tutoriel passe outre ses exigences ; une bête qui convient à la commande en cours chez lui aussi.
        public string RefusPour(Bovin bete)
        {
            if (PrixEstImpose(bete)) return null;
            var commande = CommandesBetes.PalierPour(this);
            if (commande != null && commande.Atteint(bete)) return null;
            return Refus(bete);
        }

        bool APortee(Bovin bovin) =>
            Vector3.Distance(transform.position, bovin.transform.position) <= reglages.rayonVente;

        // Le menu de vente (appelé aussi par un dialogue : action « Ouvrir son menu de vente des bêtes ») ; rien sans bête amenée.
        public virtual void OuvrirVente(Mains mains)
        {
            if (menu && BeteApportee(mains)) menu.Ouvrir(this, mains);
        }

        // [E] (2026-11-10, d'abord le boucher, puis tous les acheteurs : l'abattoir) : s'il a un dialogue (sa fiche d'apparence en a un),
        // on lui PARLE, toujours ; la vente s'ouvre depuis le dialogue (action « Ouvrir son menu de vente des bêtes »). Sans dialogue :
        // la vente, seulement si une bête est amenée.
        public virtual string Decrire(Mains mains, out bool peutAgir)
        {
            // (2026-12-07, Benjamin : « en pleine conversation, réinteragir ouvrait la vente en même temps que le dialogue ») : un acheteur qui a
            // un dialogue passe TOUJOURS par lui ; pendant la conversation (il ne peut pas parler : PeutParler faux), [E] ne fait rien
            var dialogue = Dialogue();
            if (dialogue) { peutAgir = dialogue.PeutParler && dialogue.Proche(mains); return $"Parler à {NomAffiche}"; }   // il faut être près de lui
            var bete = BeteApportee(mains);
            peutAgir = bete;
            if (!bete) return "Apporte-moi une bête à vendre";
            return $"Montrer {bete.Nom} à {NomAffiche}";
        }

        public virtual void Interagir(Mains mains)
        {
            var dialogue = Dialogue();
            if (dialogue) { if (dialogue.PeutParler && dialogue.Proche(mains)) dialogue.Interagir(mains); }
            else OuvrirVente(mains);
        }

        // Le dialogue de sa fiche : posé tout seul sur son corps habillé (« Apparence ») la première fois. Null sans fiche ou sans dialogue.
        protected DialoguePnj Dialogue()
        {
            var apparence = GetComponentInChildren<ApparencePnj>();
            if (!apparence || !apparence.Profil || !apparence.Profil.dialogue) return null;
            return apparence.TryGetComponent(out DialoguePnj d) ? d : apparence.gameObject.AddComponent<DialoguePnj>();
        }

        // Toutes les bêtes apportées, à portée : la menée d'abord, puis celles de la remorque (le menu du boucher passe de l'une à l'autre).
        public virtual System.Collections.Generic.List<Bovin> BetesApportees(Mains mains)
        {
            var e = Enclos;
            if (e) return e.Betes(mains);
            var liste = new System.Collections.Generic.List<Bovin>();
            if (mains) foreach (var menee in mains.BetesMenees) if (APortee(menee)) liste.Add(menee);
            if (remorque)
                foreach (var bete in remorque.Betes)
                    if (bete && APortee(bete) && !liste.Contains(bete)) liste.Add(bete);
            return liste;
        }

        // Faux : il a son propre menu (le boucher, MenuBoucher), pas la fiche de vente commune.
        protected virtual bool AvecFicheDeVente => true;

        // `prixChoisi` : le prix d'un palier choisi par le joueur dans le menu du boucher (2026-11-10) ; sinon (-1) son prix habituel.
        // (2026-12-02) une bête vendue (l'acheteur, la bête encore là, le prix) ; et
        // le facteur du marché sur le prix au kilo (1 s'il n'y en a pas ; BoucleClans : le jour où les Hill livrent). L'acheteur ne sait pas
        // qui s'y inscrit.
        public static event System.Action<Acheteur, Bovin, int> BeteVendue;
        public static System.Func<Acheteur, float> FacteurMarche;
        // (2026-12-08, Docs/VentesParPalier.md) × le palier de renommée du joueur (`paliersDeVente`) : tous les acheteurs de bêtes (boucher,
        // abattoir…) paient plus cher à chaque palier
        protected float Facteur => (FacteurMarche != null ? FacteurMarche(this) : 1f) * FacteurPalier;
        protected float FacteurPalier => reglages ? reglages.PrixAuPalier(1f) : 1f;

        // `palier` : la colonne choisie dans le menu ; la commande (CommandesBetes.PalierCommande) : la bête compte pour elle.
        // `elleReste` : payée, mais encore là (à l'abattoir, l'employé la fait entrer à pied : AbattoirDirect).
        public void Vendre(Bovin bete, int prixChoisi = -1, Boucher.Palier palier = null, bool elleReste = false)
        {
            if (!bete || RefusPour(bete) != null) return;
            int prix = prixChoisi >= 0 ? prixChoisi : Prix(bete);
            var commande = palier as CommandesBetes.PalierCommande;
            if (commande != null && !commande.Atteint(bete)) commande = null;
            BeteVendue?.Invoke(this, bete, prix);
            Argent.Ajouter(prix);
            if (commande != null) CommandesBetes.Vendue(commande, bete, prix);
            // Pour le suivi de playtest : « Vente de vache », « Vente de taureau », « Vente de veau femelle »…
            string nature = bete.EstAdulte ? Genre(bete) : $"veau {(bete.SexeBete == Bovin.Sexe.Taureau ? "mâle" : "femelle")}";
            PlaytestTracker.NoterGain(prix, "Vente de " + nature);
            if (!elleReste) Destroy(bete.gameObject);
        }
    }
}
