using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // LA MANGEOIRE DES CROISEMENTS (prototype du 2026-12-30, Docs/Croisement.md) : tout se fait à la fourche (Fourche), rien ne se clique. Une fourchée de deux
    // nourritures prises dans les grosses bottes, puis on MÉLANGE en retournant le foin, comme dans le bac à compost : chaque coup compte. Bien mélangé,
    // le couple de l'enclos vient manger tout seul (EnclosCroisement).
    // Regardée, elle s'ouvre : son interaction (InteractionMangeoire) apparaît dans son creux. Le bac est un Ratelier réservé à ces deux bêtes (BovinRace).
    public class MangeoireMelange : MonoBehaviour, IInteractif
    {
        [SerializeField] Ratelier bac;
        [SerializeField] EnclosCroisement enclos;
        [Tooltip("Ce que le mélange vaut pour leur faim.")]
        [SerializeField] Nourriture nourriture;
        [Header("Ce qu'on y verse")]
        [Tooltip("Le milieu du fond du bac.")]
        [SerializeField] Transform fond;
        [Tooltip("Ce qu'une fourchée remplit du bac (1 : jusqu'en haut).")]
        [SerializeField, Range(0.1f, 0.5f)] float partDUneFourchee = 0.34f;
        [Tooltip("Où est le nom des grosses bottes, sur leur support.")]
        [SerializeField] Vector3 placeDuNom = new Vector3(0f, 1.95f, -0.72f);
        [Tooltip("Les grosses bottes à moins de tant de mètres sont pour elle.")]
        [SerializeField, Min(1f)] float bottesAutour = 14f;
        [Tooltip("À combien de mètres, en la regardant, son interaction s'ouvre.")]
        [SerializeField, Min(1f)] float distanceDuRegard = 3.4f;

        const float Kilos = 40f;   // (une mangeoire pleine : ce que contient le bac, pour leur faim)

        static readonly List<MangeoireMelange> toutes = new List<MangeoireMelange>();

        // Celle de cet enclos (null : il n'en a pas).
        public static MangeoireMelange De(Paturage p)
        {
            if (p) foreach (var m in toutes) if (m.enclos.Paturage == p) return m;
            return null;
        }

        public EnclosCroisement Enclos => enclos;
        // Encore à manger.
        public bool Pleine => resteVache + resteTaureau > 0f;
        public float PartRestante => verse > 0f ? (resteVache + resteTaureau) / verse : 0f;

        // Une fourchée versée dedans.
        class Fourchee
        {
            public int ingredient;
            public float kilos;
            public CoucheFoin couche;
        }

        readonly List<Fourchee> versees = new List<Fourchee>();
        bool Dedans(int i) => versees.Exists(v => v.ingredient == i);
        float verse, resteVache, resteTaureau;
        Bovin aMangeElle, aMangeLui;

        void OnEnable()
        {
            toutes.Add(this);
            bac.Reserve = Attend;
        }

        void OnDisable() => toutes.Remove(this);

        // C'est mélangé et elles sont là : ce qui est dedans est pour elles, jusqu'au croisement.
        bool servi;

        // ───── Les grosses bottes d'à côté : ce que le joueur a, et leur nom, coché quand elle est dans la mangeoire ─────

        readonly List<(SupportFoin support, int ingredient, EtiquetteBotte nom)> bottes = new List<(SupportFoin, int, EtiquetteBotte)>();

        void Start()
        {
            foreach (var s in FindObjectsByType<SupportFoin>(FindObjectsSortMode.None))
            {
                int i = IngredientDe(s.Foin);
                if (i >= 0 && (s.transform.position - transform.position).magnitude < bottesAutour)
                    bottes.Add((s, i, new EtiquetteBotte(s.transform, placeDuNom, Langue.T(enclos.Reglages.ingredients[i].nom))));
            }
        }

        int IngredientDe(Nourriture n) => n ? System.Array.FindIndex(enclos.Reglages.ingredients, x => x.nourriture == n) : -1;

        // ───── La fourche (Fourche) : une fourchée de deux nourritures, puis on mélange ─────

        // Celle que ce regard désigne : tout son volume compte.
        public static MangeoireMelange Visee(Ray regard, float portee, out float distance)
        {
            MangeoireMelange mieux = null;
            distance = portee;
            foreach (var m in toutes)
            {
                var local = new Ray(m.transform.InverseTransformPoint(regard.origin), m.transform.InverseTransformDirection(regard.direction));
                var volume = new Bounds(new Vector3(0f, 0.62f, 0f), new Vector3(2.7f, 1.24f, 0.9f));
                if (!volume.IntersectRay(local, out float d) || d >= distance) continue;
                distance = d;
                mieux = m;
            }
            return mieux;
        }

        const float DemiLongueur = 0.85f;

        // À quelle distance est son milieu, à plat (m).
        public float Distance(Vector3 monde)
        {
            Vector3 l = transform.InverseTransformPoint(monde);
            return new Vector2(Mathf.Max(0f, Mathf.Abs(l.x) - DemiLongueur), l.z).magnitude;
        }

        public Vector3 OuVerser(Ray regard) =>
            OuVerser(new Plane(Vector3.up, fond.position + Vector3.up * 0.2f).Raycast(regard, out float d) ? regard.GetPoint(Mathf.Min(d, 4f)) : regard.GetPoint(1.5f));

        // Ce point, ramené sur le foin du bac.
        public Vector3 OuVerser(Vector3 p)
        {
            Vector3 l = fond.InverseTransformPoint(p);
            l.x = Mathf.Clamp(l.x, -DemiLongueur, DemiLongueur);
            return fond.TransformPoint(new Vector3(l.x, Dessus(l.x, 0f), -0.08f));   // (un peu vers le joueur : les dents ne touchent pas le fond)
        }

        float Dessus(float x, float z)
        {
            float y = 0.02f;
            foreach (var v in versees) if (v.couche) y += v.couche.Epaisseur(x, z);
            return y;
        }

        // Pas encore dedans, et il reste une place.
        public bool PeutRecevoir(Nourriture n)
        {
            int i = IngredientDe(n);
            return i >= 0 && !servi && versees.Count < 2 && !Dedans(i);
        }

        // Une fourchée versée là (fourchee : sa paille, qui tombe et reste). Rend ce qui est entré : tout.
        public float Recevoir(Lot charge, FormePaille fourchee, Vector3 ou, Quaternion retournee)
        {
            if (!PeutRecevoir(charge.nourriture)) return 0f;
            int i = IngredientDe(charge.nourriture);
            var v = new Fourchee { ingredient = i, kilos = charge.quantite };
            if (fourchee) v.couche = CoucheFoin.Verser(fond, fourchee, retournee, fond.InverseTransformPoint(ou).x, 1f, partDUneFourchee, partDUneFourchee * (versees.Count + 1), Dessus);
            versees.Add(v);
            FaireVolerLesBrins(ou, i);
            enclos.Noter($"versé à la fourche : {Noms()}");
            return charge.quantite;
        }

        // Une seule nourriture dedans et il change d'avis : la fourche vide la reprend (elle se remet dans sa botte).
        public bool PeutReprendre => !servi && versees.Count == 1;

        public Nourriture Reprendre(out float kilos)
        {
            kilos = 0f;
            if (!PeutReprendre) return null;
            var v = versees[0];
            versees.Clear();
            if (v.couche) Destroy(v.couche.gameObject);
            kilos = v.kilos;
            enclos.Noter("repris à la fourche ; la mangeoire est vide");
            return enclos.Reglages.ingredients[v.ingredient].nourriture;
        }

        // Déjà dedans, ou il y en a déjà deux : un son de refus.
        public void Refuser(Nourriture n)
        {
            if (servi) return;
            if (interaction) interaction.Refuser();
            SonsInterface.Sons.commun.refus.Jouer();
        }

        // ───── Mélanger : tant de coups de fourche, où qu'on pique ─────

        int coupsDonnes;
        bool aTeindre;
        int CoupsVoulus => Mathf.Max(1, enclos.Reglages.coupsPourMelanger);
        // De 0 à 1.
        float Melange => Mathf.Clamp01(coupsDonnes / (float)CoupsVoulus);
        bool BienMelange => versees.Count == 2 && coupsDonnes >= CoupsVoulus;

        public bool PeutMelanger => !servi && versees.Count == 2 && !BienMelange;

        public void Retourner(Vector3 ou)
        {
            if (!PeutMelanger) return;
            coupsDonnes++;
            aTeindre = true;
            foreach (var v in versees) FaireVolerLesBrins(ou, v.ingredient);
            if (interaction) interaction.Coup();
            enclos.Noter(BienMelange ? $"bien mélangé : {Noms()}" : $"mélangé : {coupsDonnes} coups sur {CoupsVoulus}");
        }

        // Ce que la fourche soulève en mélangeant : ce qui est au-dessus.
        public Nourriture Soulevee(Vector3 ou) => versees.Count > 0 ? enclos.Reglages.ingredients[versees[versees.Count - 1].ingredient].nourriture : null;

        // Les brins des deux nourritures se mêlent un peu plus à chaque coup.
        void TeindreLeMelange()
        {
            if (!aTeindre || versees.Count < 2) return;
            aTeindre = false;
            for (int k = 0; k < 2; k++)
            {
                if (!versees[k].couche) continue;
                Color mienne = FormePaille.Teinte(enclos.Reglages.ingredients[versees[k].ingredient].nourriture), autre = FormePaille.Teinte(enclos.Reglages.ingredients[versees[1 - k].ingredient].nourriture);
                if (!versees[k].couche.Meler(mienne, autre, Melange)) aTeindre = true;
            }
        }

        // Visée : la fourche fait elle-même son geste, il n'y a rien à faire avec [E].
        public string Decrire(Mains mains, out bool peutAgir)
        {
            var yeux = mains.CameraJoueur;
            peutAgir = yeux && mains.Inventaire && mains.Inventaire.EnMain is Fourche fourche && fourche.MelangeVise(new Ray(yeux.position, yeux.forward));
            return peutAgir ? "Mangeoire" : null;
        }

        public void Interagir(Mains mains) { }

        ParticleSystem poussiere;

        // La vache pleine, et les races déjà nées une fois.
        Bovin mere;
        readonly HashSet<RaceBovin> decouvertes = new HashSet<RaceBovin>();

        void Update()
        {
            enclos.Couple(out var vache, out var taureau);
            if (!servi && BienMelange && enclos.CouplePret(out _, out _) && CeQueCaDonne(vache, taureau) is RaceBovin donne && donne) Servir(donne);
            foreach (var b in bottes) if (b.support) b.nom.Cochee = Dedans(b.ingredient);
            SuivreLeRegard(vache, taureau);
            TeindreLeMelange();
            SuivreLesFourchees();
        }

        // ───── Ce qu'on voit en la regardant ─────

        InteractionMangeoire interaction;
        Camera vue;
        float regardee = -10f;
        readonly List<IngredientMelange> montrees = new List<IngredientMelange>();

        // La vache pleine de ce mélange est toujours dans l'enclos.
        bool AttendUnVeau => mere && mere.Paturage == enclos.Paturage;

        void SuivreLeRegard(Bovin vache, Bovin taureau)
        {
            if (!vue) vue = Camera.main;
            if (!vue) return;
            if (Visee(new Ray(vue.transform.position, vue.transform.forward), distanceDuRegard, out _) == this) regardee = Time.time;
            // (un coup d'œil à côté ne la ferme pas ; le mélange fini, plus rien jusqu'à la naissance, sauf s'il manque une bête ou qu'une ne peut pas : on dit laquelle)
            bool fini = AttendUnVeau || servi || (BienMelange && Peuvent(vache, taureau));
            bool ouverte = Time.time - regardee < 0.35f && !fini;
            if (ouverte && !interaction) interaction = InteractionMangeoire.Creer(transform);
            if (!interaction) return;
            interaction.Ouvrir(ouverte);
            if (!ouverte) return;
            montrees.Clear();
            foreach (var v in versees) montrees.Add(enclos.Reglages.ingredients[v.ingredient]);
            interaction.Remplir(Parent(vache, "Vache"), Parent(taureau, "Taureau"), montrees, PeutMelanger, coupsDonnes > 0);
        }

        static InteractionMangeoire.Parent Parent(Bovin b, string genre)
        {
            string pas = Empeche(b);
            return new InteractionMangeoire.Parent { race = b ? b.Race : null, genre = genre, etat = pas ?? genre, empeche = pas != null };
        }

        // ───── Naître ─────

        // La vache est pleine : la mangeoire est prête pour un autre mélange.
        public void Attendre(Bovin vache)
        {
            mere = vache;
            Oublier();
        }

        public void Naissance(Bovin saMere)
        {
            if (saMere == mere) mere = null;
        }

        // Une race qu'on voit pour la première fois : des brins volent autour du veau.
        public void Decouvrir(RaceBovin race, Vector3 ou)
        {
            if (!race.croisee || !decouvertes.Add(race)) return;
            for (int i = 0; i < enclos.Reglages.ingredients.Length; i++) FaireVolerLesBrins(ou + Vector3.up * 0.4f, i, 30);
        }

        static string Empeche(Bovin b)
        {
            if (!b) return null;
            string etat = b.EtatPourCroiser(out bool prete);
            return prete ? null : etat;
        }

        static bool Peuvent(Bovin vache, Bovin taureau) => vache && taureau && Empeche(vache) == null && Empeche(taureau) == null;

        // Le veau de ce couple avec ce qui est dedans (null : pas encore, ou ces deux-là ne donnent rien).
        RaceBovin CeQueCaDonne(Bovin vache, Bovin taureau) => Peuvent(vache, taureau) ? enclos.Reglages.Croiser(vache.Race, taureau.Race, enclos.Reglages.Paire(Ingredients())) : null;

        List<int> Ingredients() => versees.ConvertAll(v => v.ingredient);

        string Noms()
        {
            var noms = versees.ConvertAll(v => enclos.Reglages.ingredients[v.ingredient].nom);
            return noms.Count > 0 ? string.Join(" + ", noms) : "rien";
        }

        // Elles viennent manger.
        void Servir(RaceBovin donne)
        {
            enclos.Noter($"elles viennent manger : {Noms()} → {donne.nom}");
            servi = true;
            verse = bac.Deposer(nourriture, Kilos / Mathf.Max(0.01f, nourriture.encombrement), 0f);
            resteVache = resteTaureau = verse / 2f;
        }

        // ───── Manger ─────

        // C'est pour elle, et il lui en reste. (Les deux sont là, lâchées : l'une n'entame pas le repas sans l'autre.)
        public bool Attend(Bovin bete) => Pleine && enclos.CouplePret(out var vache, out var taureau)
            && ((bete == vache && resteVache > 0f) || (bete == taureau && resteTaureau > 0f));

        // Ce qu'elle vient de manger (kg).
        public float Manger(Bovin bete, float secondes)
        {
            if (!Attend(bete)) return 0f;
            float bouchee = verse / 2f / enclos.Reglages.secondesRepas * secondes;
            if (bete.SexeBete == Bovin.Sexe.Vache)
            {
                bouchee = Mathf.Min(bouchee, resteVache);
                resteVache -= bouchee;
                aMangeElle = bete;
            }
            else
            {
                bouchee = Mathf.Min(bouchee, resteTaureau);
                resteTaureau -= bouchee;
                aMangeLui = bete;
            }
            if (Pleine) bac.Retirer(bouchee);
            else
            {
                bac.Retirer(float.MaxValue);
                enclos.Noter($"{aMangeElle.Nom} et {aMangeLui.Nom} ont tout mangé");
            }
            return bouchee;
        }

        // Ces deux-là ont tout mangé : la race du veau (null : elles n'ont rien mangé, ou pas elles).
        public RaceBovin CeQuiVaNaitre(Bovin vache, Bovin taureau) =>
            servi && !Pleine && vache && taureau && vache == aMangeElle && taureau == aMangeLui ? enclos.Reglages.Croiser(vache.Race, taureau.Race, enclos.Reglages.Paire(Ingredients())) : null;

        // Le croisement est fait : il en faudra un autre.
        public void Oublier()
        {
            foreach (var v in versees) if (v.couche) Destroy(v.couche.gameObject);
            versees.Clear();
            coupsDonnes = 0;
            aTeindre = false;
            servi = false;
            aMangeElle = aMangeLui = null;
        }

        // ───── Ce qu'on voit dans le bac : les fourchées comme elles sont tombées (CoucheFoin) ; elles baissent quand les bêtes mangent ─────

        void FaireVolerLesBrins(Vector3 ou, int ingredient, int combien = 14)
        {
            if (!poussiere) poussiere = bac.GetComponentInChildren<ParticleSystem>();
            if (!poussiere) return;
            poussiere.transform.SetPositionAndRotation(ou + Vector3.up * 0.2f, Quaternion.LookRotation(Vector3.up, Vector3.forward));
            poussiere.Emit(new ParticleSystem.EmitParams { startColor = enclos.Reglages.ingredients[ingredient].couleur, applyShapeToPosition = true }, combien);
        }

        void SuivreLesFourchees()
        {
            if (!servi) return;
            // (abîmé, versé depuis trop longtemps : le bac s'est vidé tout seul)
            if (Pleine && bac.Contenu.Vide && PartRestante > 0.05f)
            {
                resteVache = resteTaureau = 0f;
                Oublier();
                return;
            }
            float reste = PartRestante;
            foreach (var v in versees)
            {
                if (!v.couche) continue;
                v.couche.Manger(v.couche.Quantite - reste);
                if (reste <= 0.01f) v.couche.gameObject.SetActive(false);
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Repartir() => toutes.Clear();
    }
}
