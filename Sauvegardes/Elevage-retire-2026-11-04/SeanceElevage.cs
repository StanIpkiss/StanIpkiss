using UnityEngine;
using UnityEngine.UI;

namespace Ranch
{
    // La BASE des séances d'ÉLEVAGE (Benjamin, 2026-10-29/30 : Mener, puis Obéissance ; « la base commune dès le premier ») : le mini-jeu d'une compétence de
    // base, dans le rond de débourrage. Préparée depuis la fiche du cheval (pancarte du box, section ÉLEVAGE, clic sur la compétence : Preparer), elle démarre
    // d'elle-même quand le joueur mène ce cheval à la longe dans le rond.
    //  - `manches` (3) MANCHES À LA SUITE, il faut les réussir toutes ; ce qu'est une manche, chaque séance le dit (SeanceMener : 10 s de marche sans perdre la
    //    longe ; SeanceSelle : couverture, selle, sangle sans qu'il les fasse tomber).
    //  - Un raté, le joueur resté dans le rond : elle RECOMMENCE à la première manche dès qu'il mène de nouveau le cheval ; sorti du rond, c'est fini.
    //  - Réussie SANS ERREUR : la compétence saute au PALIER suivant (0 → 30 → 70 → 100) ; avec des erreurs, les gains ordinaires. Puis un temps d'attente.
    //  - Aucun texte (règle du 2026-10-28) : en bas de l'écran, un anneau qui se remplit avec la manche, et au-dessus un point par manche (gris : à faire,
    //    blanc : en cours, vert : réussie, rouge : ratée) ; l'anneau s'éclaire en vert à chaque manche réussie, en rouge à une faute.
    // Réglages sur le rond (RondDebourrage). Non sauvegardée. Une seule séance à la fois (Courante).
    public abstract class SeanceElevage : MonoBehaviour
    {
        // Ce que toutes les séances ont en commun (chaque séance en hérite pour ses propres réglages).
        [System.Serializable]
        public class ReglagesSeance
        {
            [Min(1)] public int manches = 3;
            [Tooltip("Pause entre deux manches (s).")]
            [Range(0f, 10f)] public float pause = 2f;
            [Tooltip("Une séance réussie (toutes ses manches, sans erreur : une erreur fait recommencer les manches) fait passer la compétence au palier suivant ; " +
                     "rien d'autre ne la fait monter (Benjamin, 2026-10-30 : « 1 fois 30 %, 2 fois 70 %, 3 fois 100 % »).")]
            public float[] paliers = { 30f, 70f, 100f };
            [Tooltip("Après une séance réussie : minutes (réelles, hors pause) avant de pouvoir en refaire une sur ce cheval ; la fiche du box affiche le temps qui reste.")]
            [Min(0f)] public float attenteMinutes = 5f;
            [Tooltip("Elle démarre (et recommence) quand le cheval mené est à moins de tant de mètres du centre du rond (un cerne jaune au sol le montre) : pas collé à " +
                     "la clôture (Benjamin, 2026-10-30 : « dès qu'il rentre il a la mission, faudrait qu'il l'emmène plus vers le milieu »).")]
            [Range(0.5f, 6f)] public float rayonDepart = 2.5f;
        }

        public enum Faute { Aucune, LongeTombee, SortiDuRond, TropLong, SelleTombee, Abandon, NonMaitrise, BarreTouchee }

        // Le niveau après une séance réussie : le palier suivant (0 → 30 → 70 → 100). La compétence s'acquiert en trois séances réussies.
        public static float NiveauApres(float niveau, float[] paliers)
        {
            if (paliers != null)
                foreach (float p in paliers)
                    if (p > niveau + 0.01f) return Mathf.Min(100f, p);
            return 100f;
        }

