using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // FAIRE DESCENDRE ET MONTER LES BÊTES du van (2026-12-17, Benjamin : « une action qui les fait toutes descendre et une action pour faire descendre
    // une bête qu'on choisit »). Le bouton à l'intérieur (BoutonVan), [E] : sa colonne a « Faire descendre toutes les bêtes », puis chaque
    // bête par son nom et son poids (un cerne jaune sous elle). La porte, c'est le JOUEUR qui l'ouvre (2026-12-20) : fermée, les lignes sont grisées.
    //  - CHEZ UN COMMERÇANT (2026-12-20, Benjamin : « automatiquement, les bêtes, elles vont dans l'enclos ») : garée devant son enclos (QuaiLivraison), ou près de
    //    lui s'il attend une livraison : elles descendent UNE PAR UNE, la caisse se soulève, et chacune va seule dans l'enclos.
    //  - Toutes : celles de l'arrière d'abord, les files l'une après l'autre ; elles suivent TOUTES le joueur
    //    (« faut qu'elles puissent toujours me suivre quand je les fais descendre »), en dégageant d'abord la rampe.
    //  - Une : elle descend et suit le joueur. Celles qui sont derrière elle sortent, la laissent passer, puis remontent seules.
    public partial class Remorque
    {
        [Header("Faire descendre les bêtes")]
        [Tooltip("Temps entre le départ de deux files (s) : elles ne se marchent pas dessus en bas.")]
        [SerializeField, Min(0f)] float decalageFiles = 1.2f;

        // Une descente est en cours (les bêtes sortent, ou remontent) : rien d'autre à demander.
        public bool EnDescente { get; private set; }

        // ───── À quai (QuaiLivraison, 2026-12-17) : elles descendent droit dans l'enclos ─────
        public QuaiLivraison Quai { get; set; }
        public Vector3 PointArriere => porte ? porte.position : transform.position;
        static readonly List<Remorque> toutes = new List<Remorque>();
        public static List<Remorque> Toutes => toutes;
        void OnEnable() => toutes.Add(this);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void OublierToutes() => toutes.Clear();

        // Une fois en bas : à quai, dans l'enclos (s'il a de la place) ; sinon elle suit le joueur, « attente » d'abord si la rampe doit se vider.
        void EnBas(Bovin sortie, Vector3? attente, float cote = 0f)
        {
            var enclos = EnclosDArrivee;
            // (au grand abattoir, seulement celle qu'un commerçant prendrait : AbattoirAccueil)
            if (enclos && (QuaiDuPnj || (enclos.APlacePour(sortie) && (!AbattoirCentral.De(enclos) || sortie.Pour)))) sortie.AllerDansEnclos(enclos, QuaiDuPnj ? QuaiDuPnj : Quai, cote);
            else if (attente.HasValue) sortie.DegagerLaRampe(this, attente.Value);
        }

        // Un PNJ les fait toutes descendre, vers l'enclos de ce quai (même garée un peu loin de lui).
        public QuaiLivraison QuaiDuPnj { get; private set; }
        public void DescendreParPnj(QuaiLivraison quai)
        {
            if (Occupee || !PorteOuverte || NombreBetes == 0) return;
            QuaiDuPnj = quai;
            StartCoroutine(DescendreToutes(null));
        }

        const float PresDeLEnclos = 12f;
        // Où vont les bêtes qu'on descend ici : l'enclos devant lequel elle est garée ; sinon, à moins de 12 m, celui d'un commerçant qui attend sa livraison
        // (elles y entrent par le devant) ; null : elles suivent le joueur.
        public EnclosVente EnclosDArrivee
        {
            get
            {
                if (QuaiDuPnj) return QuaiDuPnj.Enclos;
                if (Quai && Quai.Enclos) return Quai.Enclos;
                foreach (var c in NegociationCommercant.Tous)
                    if (c && c.ALivrer != null && c.Enclos && c.Enclos.Distance(PointArriere) < PresDeLEnclos) return c.Enclos;
                return null;
            }
        }

        // Le commerçant ouvre sa barrière : la première attend qu'elle soit ouverte (pas plus de 12 s : elle ne reste jamais coincée).
        IEnumerator AttendreLaBarriere()
        {
            float limite = Time.time + 12f;
            var quai = QuaiDuPnj ? QuaiDuPnj : Quai;
            while (quai && !quai.Ouverte && Time.time < limite) yield return null;
        }

        // Elle quitte le plancher : la caisse, soulagée, remonte puis se calme.
        IEnumerator SoulagerQuandElleSort(Bovin b)
        {
            while (b && b.DansLeCheminDuVan && transform.InverseTransformPoint(b.transform.position).z > Charniere.z) yield return null;
            if (!b) yield break;
            float raideur = balancement * Mathf.PI * 2f / (1f + 0.35f * Remplie);
            vitesseLeve += tassementBete * Mathf.Clamp(b.Poids / 600f, 0f, 2f) * raideur;
        }

        // UNE PAR UNE : la suivante part quand celle d'avant est au sol (même file) ou sur la rampe (l'autre file).
        IEnumerator DescendreVersEnclos(Mains mains, List<int> partantes, EnclosVente enclos)
        {
            yield return AttendreLaBarriere();
            Bovin avant = null;
            int placeAvant = -1;
            foreach (int i in partantes)
            {
                while (avant && avant.DansLeCheminDuVan && (MemeCouloir(i, placeAvant) || transform.InverseTransformPoint(avant.transform.position).z > Charniere.z)) yield return null;
                var b = betes[i];
                if (!b || !b.Transportee || ChevalDerriere(i)) continue;
                avant = b;
                placeAvant = i;
                b.SortirDuVan(enclos.APlacePour(b) ? null : mains, sortie => EnBas(sortie, PointDerriere(5f, 3f)));
                StartCoroutine(SoulagerQuandElleSort(b));
            }
        }

        // ───── AU GRAND ABATTOIR (2026-12-22, Benjamin : « celles qui vont pas, elles ne rentrent pas dans l'enclos » ; pour qui : l'employé répartit, AbattoirAccueil) ─────
        AbattoirCentral AbattoirDArrivee => QuaiDuPnj ? null : AbattoirCentral.De(EnclosDArrivee);

        [Header("À l'abattoir")]
        [Tooltip("Les bêtes descendent et remontent d'autant plus vite à l'abattoir (1 : comme ailleurs).")]
        [SerializeField, Min(1f)] float allureAbattoir = 1.6f;
        [Tooltip("Temps entre le départ de deux files, et entre deux bêtes d'une même file (s).")]
        [SerializeField, Min(0f)] float decalageAbattoir = 0.6f;
        [Tooltip("Le temps que les refusées restent au parc d'attente, une fois les bonnes à leur place dans l'enclos (s).")]
        [SerializeField, Min(0f)] float pauseParc = 2.5f;
        bool presse;
        int filesEnCours;

        // Seules celles qu'un commerçant prendrait descendent, TOUTES LES FILES EN MÊME TEMPS (2026-12-23, Benjamin : « il faut que les bêtes descendent en même temps ;
        // là, il y a une action après une action en attente » : 1 min 20 pour 4 bêtes). Les refusées qui barrent le passage vont au parc d'attente, chaque file
        // dans sa rangée, les bonnes les suivent aussitôt. Les refusées ne ressortent que quand les bonnes sont à leur place, après une pause (`pauseParc` ; Benjamin :
        // « ça a pas de sens que les bêtes, elles rentrent et elles ressortent direct, il faudrait calmer le jeu »).
        IEnumerator DescendreALAbattoir(Mains mains, List<int> partantes, EnclosVente enclos, AbattoirCentral abattoir)
        {
            var pretes = partantes.FindAll(i => !ChevalDerriere(i));
            var refusees = abattoir.Repartir(pretes.ConvertAll(i => betes[i]));
            var prises = pretes.FindAll(i => !refusees.Contains(betes[i]));
            if (prises.Count == 0) yield break;
            yield return AttendreLaBarriere();
            float debut = Time.time;
            var parc = abattoir.Parc;
            presse = true;
            filesEnCours = 0;
            int rangee = 0;
            foreach (int f in Files(prises))
            {
                // celles qui sortent de cette file, l'arrière d'abord
                var sortent = pretes.FindAll(i => MemeCouloir(i, f) && (prises.Contains(i) || prises.Exists(p => MemeCouloir(i, p) && ZPlace(i) < ZPlace(p))));
                bool gene = sortent.Exists(i => !prises.Contains(i));
                if (gene && !parc) continue;   // (pas de parc : cette file reste dedans)
                if (gene) parc.Ouvert = true;
                filesEnCours++;
                StartCoroutine(ViderLaFile(mains, sortent, prises, enclos, parc, gene ? rangee++ : 0));
                yield return new WaitForSeconds(decalageAbattoir);
            }
            while (filesEnCours > 0 || BeteEnChemin) yield return null;
            if (parc) parc.Ouvert = false;
            presse = false;
            NegociationCommercant.Noter($"abattoir : {prises.Count} descendue(s), {rangee} file(s) passée(s) par le parc, en {Time.time - debut:0.0} s");
        }

        IEnumerator ViderLaFile(Mains mains, List<int> sortent, List<int> prises, EnclosVente enclos, ParcAttente parc, int rangee)
        {
            int file = sortent[0], places = sortent.FindAll(i => !prises.Contains(i)).Count;
            float cote = Mathf.Clamp(XPlace(file), -1.2f, 1.2f);
            var ecartees = new List<Bovin>();   // (les refusées, dans l'ordre de sortie : la première va au fond du parc)
            foreach (int i in sortent)
            {
                var b = betes[i];
                if (!b || !b.Transportee) continue;
                if (prises.Contains(i))
                {
                    b.SortirDuVan(enclos.APlacePour(b) ? null : mains, sortie => EnBas(sortie, PointDerriere(5f, 3f), cote));
                }
                else
                {
                    int place = Mathf.Max(0, places - 1 - ecartees.Count);
                    ecartees.Add(b);
                    b.SortirDuVan(null, sortie => sortie.AllerAuParc(this, parc, parc.Chemin(sortie.transform.position, rangee, place, cote)));
                }
                StartCoroutine(SoulagerQuandElleSort(b));
                yield return new WaitForSeconds(decalageAbattoir);
            }
            if (ecartees.Count > 0)
            {
                float limite = Time.time + 40f;
                while (Time.time < limite && (BeteEnChemin || enclos.BetesArrivent || ecartees.Exists(b => b && !b.DansLeParc))) yield return null;
                parc.Ouvert = false;
                yield return new WaitForSeconds(pauseParc);
                parc.Ouvert = true;
                ecartees.Reverse();   // (la dernière entrée ressort la première)
                foreach (var b in ecartees)
                {
                    if (!b) continue;
                    b.SortirDuParc();
                    yield return new WaitForSeconds(2f * decalageAbattoir);
                }
                Bovin avant = null;
                foreach (var b in ecartees)
                {
                    limite = Time.time + 40f;
                    while (b && !b.RevenueDuParc && Time.time < limite) yield return null;
                    while (avant && avant.DansLeCheminDuVan && !avant.MonteDansVan && Time.time < limite) yield return null;
                    if (!b) continue;
                    int libre = PlaceDuCouloir(file);
                    bool reste = libre < 0 || !PorteOuverte;
                    b.QuitterParc(reste);
                    if (reste) continue;
                    betes[libre] = b;
                    b.EntrerDansVan(this, libre);
                    avant = b;
                }
            }
            filesEnCours--;
        }

        // ───── La colonne ─────

        // Les bêtes dedans, telles que la colonne les montre. Colonne ouverte : leurs noms ne bougent plus (le poids change, et une liste qui
        // change referme la colonne).
        readonly List<Bovin> aChoisir = new List<Bovin>();
        readonly List<string> nomsAChoisir = new List<string>();
        int premiereBete = 1;   // sa ligne dans la colonne, après « toutes »
        int listees;

        void ListerBetes()
        {
            if (ChoixActions.Visible && listees == DeLArriere().Count && aChoisir.TrueForAll(b => b && b.Transportee)) return;
            aChoisir.Clear();
            nomsAChoisir.Clear();
            listees = 0;
            foreach (int i in DeLArriere())
            {
                listees++;
                aChoisir.Add(betes[i]);
                nomsAChoisir.Add($"Faire descendre {betes[i].NomEtPoids}");
            }
        }

        // Le bouton visé. (2026-12-19, Benjamin : « le bouton, il sert seulement à pouvoir descendre les bêtes ») : plus rien pour les faire monter ;
        // monter se fait sur la bête elle-même (« Choisir cette bête »), puis en l'amenant à la rampe, à pied ou à cheval (TroupeauChoisi).
        public void BoutonVise()
        {
            // la ligne d'une bête est choisie : un cerne jaune sous elle
            int ligne = ChoixActions.Visible ? ChoixActions.Choisi - premiereBete : -1;
            Cerner(ligne >= 0 && ligne < aChoisir.Count && aChoisir[ligne] ? System.Array.IndexOf(betes, aChoisir[ligne]) : -1);
        }

        public List<ActionColonne> ActionsDuBouton(Mains mains)
        {
            var liste = new List<ActionColonne>();
            if (AUnPnj || NombreBetes == 0 || mains.PouleTenue || ChevalMene(mains)) return liste;
            liste.Add(ActionToutes(mains));
            premiereBete = liste.Count;
            // (2026-12-23, Benjamin : « à l'abattoir et à l'enclos, il faudrait vraiment qu'on n'ait qu'une option, faire descendre toutes les bêtes ; après, c'est
            // le jeu qui dit ») : l'employé répartit, celles qui ne vont pas restent dedans. Ailleurs : une bête au choix aussi.
            if (AbattoirDArrivee)
            {
                aChoisir.Clear();   // (aucune à cerner)
                listees = 0;
                return liste;
            }
            // puis chacune, par son nom (aussi quand d'autres suivent déjà le joueur)
            ListerBetes();
            for (int i = 0; i < aChoisir.Count; i++)
            {
                var b = aChoisir[i];
                liste.Add(new ActionColonne { nom = nomsAChoisir[i], possible = PeutDescendre(b), raison = PorteOuverte ? null : PorteFermee, agir = () => FaireDescendre(b, mains) });
            }
            return liste;
        }

        // ───── LE BOUTON (2026-12-17, Benjamin : « ajoute un bouton à l'intérieur du van où il faut interagir avec celui-ci » ; le cadre jaune au
        // sol, refusé) : dans le coin GAUCHE de l'entrée, côté conducteur (2026-12-23, Benjamin : « quand on descend, on va de l'autre côté, c'est pas logique » ; avant : à droite), tourné vers l'arrière : on le voit dès que la porte est ouverte. ─────
        [Header("Le bouton des bêtes")]
        [Tooltip("Hauteur du bouton au-dessus du plancher (m).")]
        [SerializeField, Min(0.2f)] float hauteurBouton = 1.45f;

        BoutonVan bouton;

        void CreerBouton()
        {
            // la paroi de gauche : le bord de la file la plus à gauche
            float bord = 0f, demiFile = 0.775f;
            for (int i = 0; i < placesBetes.Length; i++)
            {
                bord = Mathf.Min(bord, XPlace(i));
                for (int j = 0; j < i; j++) if (!MemeCouloir(i, j)) demiFile = Mathf.Min(demiFile, Mathf.Abs(XPlace(i) - XPlace(j)) / 2f);
            }
            bouton = BoutonVan.Creer(this, transform, new Vector3(bord - demiFile + 0.2f, Charniere.y + hauteurBouton, Charniere.z + 0.25f), Quaternion.identity);
        }

        // (aussi dans la colonne d'une bête visée dans le van)
        public ActionColonne ActionToutes(Mains mains) => new ActionColonne
        {
            nom = "Faire descendre toutes les bêtes", possible = !AUnPnj && !Occupee && PorteOuverte, raison = PorteOuverte ? null : PorteFermee, agir = () => ToutFaireDescendre(mains),
        };

        const string PorteFermee = "porte fermée";

        // ───── Les ordres ─────

        // Les places prises par une bête installée, de l'arrière vers l'avant.
        List<int> DeLArriere()
        {
            var rangs = new List<int>();
            for (int i = 0; i < betes.Length; i++) if (betes[i] && betes[i].Transportee) rangs.Add(i);
            rangs.Sort((a, b) => Mathf.Abs(ZPlace(a) - ZPlace(b)) > 0.1f ? ZPlace(a).CompareTo(ZPlace(b)) : XPlace(a).CompareTo(XPlace(b)));
            return rangs;
        }

        // Un cheval attaché derrière elle barre le passage (il ne sort pas tout seul).
        bool ChevalDerriere(int i)
        {
            for (int j = 0; j < chevaux.Length; j++)
                if (j != i && chevaux[j] && MemeCouloir(i, j) && ZPlace(j) < ZPlace(i)) return true;
            return false;
        }

        public bool PeutDescendre(Bovin bete)
        {
            int i = System.Array.IndexOf(betes, bete);
            return i >= 0 && !AUnPnj && !Occupee && PorteOuverte && bete.Transportee && !ChevalDerriere(i);
        }

        // (à l'abattoir, si personne ne la prendrait : elle suit le joueur, et l'employé le dit)
        public void FaireDescendre(Bovin bete, Mains mains)
        {
            if (!bete || !PeutDescendre(bete)) return;
            var abattoir = AbattoirDArrivee;
            if (abattoir) abattoir.Repartir(new List<Bovin> { bete });
            if (bouton) bouton.Appuyer();
            StartCoroutine(DescendreUne(bete, mains));
        }

        public void ToutFaireDescendre(Mains mains)
        {
            if (Occupee || !PorteOuverte || NombreBetes == 0) return;
            if (bouton) bouton.Appuyer();
            StartCoroutine(DescendreToutes(mains));
        }

        // (l'objet coupé pendant une descente : la suite est perdue, pas l'ordre suivant)
        void OnDisable()
        {
            EnDescente = enMontee = EmbarqueChoisies = presse = false;
            toutes.Remove(this);
        }

        IEnumerator OuvrirPourDescendre()
        {
            if (!porteVoulue) OuvrirOuFermer();
            while (!PorteOuverte && porteVoulue) yield return null;
        }

        IEnumerator DescendreToutes(Mains mains)
        {
            EnDescente = true;
            var partantes = DeLArriere();
            var files = Files(partantes);
            float debut = Time.time;
            int total = partantes.Count;
            var enclos = EnclosDArrivee;
            var abattoir = AbattoirDArrivee;
            if (abattoir) yield return DescendreALAbattoir(mains, partantes, enclos, abattoir);
            else if (enclos) yield return DescendreVersEnclos(mains, partantes, enclos);
            else for (int f = 0; f < files.Count && PorteOuverte; f++)
            {
                if (f > 0) yield return new WaitForSeconds(decalageFiles);
                for (int n = 0; n < partantes.Count; n++)
                {
                    int i = partantes[n];
                    var b = betes[i];
                    if (!b || !b.Transportee || !MemeCouloir(i, files[f]) || ChevalDerriere(i)) continue;
                    // la première descendue va le plus loin : les suivantes ne la traversent pas
                    int ligne = (total - 1) / 4 - n / 4;
                    Vector3 attente = PointDerriere((n % 4 - 1.5f) * 3.2f, 5f + 4f * ligne);
                    b.SortirDuVan(mains, sortie => EnBas(sortie, attente));
                }
            }
            while (BeteEnChemin) yield return null;
            Debug.Log($"Ranch : van {name} : {total} bête(s) descendues en {Time.time - debut:0.0} s.", this);
            if (enclos) NegociationCommercant.Noter($"descente : {total} bête(s) de {name} en {Time.time - debut:0.0} s, vers {enclos.name}{(Quai ? "" : " (par le devant)")}");
            EnDescente = false;
        }

        // ───── LES FAIRE MONTER, toutes celles qui suivent le joueur (2026-12-17, Benjamin : « on peut essayer avec A ») ─────
        // Un [E] sur la remorque : la porte s'ouvre, chaque file se remplit en même temps que les autres, l'avant d'abord ; la plus proche de la
        // rampe passe la première, la suivante part quand celle d'avant est sur la rampe. Plus de place : les autres continuent de le suivre.

        bool enMontee;
        bool Occupee => EnDescente || enMontee;

        // Une place par file (pour PlaceDuCouloir).
        List<int> Files(IEnumerable<int> places)
        {
            var files = new List<int>();
            foreach (int i in places) if (!files.Exists(f => MemeCouloir(f, i))) files.Add(i);
            files.Sort((a, b) => XPlace(a).CompareTo(XPlace(b)));
            return files;
        }

        // Les places où une bête peut encore aller (rien devant l'entrée de sa file). (Lasso : la file du joueur ne dépasse pas ce nombre.)
        public int PlacesLibres
        {
            get
            {
                int n = 0;
                for (int i = 0; i < placesBetes.Length; i++)
                {
                    if (Prise(i)) continue;
                    bool barree = false;
                    for (int j = 0; j < placesBetes.Length && !barree; j++) barree = Prise(j) && MemeCouloir(i, j) && ZPlace(j) < ZPlace(i);
                    if (!barree) n++;
                }
                return n;
            }
        }

        // ───── LES BÊTES CHOISIES, conduites à cheval jusqu'à la rampe (2026-12-19, TroupeauChoisi) : pareil, sauf qu'elles ne suivent pas le joueur ─────
        public bool EmbarqueChoisies { get; private set; }
        // Garée, pas au quai, personne au volant : on peut y mener des bêtes (pleine ou pas).
        public bool GareePourLesBetes => porte && !AUnPnj && !Quai && !(tracteur && tracteur.EstConduite) && !(camion && camion.EstConduite);
        public bool PreteAEmbarquer => GareePourLesBetes && !Occupee && PlacesLibres > 0;
        // Où la première de la file se présente, dans l'axe de la rampe : 3,4 m derrière, plus près si la place est prise (une clôture, la barrière).
        Vector3 pointDeFile;
        float prochainPointDeFile;
        Vector3 piedPourFile;
        public Vector3 PointDeFile
        {
            get
            {
                Vector3 pied = PiedDeRampe;
                if (Time.time < prochainPointDeFile && (pied - piedPourFile).sqrMagnitude < 0.04f) return pointDeFile;
                prochainPointDeFile = Time.time + 2f;
                piedPourFile = pied;
                pointDeFile = PointDerriere(0f, 1.9f);
                for (float recul = 2.4f; recul <= 3.5f; recul += 0.5f)
                {
                    Vector3 p = PointDerriere(0f, recul);
                    if (!CheminTroupeau.Libre(p)) break;   // (jamais de l'autre côté d'une clôture)
                    pointDeFile = p;
                }
                return pointDeFile;
            }
        }
        // ───── UNE BÊTE VIENT DE S'INSTALLER (2026-12-19, Benjamin : « améliorer le feedback, encore plus satisfaisant ») : un « clonk » de barre de
        // bois et de fer, plus aigu à chaque place remplie (on entend la remorque se remplir), et la poussière tombe sous la caisse. La
        // dernière place : le « clonk » sonne deux fois, la caisse encaisse un grand coup, et les bêtes meuglent l'une après l'autre. ─────
        AudioSource sonDesPlaces;

        public void BeteInstallee()
        {
            if (!porte) return;
            int installees = 0;
            foreach (var b in betes) if (b && !b.DansLeCheminDuVan) installees++;
            bool pleine = PlacesLibres == 0 && !BeteEnChemin;
            PoussiereTroupeau.Lever(transform.position, pleine ? 22 : 8, 1.5f, pleine ? 1.6f : 1f);
            StartCoroutine(SonnerLaPlace(pleine ? 1f : (installees - 1f) / Mathf.Max(1, placesBetes.Length - 1), pleine));
        }

        IEnumerator SonnerLaPlace(float remplie, bool pleine)
        {
            var reglages = ReglagesRanch.Charges;
            float volume = reglages ? reglages.volumePlacePrise : 0.6f;
            if (!sonDesPlaces)
            {
                sonDesPlaces = gameObject.AddComponent<AudioSource>();
                sonDesPlaces.spatialBlend = 1f;
                sonDesPlaces.minDistance = 5f;
                sonDesPlaces.maxDistance = 50f;
                sonDesPlaces.playOnAwake = false;
            }
            // jusqu'à 7 demi-tons au-dessus
            sonDesPlaces.pitch = 0.9f * Mathf.Pow(2f, Mathf.Clamp01(remplie) * 7f / 12f);
            sonDesPlaces.PlayOneShot(SonsBetes.PlacePrise, volume);
            if (!pleine) yield break;
            yield return new WaitForSeconds(0.22f);
            sonDesPlaces.PlayOneShot(SonsBetes.PlacePrise, volume);
            Encaisser(0f, 900f);
            yield return new WaitForSeconds(0.35f);
            int cris = 0;
            foreach (var b in (Bovin[])betes.Clone())
            {
                if (!b || cris >= 3) continue;
                cris++;
                AudioSource.PlayClipAtPoint(SonsBetes.Meuglement, b.transform.position + Vector3.up, volume * 0.8f);
                yield return new WaitForSeconds(Random.Range(0.3f, 0.6f));
            }
        }

        // Ce point est-il sur la rampe ouverte (ou dans l'entrée), à « marge » m près ? (Cheval.DistanceRampe : un cheval n'y monte pas de lui-même.)
        public bool SurLaRampe(Vector3 point, float marge)
        {
            if (!porte || ouverture < 0.02f) return false;
            Vector3 p = transform.InverseTransformPoint(point), haut = Charniere;
            float bas = Mathf.Lerp(haut.z, PiedRampe.z, ouverture);
            return Mathf.Abs(p.x) < demiLargeur + marge && p.z > bas - marge && p.z < haut.z + 0.5f && Mathf.Abs(p.y) < 3f;
        }

        // Une bête va monter ou tourne au pied de la rampe : la suivante attend.
        public bool QuelquunSurLaRampe
        {
            get
            {
                foreach (var b in betes) if (b && b.DansLeCheminDuVan && !b.MonteDansVan) return true;
                return false;
            }
        }

        public void FaireMonterChoisies(Mains mains)
        {
            if (!mains || !PreteAEmbarquer) return;
            EmbarqueChoisies = true;
            StartCoroutine(MonterToutes(mains, true));
        }

        // Celles qui vont monter : celles qui suivent le joueur, ou les choisies qui peuvent rejoindre la rampe.
        readonly List<Bovin> choisiesDehors = new List<Bovin>();
        List<Bovin> AFaireMonter(Mains mains, bool choisies)
        {
            if (!choisies) return mains.BetesMenees;
            choisiesDehors.Clear();
            foreach (var b in TroupeauChoisi.Betes)
                if (b && b.Choisie && TroupeauChoisi.PeutMonter(b, this)) choisiesDehors.Add(b);
            return choisiesDehors;
        }

        // Les choisies : il en reste à faire monter, ou une monte encore (la suivante peut arriver entre-temps).
        bool ResteDesChoisies(Mains mains) => AFaireMonter(mains, true).Count > 0 || BeteEnChemin;

        IEnumerator MonterToutes(Mains mains, bool choisies = false)
        {
            enMontee = true;
            yield return OuvrirPourDescendre();
            var toutes = new List<int>();
            for (int i = 0; i < placesBetes.Length; i++) toutes.Add(i);
            var files = Files(toutes);
            var derniere = new Bovin[files.Count];
            Bovin precedente = null;
            float debut = Time.time;
            int montees = 0;
            float limite = Time.time + 25f;   // (les choisies : personne n'arrive plus)
            while (mains && PorteOuverte && (choisies ? ResteDesChoisies(mains) && Time.time < limite : mains.BetesMenees.Count > 0))
            {
                bool place = choisies && PlacesLibres > 0;
                for (int f = 0; f < files.Count && AFaireMonter(mains, choisies).Count > 0; f++)
                {
                    int libre = PlaceDuCouloir(files[f]);
                    if (libre < 0) continue;
                    place = true;
                    if (derniere[f] && derniere[f].DansLeCheminDuVan && !derniere[f].MonteDansVan) continue;
                    // (2026-12-18, « elles montent une par une ») : toutes files confondues, la suivante part quand celle d'avant est sur la rampe
                    if (precedente && precedente.DansLeCheminDuVan && !precedente.MonteDansVan) continue;
                    Bovin choix = null;
                    float plusPres = float.MaxValue;
                    foreach (var b in AFaireMonter(mains, choisies))
                    {
                        // (choisies : seulement la première de la file, arrivée au pied de la rampe)
                        if (choisies && !b.PreteAMonter(this)) continue;
                        float d = (b.transform.position - PiedDeRampe).sqrMagnitude;
                        if (d < plusPres) { plusPres = d; choix = b; }
                    }
                    if (!choix) break;
                    betes[libre] = choix;
                    derniere[f] = choix;
                    precedente = choix;
                    choix.EntrerDansVan(this, libre);
                    limite = Time.time + 25f;
                    montees++;
                }
                if (!place) break;
                yield return null;
            }
            while (BeteEnChemin) yield return null;
            Debug.Log($"Ranch : van {name} : {montees} bête(s) montées en {Time.time - debut:0.0} s.", this);
            enMontee = EmbarqueChoisies = false;
            if (choisies) TroupeauChoisi.Noter($"CHARGÉES : {montees} bête(s) dans le van en {Time.time - debut:0.0} s");
            // (2026-12-19, Benjamin : la rampe qui se ferme toute seule, « hors de question ») : la porte reste comme le joueur l'a laissée
        }

        IEnumerator DescendreUne(Bovin bete, Mains mains)
        {
            EnDescente = true;
            if (EnclosDArrivee) yield return AttendreLaBarriere();
            int place = System.Array.IndexOf(betes, bete);
            if (place < 0 || !PorteOuverte) { EnDescente = false; yield break; }
            // celles qui sont derrière elle, l'arrière d'abord : elles s'écartent sur le côté
            var derriere = new List<Bovin>();
            foreach (int i in DeLArriere())
                if (i != place && MemeCouloir(i, place) && ZPlace(i) < ZPlace(place)) derriere.Add(betes[i]);
            float cote = XPlace(place) < 0f ? -1f : 1f;
            for (int n = 0; n < derriere.Count; n++)
            {
                Vector3 attente = PointDerriere(cote * (demiLargeur + 2.5f), 2f + 3.5f * (derriere.Count - 1 - n));
                derriere[n].SortirDuVan(null, sortie => sortie.AttendreA(attente));
            }
            bete.SortirDuVan(mains, sortie => EnBas(sortie, null));
            StartCoroutine(SoulagerQuandElleSort(bete));
            while (BeteEnChemin) yield return null;
            if (derriere.Count > 0) yield return new WaitForSeconds(1.5f);   // (celle qu'on voulait dégage la rampe)
            // elles remontent, l'avant d'abord ; une que le joueur a reprise entre-temps reste avec lui
            for (int n = derriere.Count - 1; n >= 0; n--)
            {
                var b = derriere[n];
                if (!b || !b.Echappee || !PorteOuverte) continue;
                int libre = PlaceDuCouloir(place);
                if (libre < 0) break;
                betes[libre] = b;
                b.EntrerDansVan(this, libre);
                float limite = Time.time + 20f;
                while (b && b.DansLeCheminDuVan && !b.MonteDansVan && Time.time < limite) yield return null;
                yield return new WaitForSeconds(1f);
            }
            while (BeteEnChemin) yield return null;
            EnDescente = false;
        }

        // Un point au sol derrière la rampe ouverte : « x » de côté, « recul » m après son bout (dans la scène).
        Vector3 PointDerriere(float x, float recul)
        {
            Vector3 p = transform.TransformPoint(new Vector3(x, PiedRampe.y, PiedRampe.z - recul));
            p.y = TerrainJeu.SolOuRoute(p, p.y, transform);
            return p;
        }
    }
}
