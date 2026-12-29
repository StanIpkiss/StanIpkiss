using UnityEngine;

namespace Ranch
{
    // UNE NÉGOCIATION avec un commerçant (2026-12-16, Docs/NegociationBoucherie.md) : sa demande, ce qui compte pour lui cette fois, sa patience.
    // Seulement les règles : ni écran, ni scène (l'écran : MenuNegociation ; les réglages et la fidélité : NegociationCommercant).
    //  - Le joueur change le PRIX, le NOMBRE de bêtes et le DÉLAI. Répondre à ce qui compte pour lui, c'est bien négocier.
    //  - Son HUMEUR suit sa fidélité (2026-12-16, Benjamin : « c'est hyper facile alors qu'on est personne ») : fermé au début (peu d'essais, il
    //    reste sur son prix parce qu'il ne connaît pas le joueur, presque rien en plus), il s'ouvre ensuite : il dit ce qui le gêne, et paye plus.
    //  - Chaque refus coûte une patience ; pour un client ou un fidèle, le 1er est gratuit (sauf prix exagéré).
    //  - Plus de patience : un client ou un fidèle achète à son prix de départ, les autres disent non.
    public class Negociation
    {
        // Poids : son PROBLÈME est là (2026-12-18, Benjamin : « faut que ça reste cohérent ») ; ProblemeCommercant.Argument.
        public enum Besoin { Delai, Nombre, Prix, Poids }
        // Parti : le joueur s'est levé de la table (marchander), ou il ne veut rien aujourd'hui (Fermee).
        public enum Issue { EnCours, Accord, PrixDeDepart, Non, Parti }

        [System.Serializable]
        public struct Offre
        {
            public int prix, nombre, delai;   // delai : l'indice dans Reglages.delais
            public int poids;                 // le poids promis de chaque bête (kg)
            // (2026-12-21, CommandesCommercant) des vaches ET des taureaux, chacun son poids ; « sexes » faux : des bêtes quelconques. « prix » : par vache (ou par
            // taureau s'il ne veut que ça) ; un taureau en plus d'une commande de vaches vaut « plusTaureau » de plus.
            public bool sexes, taureauEnPlus;
            public int taureaux, poidsTaureau, plusTaureau;
            public int Vaches => nombre - taureaux;
            public int Total => prix * nombre + plusTaureau * taureaux;
        }

        public enum Franchise { Ferme, DitCeQuiLeGene, DitTout }

        [System.Serializable]
        public class Humeur
        {
            [Tooltip("Le nombre d'essais avant qu'il en ait assez.")]
            [Min(1)] public int essais = 3;
            [Tooltip("Le premier refus ne coûte pas d'essai (sauf prix exagéré).")]
            public bool premierRefusGratuit = true;
            [Tooltip("Quand il refuse : il reste sur son prix, il ne connaît pas assez le joueur ; ce qui le gêne sans chiffre, ou exactement ce qu'il veut.")]
            public Franchise franchise = Franchise.DitTout;
            [Tooltip("Ce qu'il paye au plus au-dessus de son offre ($ par bête), quand on lui donne tout ce qui compte pour lui.")]
            [Min(0)] public int plusMax = 200;
        }

