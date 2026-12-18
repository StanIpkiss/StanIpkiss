using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // FAIRE DESCENDRE ET MONTER LES BÊTES du van (2026-12-17, Benjamin : « une action qui les fait toutes descendre et une action pour faire descendre
    // une bête qu'on choisit »). Le bouton à l'intérieur (BoutonVan), [E] : sa colonne a « Faire descendre toutes les bêtes », puis chaque
    // bête par son nom et son poids (un cerne jaune sous elle). La porte s'ouvre toute seule si elle est fermée.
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
        void EnBas(Bovin sortie, Vector3? attente)
        {
            if (Quai && Quai.Enclos && Quai.Enclos.APlacePour(sortie)) sortie.AllerDansEnclos(Quai.Enclos, Quai);
            else if (attente.HasValue) sortie.DegagerLaRampe(this, attente.Value);
        }

        // ───── La colonne ─────

        // Les bêtes dedans, telles que la colonne les montre. Colonne ouverte : leurs noms ne bougent plus (le poids change, et une liste qui
        // change referme la colonne).
        readonly List<Bovin> aChoisir = new List<Bovin>();
        readonly List<string> nomsAChoisir = new List<string>();
        int premiereBete;   // la ligne de la première bête dans la colonne

        void ListerBetes()
        {
            if (ChoixActions.Visible && aChoisir.Count == DeLArriere().Count && aChoisir.TrueForAll(b => b && b.Transportee)) return;
            aChoisir.Clear();
            nomsAChoisir.Clear();
            foreach (int i in DeLArriere())
            {
                aChoisir.Add(betes[i]);
                nomsAChoisir.Add($"Faire descendre {betes[i].NomEtPoids}");
            }
        }

        // La première ligne du bouton : les bêtes qui suivent le joueur montent ; aucune ne le suit : rien (puis ActionsDuBouton).
        public string TexteDuBouton(Mains mains, out bool peutAgir)
        {
            peutAgir = false;
            // la ligne d'une bête est choisie : un cerne jaune sous elle
            int ligne = ChoixActions.Visible ? ChoixActions.Choisi - premiereBete : -1;
            Cerner(ligne >= 0 && ligne < aChoisir.Count && aChoisir[ligne] ? System.Array.IndexOf(betes, aChoisir[ligne]) : -1);
            if (!mains.BeteMenee || mains.PouleTenue || Quai) return null;   // (à quai, la rampe donne dans l'enclos : on n'y monte pas)
            int suivent = mains.BetesMenees.Count, n = Mathf.Min(suivent, PlacesLibres);
            if (n == 0) return "Le van est plein";
            peutAgir = !Occupee;
            if (suivent == 1) return $"Faire monter {mains.BeteMenee.NomEtPoids}";
            return n == suivent ? "Faire monter toutes les bêtes" : n > 1 ? $"Faire monter {n} bêtes" : "Faire monter une bête";
        }

        public List<ActionColonne> ActionsDuBouton(Mains mains)
        {
            var liste = new List<ActionColonne>();
            if (NombreBetes == 0 || mains.PouleTenue || ChevalMene(mains)) return liste;
            liste.Add(ActionToutes(mains));
            // puis chacune, par son nom (aussi quand d'autres suivent déjà le joueur)
            premiereBete = mains.BeteMenee && !Quai ? 2 : 1;
            ListerBetes();
            for (int i = 0; i < aChoisir.Count; i++)
            {
                var b = aChoisir[i];
                liste.Add(new ActionColonne { nom = nomsAChoisir[i], possible = PeutDescendre(b), agir = () => FaireDescendre(b, mains) });
            }
            return liste;
        }

        // ───── LE BOUTON (2026-12-17, Benjamin : « ajoute un bouton à l'intérieur du van où il faut interagir avec celui-ci » ; le cadre jaune au
        // sol, refusé) : dans le coin droit de l'entrée, tourné vers l'arrière : on le voit dès que la porte est ouverte. ─────
        [Header("Le bouton des bêtes")]
        [Tooltip("Hauteur du bouton au-dessus du plancher (m).")]
        [SerializeField, Min(0.2f)] float hauteurBouton = 1.45f;

        BoutonVan bouton;

        void CreerBouton()
        {
            // la paroi de droite : le bord de la file la plus à droite
            float bord = 0f, demiFile = 0.775f;
            for (int i = 0; i < placesBetes.Length; i++)
            {
                bord = Mathf.Max(bord, XPlace(i));
                for (int j = 0; j < i; j++) if (!MemeCouloir(i, j)) demiFile = Mathf.Min(demiFile, Mathf.Abs(XPlace(i) - XPlace(j)) / 2f);
            }
            bouton = BoutonVan.Creer(this, transform, new Vector3(bord + demiFile - 0.2f, Charniere.y + hauteurBouton, Charniere.z + 0.25f), Quaternion.identity);
        }

        // (aussi dans la colonne d'une bête visée dans le van)
        public ActionColonne ActionToutes(Mains mains) => new ActionColonne
        {
            nom = "Faire descendre toutes les bêtes", possible = !Occupee, agir = () => ToutFaireDescendre(mains),
        };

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
            return i >= 0 && !Occupee && bete.Transportee && !ChevalDerriere(i);
        }

        public void FaireDescendre(Bovin bete, Mains mains)
        {
            if (!bete || !PeutDescendre(bete)) return;
            if (bouton) bouton.Appuyer();
            StartCoroutine(DescendreUne(bete, mains));
        }

        public void ToutFaireDescendre(Mains mains)
        {
            if (Occupee || NombreBetes == 0) return;
            if (bouton) bouton.Appuyer();
            StartCoroutine(DescendreToutes(mains));
        }

        // (l'objet coupé pendant une descente : la suite est perdue, pas l'ordre suivant)
        void OnDisable()
        {
            EnDescente = enMontee = false;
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
            yield return OuvrirPourDescendre();
            var partantes = DeLArriere();
            var files = Files(partantes);
            float debut = Time.time;
            int total = partantes.Count;
            for (int f = 0; f < files.Count && PorteOuverte; f++)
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

        // Les places où une bête peut encore aller (rien devant l'entrée de sa file).
        int PlacesLibres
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

        public void ToutFaireMonter(Mains mains)
        {
            if (Occupee || !mains || !porte) return;
            if (bouton) bouton.Appuyer();
            StartCoroutine(MonterToutes(mains));
        }

        IEnumerator MonterToutes(Mains mains)
        {
            enMontee = true;
            yield return OuvrirPourDescendre();
            var toutes = new List<int>();
            for (int i = 0; i < placesBetes.Length; i++) toutes.Add(i);
            var files = Files(toutes);
            var derniere = new Bovin[files.Count];
            float debut = Time.time;
            int montees = 0;
            while (mains && PorteOuverte && mains.BetesMenees.Count > 0)
            {
                bool place = false;
                for (int f = 0; f < files.Count && mains.BetesMenees.Count > 0; f++)
                {
                    int libre = PlaceDuCouloir(files[f]);
                    if (libre < 0) continue;
                    place = true;
                    if (derniere[f] && derniere[f].DansLeCheminDuVan && !derniere[f].MonteDansVan) continue;
                    Bovin choix = null;
                    float plusPres = float.MaxValue;
                    foreach (var b in mains.BetesMenees)
                    {
                        float d = (b.transform.position - PiedDeRampe).sqrMagnitude;
                        if (d < plusPres) { plusPres = d; choix = b; }
                    }
                    betes[libre] = choix;
                    derniere[f] = choix;
                    choix.EntrerDansVan(this, libre);
                    montees++;
                }
                if (!place) break;
                yield return null;
            }
            while (BeteEnChemin) yield return null;
            Debug.Log($"Ranch : van {name} : {montees} bête(s) montées en {Time.time - debut:0.0} s.", this);
            enMontee = false;
        }

        IEnumerator DescendreUne(Bovin bete, Mains mains)
        {
            EnDescente = true;
            yield return OuvrirPourDescendre();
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