        public static SeanceElevage Courante { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Oublier() => Courante = null;

        // La compétence que cette séance fait monter.
        public abstract CompetenceDeBase Competence { get; }

        public Cheval Cheval { get; private set; }
        public int Manche { get; private set; }          // 0, 1, 2… (la manche en cours)
        public float Progression { get; protected set; } // 0 à 1 : où en est la manche
        public bool Terminee { get; private set; }
        public bool Bonne { get; private set; }
        public Faute DerniereFaute { get; private set; }
        public float Gain { get; private set; }
        public bool[] Resultats { get; private set; }    // par manche finie : réussie ou non
        // Préparée, pas encore commencée (le cheval n'est pas encore mené dans le rond).
        public bool EnAttente { get; private set; }
        // Ratée, le joueur resté dans le rond : elle attend qu'il mène de nouveau le cheval pour recommencer ; combien de fois elle a recommencé.
        public bool EnRelance { get; private set; }
        public int Relances { get; private set; }
        // Ce que les essais ratés ont déjà rapporté (gardé à chaque recommencement).
        public float GainTotal { get; private set; }
        // Réussie sans une seule manche ratée : la compétence a sauté au palier suivant.
        public bool SansErreur { get; private set; }

        protected RondDebourrage rond;
        protected Mains mains;
        protected ReglagesSeance R { get; set; }
        // Les barres touchées… : les erreurs de la séance (SeanceSaut : 2 permises ; les autres : aucune, un raté fait tout recommencer).
        public int Erreurs { get; private set; }
        protected bool EnPause => Time.time < finPause;
        float finPause, finEclat, finRouge;
        Color eclat;

        // L'image.
        GameObject canvas;
        Image fondAnneau, anneau;
        RectTransform racine;

        protected static readonly Color Vert = new Color(0.35f, 0.9f, 0.4f, 1f), Rouge = new Color(0.95f, 0.3f, 0.25f, 1f), Dore = new Color(1f, 0.85f, 0.35f, 0.95f);

        // ───── Ce que chaque séance dit ─────

        // Ses réglages sur ce rond.
        protected abstract ReglagesSeance ReglagesDe(RondDebourrage r);
        // Une manche commence (après la pause).
        protected abstract void CommencerManche();
        // Une image de manche : rend la faute (Aucune : rien), et « reussie » quand la manche est gagnée ; met Progression à jour.
        protected abstract Faute SuivreManche(float dt, out bool reussie);
        // Pendant la pause et l'attente (la vitesse du joueur, par exemple).
        protected virtual void SuivreHorsManche(float dt) { }
        // L'objectif d'une manche, en phrase courte (Objectifs : à gauche de l'écran, coché quand la manche est réussie).
        protected abstract string ObjectifDeManche { get; }

        // Les objectifs de la séance (Objectifs ; règle du 2026-10-30).
        const string ObjRond = "seance.rond", ObjManche = "seance.manche", ObjRelance = "seance.relance";

        void LancerManche()
        {
            EcrireObjectifManche();
            CommencerManche();
        }

        // L'objectif de la manche, suivi d'un point par manche (Benjamin, 2026-10-30 : à la place de « (1/3) » et des points au-dessus de l'anneau) : vert
        // réussie, rouge ratée, blanc en cours, gris à faire.
        void EcrireObjectifManche()
        {
            var points = new System.Text.StringBuilder();
            for (int i = 0; i < R.manches; i++)
            {
                string couleur = i < Manche ? (Resultats[i] ? "#5DF05D" : "#FF594D") : i == Manche ? "#FFFFFF" : "#FFFFFF55";
                points.Append($" <color={couleur}><size=180%><voffset=-0.12em>•</voffset></size></color>");
            }
            // Les erreurs déjà faites (séances qui en permettent) : une croix rouge chacune.
            if (Erreurs > 0) points.Append("  <color=#FF594D>").Append(new string('×', Erreurs)).Append("</color>");
            Objectifs.Ajouter(ObjManche, ObjectifDeManche + points);
        }

        // L'anneau (sous le viseur) : visible quand la séance le veut (SeanceSelle : seulement quand il se débat), de sa couleur, et le sursaut d'un clic (0 à 1).
        protected virtual bool AnneauVisible => true;
        protected virtual Color CouleurAnneau => Dore;
        protected virtual float SautAnneau => 0f;

        static void RetirerObjectifs()
        {
            Objectifs.Retirer(ObjRond);
            Objectifs.Retirer(ObjManche);
            Objectifs.Retirer(ObjRelance);
        }
        // La séance se termine ou recommence : ce qu'il faut arrêter (un mini-jeu en cours).
        protected virtual void Arreter() { }

        // ───── Le lieu : le rond de débourrage, cheval mené à la longe (par défaut) ; SeanceSaut : la carrière, monté ─────
        protected virtual string TexteDepart => "Mener le cheval au milieu du rond";
        protected virtual string TexteRelance => "Ramener le cheval au milieu du rond, à la longe";
        // Préparée : peut-elle démarrer ? (montre aussi où aller : le cerne jaune au milieu du rond).
        protected virtual bool PretADemarrer()
        {
            var ici = RondDebourrage.Contenant(Cheval.transform.position);
            MontrerMilieu(ici);
            return MeneDansLeRond(Cheval, mains) && AuMilieu(ici);
        }
        // Lancée tout de suite (le banc, le débogage) : il faut déjà y être.
        protected virtual bool PeutLancer() => MeneDansLeRond(Cheval, mains);
        // Au démarrage : le lieu et ses réglages.
        protected virtual void FixerLieu()
        {
            rond = RondDebourrage.Contenant(Cheval.transform.position);
            R = ReglagesDe(rond) ?? new ReglagesSeance();
        }
        protected virtual bool LieuValide => rond;
        protected virtual bool DansLeLieu(Vector3 p) => rond && rond.Contient(p);
        // Après un raté : prêt à recommencer ? (et le cerne qui le montre)
        protected virtual bool PretARecommencer() => MeneDansLeRond(Cheval, mains) && AuMilieu(rond);
        protected virtual void MontrerRelance(bool montrer) => MontrerMilieu(montrer ? rond : null);
        // Erreurs permises dans une séance (SeanceSaut : 2) : une manche ratée se REFAIT (sans tout recommencer) ; une de trop, la séance est ratée et le
        // temps d'attente court quand même (Benjamin, 2026-10-30 : « il a le droit à 2 erreurs, s'il rate il doit recommencer à la prochaine session »).
        // 0 (Mener, Obéissance) : un raté fait recommencer toutes les manches, dans le rond.
        protected virtual int ErreursPermises => 0;
        // Vrai : les fautes se COMPTENT (ErreursPermises, puis séance ratée et attente) au lieu de faire tout recommencer dans le rond (SeanceSaut,
        // SeanceAmeliorationSaut : 0 permise, une faute et c'est raté).
        protected virtual bool ErreursComptees => ErreursPermises > 0;

        // ───── Ce que la séance fait monter (une compétence de base, par défaut ; SeanceAmeliorationSaut : l'amélioration du saut) ─────
        // Une séance d'amélioration (onglet Amélioration de la fiche) : De(cheval, compétence) ne la rend pas.
        public virtual bool EstAmelioration => false;
        protected virtual float NiveauDuCheval() => Cheval.Education.Niveau(Competence);
        protected virtual float NiveauApresReussite(float avant) => NiveauApres(avant, R.paliers);
        protected virtual void FaireProgresser(float gain) => Cheval.Education.Progresser(Competence, gain);
        protected virtual void LancerAttente(float minutes) => Cheval.Education.Attendre(Competence, minutes);
        protected virtual float AttenteActuelle() => AttenteDe(Cheval, Competence);
        // Déjà au maximum : plus de séance.
        protected virtual bool AuMaximum() => Acquise(Cheval, Competence);
        // Ce qu'il faut avoir avant (SeanceSaut : Mener et Obéissance à 100).
        protected virtual bool PrerequisOk() => true;

        // ───── Créer, préparer, lancer ─────

        protected static float AttenteDe(Cheval cheval, CompetenceDeBase c) => cheval && cheval.GetComponent<EducationCheval>() ? cheval.Education.AttenteRestante(c) : 0f;
        // À 100 %, la compétence est acquise : plus de séance (Benjamin, 2026-10-30).
        protected static bool Acquise(Cheval cheval, CompetenceDeBase c) => cheval && cheval.GetComponent<EducationCheval>() && cheval.Education.Niveau(c) >= 100f;

        // Le joueur mène ce cheval à la longe (tenue, en main) et ils sont tous deux dans un rond.
        public static bool MeneDansLeRond(Cheval cheval, Mains mains) =>
            cheval && mains && cheval.Longe && cheval.Longe.Tenue && mains.Inventaire && mains.Inventaire.EnMain == (IObjetInventaire)cheval.Longe
            && RondDebourrage.Contenant(cheval.transform.position) && RondDebourrage.Contenant(mains.Joueur.transform.position);

        protected static string RefusDe(Cheval cheval, Mains mains, CompetenceDeBase c)
        {
            if (Courante) return "Une séance est en cours";
            if (Acquise(cheval, c)) return "Acquis";
            if (AttenteDe(cheval, c) > 0f) return "Il se repose";
            return MeneDansLeRond(cheval, mains) ? null : "Il faut le mener à la longe dans le rond";
        }

        // Préparée depuis la fiche : elle attend, puis démarre d'elle-même. Null si une séance est déjà là, ou s'il se repose.
        protected static T PreparerDe<T>(Cheval cheval, Mains mains) where T : SeanceElevage
        {
            if (Courante || !cheval || !mains) return null;
            var s = new GameObject(typeof(T).Name).AddComponent<T>();
            s.Cheval = cheval;
            s.mains = mains;
            if (s.AttenteActuelle() > 0f || s.AuMaximum() || !s.PrerequisOk()) { Destroy(s.gameObject); return null; }
            s.EnAttente = true;
            Courante = s;
            Objectifs.Ajouter(ObjRond, s.TexteDepart);
            return s;
        }

        // Tout de suite (le banc, le débogage) : il faut déjà y être (PeutLancer : le rond, cheval mené ; la carrière, monté).
        protected static T LancerDe<T>(Cheval cheval, Mains mains) where T : SeanceElevage
        {
            if (Courante || !cheval || !mains) return null;
            var s = new GameObject(typeof(T).Name).AddComponent<T>();
            s.Cheval = cheval;
            s.mains = mains;
            if (s.AttenteActuelle() > 0f || !s.PrerequisOk() || !s.PeutLancer()) { Destroy(s.gameObject); return null; }
            s.Demarrer(cheval, mains);
            return s;
        }

        // La séance (préparée ou en cours) de ce cheval pour cette compétence, sinon null.
        public static SeanceElevage De(Cheval cheval, CompetenceDeBase c) =>
            Courante && Courante.Cheval == cheval && Courante.Competence == c && !Courante.EstAmelioration ? Courante : null;

        public void Abandonner()
        {
            if (EnAttente)
            {
                Terminee = true;
                if (Courante == this) Courante = null;
                RetirerObjectifs();
                Destroy(gameObject);
                return;
            }
            Finir(false);
        }

        // Le cheval est au milieu de ce rond (à moins de `rayonDepart` du centre).
        bool AuMilieu(RondDebourrage r)
        {
            if (!r || !Cheval) return false;
            var reglages = R ?? ReglagesDe(r) ?? new ReglagesSeance();
            Vector3 ecart = Cheval.transform.position - r.Centre;
            ecart.y = 0f;
            return ecart.magnitude <= reglages.rayonDepart;
        }

        // Le cerne jaune au sol, au centre du rond (là où amener le cheval) : il pulse ; null le cache.
        // En SURBRILLANCE (Benjamin, 2026-10-30 : « on ne le voit pas trop ») : un trait épais jaune vif qui pulse, un halo large et doux autour, et un disque très
        // léger dedans (la zone se voit même de près). Non éclairés (Sprites/Default) : ils ne s'assombrissent pas à l'ombre.
        LineRenderer cerneMilieu, haloMilieu;
        MeshRenderer disqueMilieu;

        void MontrerMilieu(RondDebourrage r)
        {
            if (!r) { MontrerCerne(null, 0f); return; }
            var reglages = R ?? ReglagesDe(r) ?? new ReglagesSeance();
            MontrerCerne(SolDuRond(r), reglages.rayonDepart);
        }

        // Le cerne jaune, de ce rayon, posé au sol en ce point (null : caché). SeanceSaut l'utilise pour montrer l'obstacle à sauter.
        protected void MontrerCerne(Vector3? centre, float rayon)
        {
            if (centre == null)
            {
                if (cerneMilieu) cerneMilieu.enabled = false;
                if (haloMilieu) haloMilieu.enabled = false;
                if (disqueMilieu) disqueMilieu.enabled = false;
                return;
            }
            if (!cerneMilieu)
            {
                cerneMilieu = Trait("CerneMilieu");
                haloMilieu = Trait("HaloMilieu");
                disqueMilieu = Disque("DisqueMilieu", rayon);
            }
            float pouls = 0.5f + 0.5f * Mathf.Sin(Time.time * 4f);
            Vector3 c = centre.Value;
            Placer(cerneMilieu, c, rayon, 0.035f, 0.16f, new Color(1f, 0.9f, 0.25f, 0.75f + 0.25f * pouls));
            Placer(haloMilieu, c, rayon, 0.03f, 0.55f + 0.15f * pouls, new Color(1f, 0.85f, 0.2f, 0.18f + 0.12f * pouls));
            disqueMilieu.enabled = true;
            disqueMilieu.transform.position = c + Vector3.up * 0.025f;
            disqueMilieu.sharedMaterial.color = new Color(1f, 0.85f, 0.25f, 0.08f + 0.06f * pouls);
        }

        // Le dessus du sol du rond en son centre : le sable du rond est plus haut que son origine (5 cm) et cachait le cerne (Benjamin, 2026-10-30 : « on ne voit
        // pas le cercle jaune »). On prend le collider du rond lui-même (pas le cheval qui serait au milieu).
        RondDebourrage rondDuSol;
        Vector3 solDuRond;
        Vector3 SolDuRond(RondDebourrage r)
        {
            if (r == rondDuSol) return solDuRond;
            rondDuSol = r;
            solDuRond = r.Centre + Vector3.up * 0.05f;
            float haut = float.MinValue;
            foreach (var touche in Physics.RaycastAll(r.Centre + Vector3.up * 3f, Vector3.down, 6f, ~0, QueryTriggerInteraction.Ignore))
                if (touche.collider.transform.IsChildOf(r.transform) && touche.point.y < r.Centre.y + 0.5f && touche.point.y > haut) haut = touche.point.y;
            if (haut > float.MinValue) solDuRond.y = haut;
            return solDuRond;
        }

        LineRenderer Trait(string nom)
        {
            var o = new GameObject(nom);
            o.transform.SetParent(transform, false);
            var ligne = o.AddComponent<LineRenderer>();
            ligne.positionCount = 64;
            ligne.loop = true;
            ligne.useWorldSpace = true;
            ligne.alignment = LineAlignment.TransformZ;
            o.transform.rotation = Quaternion.Euler(90f, 0f, 0f);   // à plat sur le sol
            ligne.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var shader = Shader.Find("Sprites/Default");
            if (shader) ligne.material = new Material(shader);
            return ligne;
        }

        static void Placer(LineRenderer ligne, Vector3 centre, float rayon, float hauteur, float largeur, Color couleur)
        {
            ligne.enabled = true;
            ligne.widthMultiplier = largeur;
            ligne.startColor = ligne.endColor = couleur;
            for (int k = 0; k < ligne.positionCount; k++)
            {
                float a = k * 2f * Mathf.PI / ligne.positionCount;
                // Au sol du rond (son centre est au sol), un peu au-dessus pour ne pas s'y enfoncer.
                ligne.SetPosition(k, centre + new Vector3(Mathf.Cos(a) * rayon, hauteur, Mathf.Sin(a) * rayon));
            }
        }

        // Un disque plat (un éventail de triangles) de ce rayon, à plat.
        MeshRenderer Disque(string nom, float rayon)
        {
            var o = new GameObject(nom);
            o.transform.SetParent(transform, false);
            const int N = 48;
            var sommets = new Vector3[N + 1];
            var triangles = new int[N * 3];
            for (int k = 0; k < N; k++)
            {
                float a = k * 2f * Mathf.PI / N;
                sommets[k + 1] = new Vector3(Mathf.Cos(a) * rayon, 0f, Mathf.Sin(a) * rayon);
                triangles[k * 3] = 0;
                triangles[k * 3 + 1] = k + 2 > N ? 1 : k + 2;
                triangles[k * 3 + 2] = k + 1;
            }
            var maillage = new Mesh { name = nom, vertices = sommets, triangles = triangles };
            maillage.RecalculateBounds();
            o.AddComponent<MeshFilter>().sharedMesh = maillage;
            var rendu = o.AddComponent<MeshRenderer>();
            rendu.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var shader = Shader.Find("Sprites/Default");
            if (shader) rendu.sharedMaterial = new Material(shader);
            return rendu;
        }

        void Demarrer(Cheval c, Mains m)
        {
            MontrerMilieu(null);
            EnAttente = false;
            Courante = this;
            Objectifs.Cocher(ObjRond);
            Cheval = c;
            mains = m;
            FixerLieu();
            if (R == null) R = new ReglagesSeance();
            Resultats = new bool[R.manches];
            Construire();
            Progression = 0f;
            LancerManche();
        }

        // ───── La vie de la séance ─────

        void Update()
        {
            if (Terminee) return;
            if (EnAttente)
            {
                if (!Cheval || !mains) { Abandonner(); return; }
                // Elle démarre quand le joueur y est (le rond : il mène ce cheval à la longe au milieu, le cerne jaune au sol le montre ; la carrière : monté).
                if (PretADemarrer()) Demarrer(Cheval, mains);
                return;
            }
            float dt = Time.deltaTime;
            if (!Cheval || !mains || !LieuValide) { Finir(false); return; }
            Vector3 p = mains.Joueur.transform.position;
            // Raté : elle recommence dès que le joueur mène de nouveau le cheval dans le rond ; sorti du rond, c'est fini. Les points restent rouges un instant.
            if (EnRelance)
            {
                SuivreHorsManche(dt);
                MontrerRelance(Time.time >= finRouge);
                if (!DansLeLieu(p)) Finir(false);
                else if (Time.time >= finRouge && PretARecommencer()) Recommencer();
                else if (Time.time >= finRouge) Objectifs.Ajouter(ObjRelance, TexteRelance);
                Dessiner();
                return;
            }
            if (EnPause)
            {
                SuivreHorsManche(dt);
                // Pendant la pause aussi : sorti du lieu, c'est fini.
                if (!DansLeLieu(p)) { Finir(false); return; }
                if (Time.time + dt >= finPause) LancerManche();
                Dessiner();
                return;
            }

            bool reussie = false;
            Faute faute = !DansLeLieu(Cheval.transform.position) || !DansLeLieu(p) ? Faute.SortiDuRond : SuivreManche(dt, out reussie);
            if (faute != Faute.Aucune) FinirManche(false, faute);
            else if (reussie) FinirManche(true, Faute.Aucune);
            Dessiner();
        }

        void FinirManche(bool reussie, Faute faute)
        {
            // Une erreur permise (SeanceSaut) : la manche se refait, après la pause ; une de trop : la séance est ratée, et le temps d'attente court.
            if (!reussie && ErreursComptees && faute != Faute.SortiDuRond && faute != Faute.Abandon)
            {
                DerniereFaute = faute;
                Erreurs++;
                Eclairer(Rouge);
                Arreter();
                if (Erreurs <= ErreursPermises)
                {
                    EcrireObjectifManche();
                    finPause = Time.time + R.pause;
                    Progression = 0f;
                    return;
                }
                Resultats[Manche] = false;
                Manche++;
                EcrireObjectifManche();
                Finir(false, true);
                return;
            }
            DerniereFaute = faute;
            Resultats[Manche] = reussie;
            Eclairer(reussie ? Vert : Rouge);
            Manche++;
            // Une seule ligne d'objectif pour toute la séance : son point passe au vert (ou au rouge) ; elle n'est cochée qu'à la fin (Finir).
            EcrireObjectifManche();
            Arreter();
            // Il faut les réussir toutes : un raté finit l'essai. Le joueur resté dans le rond : elle RECOMMENCE (Benjamin, 2026-10-29) dès qu'il mène de nouveau
            // le cheval à la longe ; sorti du rond, c'est fini.
            if (!reussie)
            {
                if (DansLeLieu(mains.Joueur.transform.position)) Echouer();
                else Finir(false);
                return;
            }
            if (Manche >= R.manches) { Finir(true); return; }
            finPause = Time.time + R.pause;
            Progression = 0f;
        }

        // Raté, le joueur dans le rond : rien n'est gagné, et elle attend qu'il mène de nouveau le cheval pour recommencer les manches depuis la première.
        void Echouer()
        {
            EnRelance = true;
            finRouge = Time.time + 1.2f;
        }

        void Recommencer()
        {
            MontrerRelance(false);
            Objectifs.Cocher(ObjRelance);
            EnRelance = false;
            Relances++;
            Manche = 0;
            Resultats = new bool[R.manches];
            finPause = Time.time + R.pause;
            Progression = 0f;
        }

        // `attenteMemeRatee` : ratée avec trop d'erreurs (SeanceSaut) : le temps d'attente court quand même.
        void Finir(bool bonne, bool attenteMemeRatee = false)
        {
            if (Terminee) return;
            Terminee = true;
            Bonne = bonne;
            Arreter();
            // Ce qui restait à faire ne compte plus (la manche réussie vient d'être cochée).
            Objectifs.Retirer(ObjRelance);
            Objectifs.Retirer(ObjRond);
            if (bonne) Objectifs.Cocher(ObjManche);
            else Objectifs.Retirer(ObjManche);
            if (Cheval)
            {
                float avant = NiveauDuCheval();
                // Réussie : le palier suivant (SansErreur : du premier coup, sans recommencer). Ratée : rien.
                SansErreur = bonne && Relances == 0 && Erreurs == 0;
                Gain = bonne ? NiveauApresReussite(avant) - avant : 0f;
                if (Gain > 0f) FaireProgresser(Gain);
                // Réussie (ou ratée avec trop d'erreurs) : un temps avant de pouvoir recommencer (la fiche l'affiche).
                if (bonne || attenteMemeRatee) LancerAttente(R.attenteMinutes);
            }
            GainTotal += Gain;
            if (Courante == this) Courante = null;
            Dessiner();
            // L'image reste un instant (le dernier point vert ou rouge), puis s'en va.
            Destroy(gameObject, 2.5f);
        }

        protected virtual void OnDestroy()
        {
            if (Courante == this) Courante = null;
            if (canvas) Destroy(canvas);
        }

        void Eclairer(Color c)
        {
            eclat = c;
            finEclat = Time.time + 0.6f;
        }

        // ───── L'image (bas de l'écran, sans texte) ─────

        void Construire()
        {
            canvas = new GameObject("Image" + GetType().Name, typeof(Canvas), typeof(CanvasScaler));
            var cv = canvas.GetComponent<Canvas>();
            cv.renderMode = RenderMode.ScreenSpaceOverlay;
            cv.sortingOrder = 40;
            var scaler = canvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            racine = FabriqueUI.Rect("Seance", canvas.transform);
            // Sous le viseur (Benjamin, 2026-10-30 : l'anneau remplace la barre du débat) ; seulement quand la séance le veut (AnneauVisible : la selle, pendant le
            // débat ; il cachait la sangle quand il était là pendant qu'on selle). Les points des manches sont dans l'objectif (EcrireObjectifManche).
            FabriqueUI.Placer(racine, new Vector2(0.5f, 0.5f), new Vector2(0f, -160f), new Vector2(110f, 110f));
            fondAnneau = Disque(racine, "FondAnneau", IconesRoue.Anneau(0.78f), Vector2.zero, 110f, new Color(0f, 0f, 0f, 0.35f));
            anneau = Disque(racine, "Anneau", IconesRoue.Anneau(0.78f), Vector2.zero, 110f, Dore);
            anneau.type = Image.Type.Filled;
            anneau.fillMethod = Image.FillMethod.Radial360;
            anneau.fillOrigin = (int)Image.Origin360.Top;
            anneau.fillClockwise = true;
            Dessiner();
        }

        static Image Disque(RectTransform parent, string nom, Sprite image, Vector2 position, float taille, Color couleur)
        {
            var rect = FabriqueUI.Rect(nom, parent);
            FabriqueUI.Placer(rect, new Vector2(0.5f, 0.5f), position, new Vector2(taille, taille));
            var img = rect.gameObject.AddComponent<Image>();
            img.sprite = image;
            img.color = couleur;
            img.raycastTarget = false;
            return img;
        }

        void Dessiner()
        {
            if (!anneau) return;
            // Visible pendant la manche (si la séance le veut), et pendant l'éclat vert ou rouge qui la termine.
            bool eclatEnCours = Time.time < finEclat;
            racine.gameObject.SetActive(eclatEnCours || (!EnPause && !EnRelance && !Terminee && AnneauVisible));
            anneau.fillAmount = eclatEnCours ? 1f : Progression;
            anneau.color = eclatEnCours ? eclat : CouleurAnneau;
            fondAnneau.color = eclatEnCours ? new Color(eclat.r, eclat.g, eclat.b, 0.35f) : new Color(0f, 0f, 0f, 0.35f);
            racine.localScale = Vector3.one * (1f + 0.1f * SautAnneau);
        }
    }
}