        [System.Serializable]
        public class Reglages
        {
            [Tooltip("L'état du transport (%) à partir duquel il paye tout.")]
            [Range(0f, 100f)] public float transportSansPerte = 95f;
            [Tooltip("En dessous : il retire cette part de ce qui manque. 0,5 : une remorque à 80 % fait perdre 10 % du prix, à 50 % : 25 %, à 0 % : la moitié.")]
            [Range(0f, 1f)] public float transportRetenue = 0.5f;
            [Tooltip("Même avec une remorque détruite, il paye au moins le prix d'achat du veau plus tant de dollars par bête (jamais plus que le prix convenu).")]
            [Min(0)] public int transportGainMini = 100;
            [Tooltip("Les délais de livraison possibles (jours), du plus court au plus long. Sa demande est au 2e (3 jours : Benjamin, 2026-12-21).")]
            public int[] delais = { 1, 3 };
            [Tooltip("Pressé : ce qu'il enlève par bête ($) si on livre au plus tard.")]
            [Min(0)] public int moinsSiLentPresse = 150;
            [Tooltip("Pas pressé : ce qu'il enlève par bête ($) si on livre au plus tard.")]
            [Min(0)] public int moinsSiLent = 40;
            [Tooltip("Un acheteur en gros : on lui en promet moins qu'il en demande (jamais moins que son minimum) ; il enlève tant par bête ($) pour chaque bête en moins.")]
            [Min(0)] public int moinsParBeteEnMoins = 5;
            [Tooltip("Il veut plus de bêtes : il en prend jusqu'à autant de plus que sa demande, et paye son maximum quand il les a toutes (une part pour chacune).")]
            [Min(1)] public int betesEnPlusMax = 3;
            [Tooltip("Il est pressé ou ne regarde que le prix : il en prend jusqu'à autant de plus que sa demande, au même prix.")]
            [Min(0)] public int betesEnPlusAutrement = 1;
            [Tooltip("Son problème, ce sont des bêtes maigres (Besoin.Poids) : on lui promet des bêtes plus lourdes, de tant de kg en tant de kg...")]
            [Min(1)] public int poidsPalier = 20;
            [Tooltip("... chaque palier, il paye tant de plus par bête ($)...")]
            [Min(0)] public int plusParPalier = 40;
            [Tooltip("... jusqu'à tant de paliers.")]
            [Min(1)] public int paliersMax = 5;
        }

        readonly Reglages r;
        readonly Humeur h;
        readonly int marge;       // ce qu'il accepte au-dessus de son offre sans rien en échange
        readonly bool attache;    // client ou fidèle : il ne part pas
        Offre? avant;

        public Offre Demande { get; }
        public Besoin Compte { get; }
        public float PoidsMin { get; }    // chaque bête doit peser au moins ça (kg)
        public bool Contrat { get; }      // le contrat : des bêtes PAR SEMAINE, « delai » = le nombre de livraisons (ContratCommercant)
        public bool Grosse { get; }       // une grosse commande (des bêtes plus lourdes, mieux payées)
        public int Patience { get; private set; }
        public int PatienceMax => h.essais;
        public int Refus { get; private set; }
        public Issue Fin { get; private set; }
        public Offre Conclu { get; private set; }
        public string Parole { get; private set; }
        // Son dernier mot est-il un reproche (« tu ne m'écoutes pas ») ? Pour ses gestes.
        public bool Agace { get; private set; }
        // Conclu à son prix de départ : le joueur n'a rien gagné.
        public bool ASonPrix => Conclu.prix <= Demande.prix;

        public Negociation(Reglages reglages, Humeur humeur, Besoin compte, Offre demande, int marge, bool attache, string accroche, float poidsMin, bool grosse, bool contrat = false,
            int maxMarchandage = 0, bool presse = false, string parole = null, int betesMin = 0)
        {
            SaProposition = demande;
            sonBase = demande.prix;
            max = maxMarchandage;
            this.presse = presse;
            BetesMin = betesMin > 0 ? Mathf.Min(betesMin, demande.nombre) : demande.nombre;
            r = reglages;
            h = humeur;
            Compte = compte;
            PoidsMin = poidsMin;
            Grosse = grosse;
            Contrat = contrat;
            Demande = demande;
            this.marge = Mathf.Min(marge, h.plusMax);
            this.attache = attache;
            Patience = h.essais;
            if (maxMarchandage > 0) { }
            else if (contrat)
            {
                if (demande.sexes)   // (les poids et le prix d'un taureau sont sur la feuille)
                    Parole = $"{Langue.T(accroche)} {Langue.T($"Chaque semaine, il me faut <b>{CommandesCommercant.Betes(demande, false)}</b>. Je t'en donne <b>{Dollars(demande.prix)}</b> {Piece}.")}";
                else Parole = $"{Langue.T(accroche)} {Langue.T($"Il me faut <b>{demande.nombre} bêtes par semaine</b> d'au moins <b>{poidsMin:0} kg</b>, en {r.delais[demande.delai]} livraisons. Je t'en donne <b>{Dollars(demande.prix)}</b> pièce.")}";
                return;
            }
            Parole = $"{Langue.T(accroche)} {Langue.T($"Il me faut <b>{demande.nombre} bêtes</b> d'au moins <b>{poidsMin:0} kg</b> dans {r.delais[demande.delai]} jours. Je t'en donne <b>{Dollars(demande.prix)}</b> pièce.")}";
            if (Marchandage) Parole = parole ?? $"{Langue.T(accroche)} {string.Format(Langue.T("Il me faut {0}."), $"<b>{demande.nombre} {Langue.T("bêtes")}</b>")}";   // (les chiffres sont dans le tableau)
        }

