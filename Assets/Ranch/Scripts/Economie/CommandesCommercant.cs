using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // CE QU'IL AIME COMMANDER (2026-12-21, Benjamin : « un nombre de taureaux et un nombre de vaches… le poids aussi », « que le joueur il puisse le faire, faut pas
    // que ça soit random », « un juste milieu entre ce qu'on peut livrer et un peu de défi », « chaque commerçant a plus une demande en particulier qu'un autre »).
    // Posé sur le commerçant, à côté de NegociationCommercant ; sans lui : des bêtes quelconques, comme avant. Les valeurs ici sont celles de SAM : de belles vaches.
    //  - TRANQUILLE : un peu moins que ce que le joueur a de prêt ; JUSTE : une ou deux de plus, que ses jeunes auront le temps de devenir ; AMBITIEUSE : une de plus que
    //    ce qu'il pourra avoir (en acheter une), mieux payée. Jamais deux ambitieuses de suite ; après une livraison ratée : tranquille.
    //  - Ce qu'il ne pourrait pas tenir n'est jamais tiré.
    //  - EN GROS (2026-12-21, le supermarché) : une PART de tout son troupeau, et un MINIMUM que le jeu n'adapte pas (« s'il n'a pas les bêtes, il n'a pas les bêtes ») :
    //    l'habituelle la moitié (10 au moins), la promotion les trois quarts (14 au moins), le rayon vide 10. « Il faudrait quand même qu'il ait du stock. »
    public class CommandesCommercant : MonoBehaviour
    {
        public enum Genre { Vaches, VachesEtTaureau, VachesTaureauEnPlus, Taureaux }
        public enum Sorte { Tranquille, Juste, Ambitieuse }

        [System.Serializable]
        public class Commande
        {
            public string nom = "";
            public Genre genre;
            [Tooltip("Plus c'est haut, plus il la demande souvent (sa spécialité a le plus grand).")]
            [Min(0f)] public float frequence = 1f;
            [Tooltip("Sa vitrine est vide : tant de fois plus souvent.")]
            [Min(0f)] public float siVitrineVide = 1f;
            [Min(0)] public int poidsVache = 500, poidsTaureau = 600;
            [Tooltip("En plus de son prix habituel ($ par bête).")]
            public int enPlus;
            [Tooltip("Le délai demandé : 0 le plus court (demain), 1 le suivant (3 jours).")]
            [Range(0, 1)] public int delai = 1;
            [Tooltip("À partir de quel niveau de fidélité (0 : tout de suite).")]
            [Range(0, 3)] public int niveau;
            [Tooltip("Ce qu'il dit d'abord. Vide : ce que lui inspire sa vitrine.")]
            public string accroche = "";
            [Header("En gros (0 : pas en gros)")]
            [Tooltip("Le moins de bêtes qu'il accepte, que le joueur les ait ou non.")]
            [Min(0)] public int minimum;
            [Tooltip("La part du troupeau du joueur qu'il demande (0 : toujours son minimum).")]
            [Range(0f, 1f)] public float part;
            [Tooltip("Seulement quand son rayon est vide.")]
            public bool seulementVide;
        }

        // Le supermarché (chiffres validés par Benjamin le 2026-12-21).
        public void RemplirPourLeSupermarche() => commandes = new List<Commande>
        {
            new Commande { nom = "Habituelle (10 au moins)", frequence = 60f, minimum = 10, part = 0.5f, accroche = "J'ai mes rayons à remplir." },
            new Commande { nom = "Promotion (14 au moins)", frequence = 25f, minimum = 14, part = 0.75f, enPlus = 100, accroche = "J'ai une grosse promotion ce week-end." },
            new Commande { nom = "Rayon vide (10)", frequence = 150f, minimum = 10, enPlus = 150, seulementVide = true, accroche = "Mon rayon viande est vide." },
        };
        // (le contrat : ContratCommercant) il distingue les vaches et les taureaux ; un acheteur en gros, non
        public bool ParSexe => !EnGros;
        public int PlusParTaureau => plusParTaureau;
        bool EnGros => commandes.Exists(k => k.minimum > 0);
        // Le moins de bêtes de sa dernière commande (0 : ce qu'il demande).
        public int Minimum { get; private set; }

        [SerializeField] List<Commande> commandes = new List<Commande>
        {
            new Commande { nom = "Belles vaches (550 kg)", genre = Genre.Vaches, frequence = 30f, poidsVache = 550, enPlus = 250, accroche = "Mes clients veulent des bêtes bien nourries." },
            new Commande { nom = "Vaches (500 kg)", genre = Genre.Vaches, frequence = 15f },
            new Commande { nom = "Vaches et un taureau", genre = Genre.VachesEtTaureau, frequence = 30f },
            new Commande { nom = "Vaches, un taureau en plus si tu veux", genre = Genre.VachesTaureauEnPlus, frequence = 12f },
            new Commande { nom = "Vaches pour demain", genre = Genre.Vaches, frequence = 6f, siVitrineVide = 4f, enPlus = 200, delai = 0 },
            new Commande { nom = "Taureaux", genre = Genre.Taureaux, frequence = 10f, niveau = 1 },
        };
        [Tooltip("Un taureau vaut tant de plus qu'une vache ($).")]
        [Min(0)] [SerializeField] int plusParTaureau = 600;
        [Tooltip("Une commande ambitieuse est payée tant de plus par bête ($).")]
        [Min(0)] [SerializeField] int plusSiAmbitieuse = 100;
        [Tooltip("Tranquille, juste, ambitieuse : à quelle fréquence.")]
        [SerializeField] Vector3 frequenceSortes = new Vector3(3f, 2f, 1f);
        [Tooltip("Tranquille : la part de ses bêtes prêtes qu'il demande (de X à Y).")]
        [SerializeField] Vector2 partTranquille = new Vector2(0.6f, 0.85f);

        public IReadOnlyList<Commande> Toutes => commandes;
        public Commande Derniere { get; private set; }
        public Sorte DerniereSorte { get; private set; }
        public int Forcee { get; set; } = -1;   // l'essai : celle-ci, la prochaine fois

        // Sa prochaine commande. « prix » : son prix habituel. « manque » : les bêtes que le joueur peut promettre sans les avoir encore (ambitieuse : une).
        public Negociation.Offre Choisir(NegociationCommercant c, int prix, int max, int urgence, bool apresRatee, out string accroche, out int manque)
        {
            Minimum = 0;
            if (EnGros) { manque = 0; return ChoisirEnGros(c, prix, urgence, apresRatee, out accroche); }
            var sorte = Tirer(apresRatee);
            Commande choisie = null;
            int vaches = 0, taureaux = 0;
            if (Forcee >= 0 && Forcee < commandes.Count)
            {
                choisie = commandes[Forcee];
                if (!Compter(c, choisie, sorte, max, out vaches, out taureaux) && !Compter(c, choisie, sorte = Sorte.Tranquille, max, out vaches, out taureaux) && !Compter(c, choisie, sorte = Sorte.Juste, max, out vaches, out taureaux))
                {
                    sorte = Sorte.Ambitieuse;
                    vaches = choisie.genre == Genre.Taureaux ? 0 : 2;
                    taureaux = choisie.genre == Genre.Taureaux || choisie.genre == Genre.VachesEtTaureau ? 1 : 0;
                }
                Forcee = -1;
            }
            // la sorte tirée ; rien de possible : une plus facile ; toujours rien : une plus dure
            foreach (var essai in new[] { sorte, Sorte.Tranquille, Sorte.Juste, Sorte.Ambitieuse })
            {
                if (choisie != null) break;
                var possibles = new List<(Commande k, int v, int t, float f)>();
                float total = 0f;
                foreach (var k in commandes)
                {
                    if (c.Niveau < k.niveau || !Compter(c, k, essai, max, out int v, out int t)) continue;
                    float f = k.frequence * (urgence >= 2 ? k.siVitrineVide : 1f) * (k == Derniere ? 0.3f : 1f);
                    if (f <= 0f) continue;
                    possibles.Add((k, v, t, f));
                    total += f;
                }
                float tire = Random.value * total;
                foreach (var p in possibles)
                {
                    tire -= p.f;
                    choisie = p.k; vaches = p.v; taureaux = p.t; sorte = essai;
                    if (tire <= 0f) break;
                }
            }
            // aucune bête qui aille, même plus tard : une seule vache, le temps d'en élever ou d'en acheter une
            if (choisie == null)
            {
                sorte = Sorte.Ambitieuse;
                vaches = 1;
                foreach (var k in commandes) if (k.genre == Genre.Vaches && k.delai > 0 && (choisie == null || k.poidsVache < choisie.poidsVache)) choisie = k;
                if (choisie == null) choisie = new Commande();
            }
            // (le maximum de sa fidélité a pu ramener la commande à ce qui est déjà prêt : elle est tranquille)
            if (Manquent(c, vaches, taureaux, choisie, 0f) == 0) sorte = Sorte.Tranquille;
            Derniere = choisie;
            DerniereSorte = sorte;
            manque = sorte == Sorte.Ambitieuse ? Mathf.Max(1, Manquent(c, vaches, taureaux, choisie, c.MinutesPour(choisie.delai))) : 0;
            accroche = choisie.accroche;
            bool seulementTaureaux = vaches == 0;
            return new Negociation.Offre
            {
                sexes = true, nombre = vaches + taureaux, taureaux = taureaux, delai = choisie.delai, poids = choisie.poidsVache, poidsTaureau = choisie.poidsTaureau,
                prix = prix + choisie.enPlus + (sorte == Sorte.Ambitieuse ? plusSiAmbitieuse : 0) + (seulementTaureaux ? plusParTaureau : 0),
                plusTaureau = seulementTaureaux ? 0 : plusParTaureau, taureauEnPlus = choisie.genre == Genre.VachesTaureauEnPlus,
            };
        }

        Negociation.Offre ChoisirEnGros(NegociationCommercant c, int prix, int urgence, bool apresRatee, out string accroche)
        {
            Commande choisie = Forcee >= 0 && Forcee < commandes.Count ? commandes[Forcee] : null;
            Forcee = -1;
            if (choisie == null)
            {
                // (après une livraison ratée : la première, l'habituelle ; jamais deux promotions de suite)
                float total = 0f;
                float Poids(Commande k) => k.minimum <= 0 || c.Niveau < k.niveau || (k.seulementVide && urgence < 2) || (k != commandes[0] && (apresRatee || k == Derniere && !k.seulementVide)) ? 0f : k.frequence;
                foreach (var k in commandes) total += Poids(k);
                float tire = Random.value * total;
                foreach (var k in commandes)
                {
                    float p = Poids(k);
                    if (p <= 0f) continue;
                    choisie = k;
                    if ((tire -= p) <= 0f) break;
                }
                if (choisie == null) choisie = commandes[0];
            }
            Derniere = choisie;
            DerniereSorte = Sorte.Juste;
            Minimum = choisie.minimum;
            accroche = choisie.accroche;
            // (jamais plus que l'enclos ne peut en garder, avec celles qu'on peut lui proposer en plus)
            int nombre = Mathf.Clamp(Mathf.RoundToInt(c.Troupeau * choisie.part), choisie.minimum, Mathf.Max(choisie.minimum, c.PlacesEnclos - c.Regles.betesEnPlusMax));
            return new Negociation.Offre { nombre = nombre, delai = choisie.delai, poids = choisie.poidsVache, prix = prix + choisie.enPlus };
        }

        Sorte Tirer(bool apresRatee)
        {
            if (apresRatee) return Sorte.Tranquille;
            float dure = Derniere != null && DerniereSorte == Sorte.Ambitieuse ? 0f : frequenceSortes.z;
            float t = Random.value * (frequenceSortes.x + frequenceSortes.y + dure);
            return t < frequenceSortes.x ? Sorte.Tranquille : t < frequenceSortes.x + frequenceSortes.y || dure <= 0f ? Sorte.Juste : Sorte.Ambitieuse;
        }

        // Combien de vaches et de taureaux, pour cette commande et cette difficulté ; faux : pas possible avec son troupeau.
        bool Compter(NegociationCommercant c, Commande k, Sorte s, int max, out int vaches, out int taureaux)
        {
            float minutes = c.MinutesPour(k.delai);
            int va = c.PretesDe(Bovin.Sexe.Vache, 0f, k.poidsVache), vb = c.PretesDe(Bovin.Sexe.Vache, minutes, k.poidsVache);
            int ta = c.PretesDe(Bovin.Sexe.Taureau, 0f, k.poidsTaureau), tb = c.PretesDe(Bovin.Sexe.Taureau, minutes, k.poidsTaureau);
            vaches = taureaux = 0;
            switch (k.genre)
            {
                case Genre.Taureaux:
                    taureaux = Mathf.Min(Combien(s, ta, tb), max);
                    return taureaux > 0 && Defi(s, taureaux, ta);
                case Genre.VachesEtTaureau:
                    // (un taureau pour deux ou trois vaches ; le défi est sur les vaches)
                    int dispo = s == Sorte.Tranquille ? ta : tb;
                    if (dispo < 1) return false;
                    vaches = Mathf.Min(Combien(s, va, vb), max - 1);
                    taureaux = Mathf.Min(dispo, vaches >= 4 && max - vaches >= 2 ? 2 : 1);
                    return vaches > 0 && Defi(s, vaches, va);
                default:
                    vaches = Mathf.Min(Combien(s, va, vb), max);
                    return vaches > 0 && Defi(s, vaches, va);
            }
        }

        // Le maximum de sa fidélité l'a ramenée à ce qui est déjà prêt : plus de défi, et il demanderait exactement tout ; une tranquille à la place.
        static bool Defi(Sorte s, int combien, int prets) => s == Sorte.Tranquille || combien > prets;

        // « prets » aujourd'hui, « bientot » à la date de livraison (jeunes et bêtes qui grossissent compris).
        int Combien(Sorte s, int prets, int bientot) => s switch
        {
            Sorte.Tranquille => prets <= 1 ? prets : Mathf.Clamp(Mathf.RoundToInt(prets * Random.Range(partTranquille.x, partTranquille.y)), 1, prets - 1),
            Sorte.Juste => bientot > prets ? Mathf.Min(bientot, prets + Random.Range(1, 3)) : 0,
            _ => bientot > 0 ? bientot + 1 : 0,
        };

        static int Manquent(NegociationCommercant c, int vaches, int taureaux, Commande k, float minutes) =>
            Mathf.Max(0, vaches - c.PretesDe(Bovin.Sexe.Vache, minutes, k.poidsVache)) + Mathf.Max(0, taureaux - c.PretesDe(Bovin.Sexe.Taureau, minutes, k.poidsTaureau));

        // ───── Le dire ─────

        // « 2 vaches et 1 taureau », avec le poids (« d'au moins 500 kg ») si on veut.
        public static string Betes(Negociation.Offre o, bool avecPoids)
        {
            string Un(int n, string seul, string plusieurs, int poids)
            {
                string mot = $"{n} {Langue.T(n > 1 ? plusieurs : seul)}";
                return avecPoids ? $"{mot} {string.Format(Langue.T("d'au moins {0} kg"), poids)}" : mot;
            }
            if (o.taureaux == 0) return Un(o.nombre, "vache", "vaches", o.poids);
            string t = Un(o.taureaux, "taureau", "taureaux", o.poidsTaureau);
            return o.Vaches == 0 ? t : $"{Un(o.Vaches, "vache", "vaches", o.poids)} {Langue.T("et")} {t}";
        }

        // Une phrase courte : les poids, le jour et les prix sont dans le tableau de l'écran (MenuNegociation).
        public static string Parole(Negociation.Offre o, string accroche)
        {
            string s = $"{Langue.T(accroche)} {string.Format(Langue.T("Il me faut {0}."), $"<b>{Betes(o, false)}</b>")}";
            return o.taureauEnPlus ? $"{s} {Langue.T("Et un taureau, si tu en as un.")}" : s;
        }
    }
}