        // Le moins de bêtes qu'il accepte : sa demande ; un acheteur en gros descend jusqu'à son minimum (CommandesCommercant).
        public int BetesMin { get; }

        // Les taureaux qu'il accepte : le joueur peut en échanger un contre une vache (ou l'inverse). Que des taureaux, ou que des vaches : rien à échanger.
        public bool QueDesTaureaux => Demande.sexes && Demande.Vaches == 0;
        public bool Melange => Demande.sexes && !QueDesTaureaux && (Demande.taureaux > 0 || Demande.taureauEnPlus);
        public int TaureauxMin => Mathf.Max(0, Demande.taureaux - 1);
        public int TaureauxMax => Melange ? Demande.taureaux + 1 : Demande.taureaux;

        // Les conditions du joueur, avec ce qui ne se négocie pas (les poids, l'écart entre une vache et un taureau).
        Offre Completer(Offre o)
        {
            o.sexes = Demande.sexes;
            o.taureauEnPlus = Demande.taureauEnPlus;
            o.poids = Demande.poids;
            o.poidsTaureau = Demande.poidsTaureau;
            o.plusTaureau = Demande.plusTaureau;
            o.taureaux = QueDesTaureaux ? o.nombre : Mathf.Clamp(o.taureaux, Mathf.Min(TaureauxMin, o.nombre), Mathf.Min(TaureauxMax, o.nombre));
            return o;
        }
        public string Piece => Melange ? "la vache" : "pièce";

        // Il ne veut rien aujourd'hui (le joueur est parti, les Hill l'ont livré) : rien à négocier, juste sa phrase.
        Negociation(string parole)
        {
            r = new Reglages();
            h = new Humeur();
            Fin = Issue.Parti;
            Parole = Langue.T(parole);
        }

        public static Negociation Fermee(string parole) => new Negociation(parole);

        // ───── MARCHANDER (2026-12-18, Benjamin : « sentir l'enjeu », « vraiment sentir la négociation ») ─────
        // Il fait son offre ; le joueur ACCEPTE, DEMANDE PLUS (il fait une contre-offre, en cédant de moins en moins) ou PART.
        //  - Son maximum est caché : il monte avec sa fidélité et avec son besoin (sa vitrine vide, NegociationCommercant).
        //  - Demander plus que son maximum l'agace ; trop agacé : « Va voir ailleurs », la vente est perdue.
        //  - Partir : si ta dernière demande était tenable, il te rappelle et l'accepte ; sinon, pressé (vitrine vide), il te rappelle à son
        //    maximum ; sinon il te laisse partir (repasse demain : sa vitrine sera plus vide, mais les Hill ont pu passer).
        //  - Le joueur choisit aussi LE NOMBRE DE BÊTES et LE JOUR (2026-12-18, Benjamin : « reprendre comme avant… cohérent avec ce qu'il veut ») :
        //    jamais moins de bêtes qu'il en veut, plus seulement jusqu'à ce qu'il revend (Plafond : davantage s'il est pressé) ; livrer plus tôt
        //    que lui le monte, plus tard le baisse (beaucoup s'il est pressé). Son prix et son maximum suivent ces conditions (Ecart).
        readonly int max;
        readonly bool presse;
        int concessions;
        bool rappele;
        static readonly float[] Cede = { 0.5f, 0.4f, 0.3f };
        const int PasAccord = 30;    // ta demande à moins de ça de son prix : il tope

        public bool Marchandage => max > 0;
        // Son offre du moment : les conditions de la dernière demande du joueur (au départ, les siennes), et son prix pour elles.
        public Offre SaProposition { get; private set; }
        public int SonPrix => SaProposition.prix;
        int sonBase;    // son prix ramené à ses propres conditions
        Offre taOffre;
        public int TaDemande { get; private set; }

        // Ce que ces conditions changent à son prix ($ par bête) : plus tôt, il paye plus ; plus tard, moins (pressé : beaucoup).
        public int Ecart(int nombre, int delai)
        {
            if (!Marchandage) return 0;
            int pas = presse ? r.moinsSiLentPresse : r.moinsSiLent;
            return (Demande.delai - delai) * pas - Mathf.Max(0, Demande.nombre - nombre) * r.moinsParBeteEnMoins;
        }
        public int MaxPour(int nombre, int delai) => max + Ecart(nombre, delai);
        void SonNouveauPrix(Offre conditions, int prix)
        {
            conditions.prix = prix;
            conditions = Completer(conditions);
            SaProposition = conditions;
            sonBase = prix - Ecart(conditions.nombre, conditions.delai);
        }
        public int Agacement { get; private set; }
        public int AgacementMax => h.essais + 1;
        public int MaxCache => max;
        public bool DernierPrix => Marchandage && SonPrix >= MaxPour(SaProposition.nombre, SaProposition.delai);

        static int Dizaine(float prix) => Mathf.RoundToInt(prix / 10f) * 10;

        public void DemanderPlus(Offre o)
        {
            if (Fin != Issue.EnCours || !Marchandage) return;
            Agace = false;
            // les bêtes : jamais moins que son minimum, jamais plus qu'il n'en revend (il le dit, sans s'agacer)
            if (o.nombre < BetesMin) { Parole = Langue.T($"J'en veux au moins <b>{BetesMin}</b>, pas {o.nombre}."); return; }
            if (o.nombre > Plafond)
            {
                PlafondDit = true;
                Parole = Langue.T($"{o.nombre} bêtes ? Je n'en vendrai jamais autant. <b>{Plafond}</b>, pas plus.");
                return;
            }
            int prix = o.prix, max = MaxPour(o.nombre, o.delai);
            o = Completer(o);
            // à ces conditions, son prix
            SonNouveauPrix(o, sonBase + Ecart(o.nombre, o.delai));
            if (prix <= SonPrix) { AccepterSonOffre(); return; }
            TaDemande = prix;
            taOffre = o;
            float cede = Cede[Mathf.Min(concessions, Cede.Length - 1)];
            if (prix <= max)
            {
                if (prix - SonPrix <= PasAccord || concessions >= 3)
                {
                    o.prix = prix;
                    Conclure(o);
                    Parole = Langue.T($"Tope là. <b>{Dollars(prix)}</b> {Piece}.");
                    return;
                }
                SonNouveauPrix(o, Mathf.Min(prix - 10, Dizaine(SonPrix + (prix - SonPrix) * cede)));
                concessions++;
                Parole = Langue.T(Agacement == 0 ? $"Hmm… <b>{Dollars(SonPrix)}</b>." : Agacement == 1 ? $"<b>{Dollars(SonPrix)}</b>. Et c'est déjà beaucoup."
                    : $"<b>{Dollars(SonPrix)}</b>. Ne pousse pas trop.");
                return;
            }
            bool reve = prix > max + 150;
            Agacement += reve ? 2 : 1;
            Agace = true;
            if (Agacement >= AgacementMax)
            {
                Fin = Issue.Non;
                Parole = Langue.T("Ça suffit. Va voir ailleurs.");
                return;
            }
            if (SonPrix >= max) { Parole = Langue.T($"Non. <b>{Dollars(SonPrix)}</b>, c'est mon dernier prix."); return; }
            SonNouveauPrix(o, Mathf.Min(max, Dizaine(SonPrix + (max - SonPrix) * cede)));
            concessions++;
            Parole = Langue.T(SonPrix >= max ? $"<b>{Dollars(SonPrix)}</b>. C'est mon dernier prix."
                : reve ? $"Tu rêves. <b>{Dollars(SonPrix)}</b>, pas plus." : $"Trop cher. Je peux faire <b>{Dollars(SonPrix)}</b>.");
        }

        public void Partir()
        {
            if (Fin != Issue.EnCours || !Marchandage) return;
            if (!rappele && TaDemande > 0 && TaDemande <= MaxPour(taOffre.nombre, taOffre.delai) && Agacement < AgacementMax - 1)
            {
                rappele = true;
                var o = taOffre;
                o.prix = TaDemande;
                Conclure(o);
                Parole = Langue.T($"Attends ! … Bon. <b>{Dollars(TaDemande)}</b> {Piece}, d'accord.");
                Rappele = true;
                return;
            }
            int sonMax = MaxPour(SaProposition.nombre, SaProposition.delai);
            if (!rappele && presse && SonPrix < sonMax)
            {
                rappele = true;
                SonNouveauPrix(SaProposition, sonMax);
                Parole = Langue.T($"Attends ! <b>{Dollars(sonMax)}</b>. C'est vraiment tout ce que je peux.");
                Rappele = true;
                return;
            }
            Fin = Issue.Parti;
            Parole = Langue.T("Comme tu veux. Repasse demain si tu changes d'avis.");
        }

        // Il a rappelé le joueur qui partait (pour l'écran : l'écran reste ouvert).
        public bool Rappele { get; private set; }

        // Un prix, les milliers séparés.
        public static string Dollars(int prix)
        {
            string s = prix.ToString(System.Globalization.CultureInfo.InvariantCulture);
            for (int i = s.Length - 3; i > 0; i -= 3) s = s.Insert(i, " ");
            return s + " $";
        }

        // (le délai « trop long » : seulement s'il y en a un après celui qu'il demande)
        int PlusLong => r.delais.Length - 1 > Demande.delai ? r.delais.Length - 1 : int.MaxValue;

        // Ce qu'il arrive à revendre (2026-12-17, Benjamin : « 12, ça paraît énorme ») : au-dessus, il refuse. PlafondDit : il l'a dit au joueur.
        public int Plafond => Demande.nombre + (Marchandage ? (presse ? r.betesEnPlusMax : r.betesEnPlusAutrement)
            : Compte == Besoin.Nombre ? r.betesEnPlusMax : r.betesEnPlusAutrement);
        public bool PlafondDit { get; private set; }

        // Le plus qu'il paye par bête, quand on lui donne tout ce qui compte pour lui. PrixMaxDit : il l'a dit (2026-12-17, Benjamin : « pour le
        // prix il faut qu'il dise le max pour qu'on puisse négocier ») ; seulement s'il connaît bien le joueur (DitTout).
        public int PrixMax => Compte == Besoin.Poids ? Limite(Demande.nombre, Demande.delai, PoidsMax) : Limite(Compte == Besoin.Nombre ? Demande.nombre + r.betesEnPlusMax : Demande.nombre, Compte == Besoin.Delai ? 0 : Demande.delai);
        public bool PrixMaxDit { get; private set; }

        // Le poids le plus haut qu'il paye (au-dessus, rien de plus), et les paliers d'un poids promis.
        public int PoidsMax => Demande.poids + r.poidsPalier * r.paliersMax;
        public int PoidsPalier => r.poidsPalier;
        int Paliers(int poids) => Mathf.Clamp((poids - Demande.poids) / r.poidsPalier, 0, r.paliersMax);

        // Le prix le plus haut (par bête) qu'il accepte pour ce nombre, ce délai (et ce poids promis, s'il compte pour lui).
        public int Limite(int nombre, int delai, int poids = 0)
        {
            int l = Demande.prix + marge;
            if (Compte == Besoin.Poids) return l + r.plusParPalier * Paliers(poids);
            if (Compte == Besoin.Delai) l += delai == 0 ? h.plusMax - marge : delai == PlusLong ? -r.moinsSiLentPresse : 0;
            else if (delai == PlusLong) l -= r.moinsSiLent;
            if (Compte == Besoin.Nombre) l += (h.plusMax - marge) * Mathf.Clamp(nombre - Demande.nombre, 0, r.betesEnPlusMax) / r.betesEnPlusMax;
            return l;
        }

        // Ce qu'il répond à une offre qu'il refuse, selon ce qu'il veut bien en dire.
        string Gene(Offre o, out bool exagere)
        {
            string tout = GeneExacte(o, out exagere);
            if (h.franchise == Franchise.DitTout)
            {
                if (o.prix > PrixMax) PrixMaxDit = true;
                return tout;
            }
            // (2026-12-17, Benjamin : « il peut dire qu'il reste sur son prix vu qu'il le connaît pas encore assez bien »)
            if (h.franchise == Franchise.Ferme && Compte == Besoin.Poids)
                return o.poids > Demande.poids ? "Non. Même plus lourdes, pas à ce prix-là."
                    : $"Non, je reste à <b>{Dollars(Demande.prix)}</b>. Des bêtes de {Demande.poids} kg, les Hill m'en vendent.";
            if (h.franchise == Franchise.Ferme)
                return o.prix > Demande.prix ? $"Non, je reste à <b>{Dollars(Demande.prix)}</b>. Je ne te connais <b>pas encore assez</b> pour payer plus."
                    : $"Non, je veux <b>{Demande.nombre} bêtes</b> dans {r.delais[Demande.delai]} jours. Je ne te connais <b>pas encore assez</b> pour m'arranger.";
            if (o.nombre < Demande.nombre) return "Ça ne fait <b>pas assez de bêtes</b>.";
            if (TropLong(o)) return "C'est <b>trop long</b>.";
            if (Compte == Besoin.Poids) return exagere ? "<b>Beaucoup trop cher</b>." : "Trop cher pour des bêtes de ce poids.";
            if (Compte == Besoin.Prix) return "<b>Trop cher</b>. Les Hill me les vendent moins.";
            if (exagere) return "<b>Beaucoup trop cher</b>.";
            return Compte == Besoin.Delai ? "Trop cher. Il me les faut <b>plus vite</b>." : "Trop cher. Il m'en faut <b>plus</b>.";
        }

        bool TropLong(Offre o) => o.delai == PlusLong && o.prix <= Limite(o.nombre, Demande.delai);

        string GeneExacte(Offre o, out bool exagere)
        {
            exagere = false;
            string max = $"<b>{Dollars(PrixMax)}</b>";
            if (o.nombre < Demande.nombre)
                return o.prix > PrixMax ? $"J'en veux au moins <b>{Demande.nombre}</b>, pas {o.nombre}. Et je ne paye jamais plus de {max}."
                    : $"J'en veux au moins <b>{Demande.nombre}</b>, pas {o.nombre}.";
            if (Contrat && TropLong(o)) return "<b>Une seule livraison</b> par semaine, ce n'est pas assez.";
            if (TropLong(o)) return $"<b>{r.delais[PlusLong]} jours</b>, c'est trop long.";
            switch (Compte)
            {
                case Besoin.Poids:
                    exagere = o.prix > PrixMax;
                    if (exagere) return $"Trop cher. Même pour des bêtes de {PoidsMax} kg, je ne paye pas plus de {max}.";
                    int p = Demande.poids;
                    while (p < PoidsMax && o.prix > Limite(o.nombre, o.delai, p)) p += r.poidsPalier;
                    return $"À ce prix-là, il me faut des bêtes d'au moins <b>{p} kg</b>.";
                case Besoin.Delai:
                    exagere = o.prix > PrixMax;
                    if (Contrat) return exagere ? $"Trop cher. Même en {r.delais[0]} livraisons, je ne paye pas plus de {max}." : $"À ce prix-là, il me faut <b>{r.delais[0]} livraisons</b> par semaine.";
                    return exagere ? $"Trop cher. Même livrées demain, je ne paye pas plus de {max}." : "À ce prix-là, il me les faut <b>demain</b>.";
                case Besoin.Nombre:
                    exagere = o.prix > PrixMax;
                    int deplus = 1;
                    while (deplus < r.betesEnPlusMax && o.prix > Limite(Demande.nombre + deplus, Demande.delai)) deplus++;
                    return exagere ? $"Trop cher. Même pour {Demande.nombre + r.betesEnPlusMax} bêtes, je ne paye pas plus de {max}." : $"À ce prix-là, il m'en faut <b>{Demande.nombre + deplus}</b>.";
                default:
                    return attache ? $"Trop cher. À plus de <b>{Dollars(Demande.prix + marge)}</b>, je ne peux pas."
                        : $"Trop cher. À plus de <b>{Dollars(Demande.prix + marge)}</b>, je reste chez les Hill.";
            }
        }

        bool Mieux(Offre o, Offre a) =>
            o.prix < a.prix || (Compte == Besoin.Poids && o.poids > a.poids) || (Compte == Besoin.Delai && o.delai < a.delai) || (Compte == Besoin.Nombre && o.nombre > a.nombre)
            || (a.nombre < Demande.nombre && o.nombre > a.nombre) || (a.delai == PlusLong && o.delai < a.delai);

        public void Proposer(Offre o)
        {
            if (Fin != Issue.EnCours) return;
            if (Contrat) o = Completer(o);   // (tant de taureaux, leur poids, leur prix)
            // trop de bêtes : il dit son maximum, sans que ça coûte un essai (le joueur ne pouvait pas le connaître)
            if (o.nombre > Plafond)
            {
                PlafondDit = true;
                Agace = false;
                Parole = Langue.T($"{o.nombre} bêtes ? Je n'en vendrai jamais autant. <b>{Plafond}</b>, pas plus.");
                return;
            }
            if (o.nombre >= Demande.nombre && o.prix <= Limite(o.nombre, o.delai, o.poids)) { Conclure(o); return; }
            string gene = Langue.T(Gene(o, out bool exagere)), debut = "";
            Agace = false;
            if (avant is Offre a)
            {
                Agace = !Mieux(o, a);
                if (h.franchise != Franchise.Ferme) debut = Langue.T(Agace ? "Tu ne m'écoutes pas." : "C'est mieux, mais pas assez.") + " ";
            }
            if (!h.premierRefusGratuit || avant != null || exagere) Patience--;
            Refus++;
            avant = o;
            Parole = debut + gene;
            if (Patience > 0) return;
            if (Contrat)
            {
                Fin = Issue.Non;
                Parole = Langue.T("On n'y arrive pas aujourd'hui. On en reparle demain.");
            }
            else if (attache)
            {
                Fin = Issue.PrixDeDepart;
                Conclu = Demande;
                Parole = Langue.T($"Bon, on arrête là. Je te les prends à <b>{Dollars(Demande.prix)}</b>, comme je t'ai dit.");
            }
            else
            {
                Fin = Issue.Non;
                Parole = Langue.T(h.franchise == Franchise.Ferme ? "C'est non. Je ne discute pas mon prix avec quelqu'un que je connais à peine." : "Ça suffit. C'est non.");
            }
        }

        public void AccepterSonOffre()
        {
            if (Fin != Issue.EnCours) return;
            var o = SaProposition;   // (marchander : ses conditions et son prix du moment)
            o.poids = Demande.poids;
            Conclure(o);
        }

        void Conclure(Offre o)
        {
            Fin = Issue.Accord;
            Conclu = o;
            Agace = false;
            if (Contrat) { Parole = Langue.T("Ça marche. Je signe."); return; }
            if (Marchandage) { Parole = Langue.T("Marché conclu."); return; }
            Parole = Langue.T(Refus == 0 && !ASonPrix && h.franchise != Franchise.Ferme ? "Toi, tu m'as compris. Ça marche." : "Ça marche.");
        }

        public string Resume => Marchandage ? $"MARCHANDER : {(Demande.sexes ? CommandesCommercant.Betes(Demande, true) : $"{Demande.nombre} bêtes d'au moins {PoidsMin:0} kg")}, son offre {Demande.prix} $, son maximum caché {max} $ ({(presse ? "pressé, il rappelle" : "pas pressé")}), au plus {Plafond} bêtes, livrer un cran plus tôt/tard ±{Mathf.Abs(Ecart(Demande.nombre, Demande.delai - 1))} $, {AgacementMax} d'agacement avant qu'il parte" : $"{(Contrat ? "PAR SEMAINE, " : "")}{(Grosse ? "GROSSE COMMANDE, " : "")}il tient au {Compte} ; demande {Demande.nombre} bêtes d'au moins {PoidsMin:0} kg (au plus {Plafond}) à {Demande.prix} $ (délai {Demande.delai}), marge {marge} $, {h.essais} essais, {h.franchise}, au plus +{h.plusMax} $, " +
                                $"limite au plus vite {Limite(Demande.nombre, 0)} $, avec {r.betesEnPlusMax} bêtes de plus {Limite(Demande.nombre + r.betesEnPlusMax, Demande.delai)} $";
    }
}
