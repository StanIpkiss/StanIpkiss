using UnityEngine;

namespace Ranch
{
    // Le cheval MENÉ À LA LONGE selon sa compétence Mener (Benjamin, 2026-10-29 : sans elle, il ne se laisse pas faire, c'est au joueur de faire attention).
    // Voir Docs/Education.md « Mener ».
    // La FRÉQUENCE suit le niveau (Benjamin, 2026-10-30 : « 50 % = 2 fois en 35 s, 60 % = 2 fois en 45 s », tractions ET râles) : une valeur réglée par niveau
    // (`parMinuteA0`, `A30`, `A50`, `A60`, `A70`, `A100`, fois par minute ; en ligne droite entre deux), à intervalles réguliers (± `hasardIntervalle`). Les
    // RÂLES ont leur propre réglage (2026-10-30) : entre combien et combien de secondes, à chaque niveau (`secondesEntreRalesA0` … `A100`).
    //  - il TIRE SUR LA LONGE : il s'arrête, la tête haute, les oreilles couchées (RaleCheval lit `Resiste`) et RECULE en tirant, `dureeTraction` secondes. Au joueur de faire attention à la DISTANCE : se rapprocher de lui pour garder du mou. Tant que la corde est
    //    tendue pendant qu'il tire, l'écran VIBRE de plus en plus (Longe → Joueur.SecousseCamera, `Tirage` ; la corde ne change pas de couleur : Benjamin, 2026-10-29) ; au bout de `secondesAvantArrachage`, la longe
    //    TOMBE de la main (elle se lâche, elle traîne : on la reprend par la roue).
    //  - il RÂLE (Cheval.Raler) et à chaque râle il TIRE LA TÊTE : la corde tendue à ce moment-là prend un à-coup (la jauge monte d'un coup, l'écran
    //    vibre) ; elle ne tombe jamais sans cet avertissement.
    // (Avant, 2026-10-29 : il se plantait et ne s'arrêtait pas ; remplacé par la traction, choix de Benjamin.)
    // Réglages sur le prefab du cheval (Cheval > Mener En Main) ; Longe l'applique à chaque image (Appliquer), et lâche la longe quand elle tombe.
    [System.Serializable]
    public class MenerEnMain
    {
        [Header("Il tire sur la longe")]
        [Tooltip("Combien de fois par minute il tire sur la longe, à chaque niveau de Mener (les râles : plus bas) ; entre deux niveaux, le jeu passe de l'un " +
                 "à l'autre en douceur. Benjamin : 50 % → 2 fois en 35 s (3,43), 60 % → 2 fois en 45 s (2,67).")]
        [Min(0f)] public float parMinuteA0 = 7.5f;
        [Min(0f)] public float parMinuteA30 = 4.98f;
        [Min(0f)] public float parMinuteA50 = 3.43f;
        [Min(0f)] public float parMinuteA60 = 2.67f;
        [Min(0f)] public float parMinuteA70 = 1.92f;
        [Min(0f)] public float parMinuteA100 = 0f;
        [Header("Il râle (mené)")]
        [Tooltip("Entre combien et combien de SECONDES il râle (au hasard entre les deux), à chaque niveau de Mener ; entre deux niveaux, le jeu passe de l'un à " +
                 "l'autre en douceur ; (0, 0) : il ne râle plus. Au départ : le même rythme que les tractions.")]
        public Vector2 secondesEntreRalesA0 = new Vector2(6.8f, 9.2f);
        public Vector2 secondesEntreRalesA30 = new Vector2(10.2f, 13.8f);
        public Vector2 secondesEntreRalesA50 = new Vector2(14.9f, 20.1f);
        public Vector2 secondesEntreRalesA60 = new Vector2(19.1f, 25.9f);
        public Vector2 secondesEntreRalesA70 = new Vector2(26.6f, 35.9f);
        public Vector2 secondesEntreRalesA100 = Vector2.zero;
        [Header("Ses tractions")]
        [Tooltip("L'écart entre deux tractions varie de ± cette part (0 : pile régulier).")]
        [Range(0f, 0.5f)] public float hasardIntervalle = 0.15f;
        [Tooltip("Secondes qu'il tire (au hasard entre les deux).")]
        public Vector2 dureeTraction = new Vector2(2.5f, 4f);
        [Tooltip("Secondes de corde tendue pendant qu'il tire avant que la longe tombe de la main (l'écran vibre de plus en plus).")]
        [Range(0.3f, 8f)] public float secondesAvantArrachage = 2f;
        [Tooltip("Quand il tire la tête (à chaque râle) : si la corde est plus tendue que cette part de sa longueur, elle prend un à-coup (l'écran vibre " +
                 "d'un coup : `partCoupDeTete` de la jauge) ; jamais elle ne tombe sans prévenir.")]
        [Range(0.3f, 1f)] public float tensionCoupDeTete = 0.97f;
        [Range(0f, 0.9f)] public float partCoupDeTete = 0.5f;
        [Tooltip("La vibration de l'écran (degrés) quand la corde est tendue pendant qu'il tire : au début, et juste avant qu'elle tombe.")]
        public Vector2 secousseEcran = new Vector2(0.4f, 2.5f);
        [Tooltip("Le joueur collé à lui (son corps à moins de tant de mètres de l'anneau du licol) : il recule pour garder ses distances, et le temps d'une manche ne " +
                 "court pas (Benjamin, 2026-10-30 : « si le joueur ne fait que marcher sur le cheval, il gagne à tous les coups » : collé, la corde n'était jamais tendue).")]
        [Range(0.2f, 1.5f)] public float distanceTropPres = 0.7f;
        [Tooltip("Quand il tire, la corde tendue : il entraîne le joueur vers lui à cette vitesse (m/s), et ne lâche pas tant qu'elle reste tendue (rester planté = " +
                 "la longe finit par tomber ; aller vers lui redonne du mou).")]
        [Range(0f, 2f)] public float vitesseEntraine = 0.7f;
        [Header("Il s'écarte quand on fonce sur lui")]
        [Tooltip("Mener pas encore à 100 % : le joueur qui arrive sur lui (son corps à moins de `distanceEcart` m de l'anneau, en s'approchant à plus de " +
                 "`vitesseApproche` m/s) le fait s'ÉCARTER d'un côté, à gauche ou à droite au hasard, `dureeEcart` s, à l'allure `allureEcart` (0 pas, 1 trot) ; " +
                 "si la corde se tend pendant ce temps, c'est comme quand il tire (l'écran vibre, puis elle tombe). Benjamin, 2026-10-30 : « si j'avance face au " +
                 "cheval, le joueur ne peut jamais perdre » : il reculait tout droit devant lui, la corde jamais tendue.")]
        [Range(0.3f, 3f)] public float distanceEcart = 1.3f;
        [Range(0f, 2f)] public float vitesseApproche = 0.6f;
        public Vector2 dureeEcart = new Vector2(1.5f, 2.5f);
        [Range(0, 2)] public int allureEcart = 1;

        float finTraction = -1f, prochaineTraction = -1f, prochainRale = -1f, tirage, finEcart = -1f, sensEcart = 1f;
        int ralesVus = -1;

        // Combien de fois par minute (tractions, et râles) à ce niveau de Mener (0 à 100) : les valeurs réglées à 0, 30, 50, 60, 70 et 100 %, et entre deux, en
        // ligne droite.
        // Entre combien et combien de secondes il râle à ce niveau (zéro : jamais) : entre deux niveaux, la fréquence passe de l'un à l'autre en ligne droite (on
        // passe par les fréquences pour pouvoir aller jusqu'à « jamais »), l'écart entre le plus court et le plus long aussi.
        public Vector2 SecondesEntreRales(float niveau)
        {
            float[] niveaux = { 0f, 30f, 50f, 60f, 70f, 100f };
            Vector2[] valeurs = { secondesEntreRalesA0, secondesEntreRalesA30, secondesEntreRalesA50, secondesEntreRalesA60, secondesEntreRalesA70, secondesEntreRalesA100 };
            niveau = Mathf.Clamp(niveau, 0f, 100f);
            int i = 1;
            while (i < niveaux.Length - 1 && niveau > niveaux[i]) i++;
            float t = Mathf.InverseLerp(niveaux[i - 1], niveaux[i], niveau);
            Vector2 a = valeurs[i - 1], b = valeurs[i];
            float Frequence(Vector2 v) => v.y > 0f ? 2f / (Mathf.Max(0f, v.x) + v.y) : 0f;
            float Rapport(Vector2 v) => v.y > 0f && v.x > 0f ? v.y / v.x : 1f;
            float frequence = Mathf.Lerp(Frequence(a), Frequence(b), t);
            if (frequence <= 1e-4f) return Vector2.zero;
            float rapport = Mathf.Lerp(Rapport(a), Rapport(b), t), milieu = 1f / frequence;
            float court = 2f * milieu / (1f + rapport);
            return new Vector2(court, court * rapport);
        }

        public float ParMinute(float niveau)
        {
            float[] niveaux = { 0f, 30f, 50f, 60f, 70f, 100f };
            float[] valeurs = { parMinuteA0, parMinuteA30, parMinuteA50, parMinuteA60, parMinuteA70, parMinuteA100 };
            niveau = Mathf.Clamp(niveau, 0f, 100f);
            for (int i = 1; i < niveaux.Length; i++)
                if (niveau <= niveaux[i]) return Mathf.Lerp(valeurs[i - 1], valeurs[i], Mathf.InverseLerp(niveaux[i - 1], niveaux[i], niveau));
            return parMinuteA100;
        }

        public bool EnTraction => Time.time < finTraction;
        // Il résiste (il tire) : la tête haute, les oreilles couchées (RaleCheval).
        public bool Resiste => EnTraction || EnEcart;
        // Le joueur est collé à lui (SeanceMener ne compte pas ce temps-là).
        public bool TropPres { get; private set; }
        // Il tire, la corde tendue : il entraîne le joueur vers lui (Longe le déplace de `vitesseEntraine` m/s).
        public bool Entraine { get; private set; }
        // Il s'écarte d'un côté (le joueur fonçait sur lui).
        public bool EnEcart => Time.time < finEcart;
        // Il recule en tirant, ou parce que le joueur le serre de trop près (pas pendant qu'il s'écarte) : Longe le dit au cheval.
        public bool Recule => (EnTraction || TropPres) && !EnEcart;
        // 0 à 1 : la corde tendue pendant qu'il tire (l'écran vibre) ; 1 : elle tombe.
        public float Tirage => Mathf.Clamp01(tirage / Mathf.Max(0.1f, secondesAvantArrachage));
        // La vibration de l'écran à cette image (degrés ; 0 : rien).
        public float Secousse => tirage > 0f ? Mathf.Lerp(secousseEcran.x, secousseEcran.y, Tirage) : 0f;
        // Pour le banc et la séance.
        public int Tractions { get; private set; }
        public int Rales { get; private set; }
        public int CoupsDeTete { get; private set; }
        public int Arrachages { get; private set; }
        public int Ecarts { get; private set; }

        // Une image de mené : `distance` main-anneau (à plat), `longueur` de la longe, `retient` : la corde a dû le retenir à l'image d'avant (tendue),
        // `distanceJoueur` corps du joueur-anneau, `vitesseJoueur` son déplacement (m/s, à plat). Modifie ce que la longe demande au cheval ; vrai si la longe
        // tombe de la main (la longe se lâche alors).
        public bool Appliquer(Cheval cheval, Transform joueur, Vector3 vitesseJoueur, float distance, float longueur, bool retient, float distanceJoueur, float dt,
                              ref bool avancer, ref float direction, ref int allure)
        {
            float tension = retient ? 1f : distance / Mathf.Max(0.1f, longueur);

            // Il se débat (SeanceSelle, sellé) : il part dans le rond vers un point au hasard autour du joueur, en change souvent ; la longe tendue, il entraîne le
            // joueur (il faut le suivre) ; elle ne tombe pas, il ne tire pas comme d'habitude.
            if (EnDebat)
            {
                TropPres = false;
                finTraction = finEcart = -1f;
                tirage = 0f;
                Vector3 versCible = cibleDebat - cheval.transform.position;
                versCible.y = 0f;
                if (Time.time >= prochainChangementDebat || versCible.magnitude < 0.8f)
                {
                    // À l'opposé du joueur (±70°) : il tire sur la longe et l'entraîne ; tout autour, il passait sur lui (la caméra dans le cheval, banc du 2026-10-30).
                    Vector3 fuite = cheval.transform.position - joueur.position;
                    fuite.y = 0f;
                    if (fuite.sqrMagnitude < 0.01f) fuite = cheval.transform.forward;
                    Vector3 sens = Quaternion.AngleAxis(Random.Range(-70f, 70f), Vector3.up) * fuite.normalized;
                    Vector3 p = joueur.position + sens * Random.Range(distanceDebat.x, distanceDebat.y);
                    Vector3 depuisCentre = p - centreDebat;
                    depuisCentre.y = 0f;
                    if (depuisCentre.magnitude > rayonDebat) p = centreDebat + depuisCentre.normalized * rayonDebat;
                    cibleDebat = p;
                    prochainChangementDebat = Time.time + Random.Range(changementDebat.x, changementDebat.y);
                    versCible = cibleDebat - cheval.transform.position;
                    versCible.y = 0f;
                }
                float cap = Vector3.SignedAngle(Vector3.ProjectOnPlane(cheval.transform.forward, Vector3.up), versCible, Vector3.up);
                direction = Mathf.Clamp(cap / 35f, -1f, 1f);
                avancer = true;
                allure = allureDebat;
                Entraine = tension > 0.9f;
                return false;
            }
            // Collé à lui (le corps du joueur à moins de `distanceTropPres` de l'anneau) : il recule (Recule) et n'avance pas vers le joueur.
            TropPres = distanceJoueur < distanceTropPres;
            if (TropPres) avancer = false;
            // Sur tout le niveau : il tire et râle de moins en moins, et ne cesse tout à fait qu'à 100 % (pas dès l'acquis, 70).
            float parMinute = ParMinute(cheval.Education.Niveau(CompetenceDeBase.Mener));
            float mauvais = parMinute > 0f ? 1f : 0f;
            if (ralesVus < 0) ralesVus = cheval.Rales;

            // Les tractions à intervalles réguliers (60 / parMinute s, ± le hasard).
            if (parMinute > 0f)
            {
                float intervalle = 60f / parMinute;
                float Ecart() => intervalle * Random.Range(1f - hasardIntervalle, 1f + hasardIntervalle);
                if (prochaineTraction < 0f) prochaineTraction = Time.time + Ecart();
                // Le niveau a monté (une séance) : l'échéance trop lointaine est ramenée à l'intervalle d'aujourd'hui.
                prochaineTraction = Mathf.Min(prochaineTraction, Time.time + intervalle * (1f + hasardIntervalle));
                if (!EnTraction && Time.time >= prochaineTraction)
                {
                    finTraction = Time.time + Random.Range(dureeTraction.x, dureeTraction.y);
                    prochaineTraction = Time.time + Ecart();
                    Tractions++;
                }
            }
            else prochaineTraction = -1f;

            // Les râles, à leur rythme à eux (Benjamin, 2026-10-30 : « régler le nombre où il râle, entre x et x temps ») : entre les deux valeurs de son niveau.
            Vector2 ecartRale = SecondesEntreRales(cheval.Education.Niveau(CompetenceDeBase.Mener));
            if (ecartRale.y > 0f)
            {
                if (prochainRale < 0f) prochainRale = Time.time + Random.Range(ecartRale.x, ecartRale.y) * 0.5f;
                prochainRale = Mathf.Min(prochainRale, Time.time + ecartRale.y);
                if (Time.time >= prochainRale)
                {
                    // Pas deux râles à moins de 2 s (le geste dure 1,6 s).
                    if (cheval.Raler(false, Mathf.Min(2f, ecartRale.x))) Rales++;
                    prochainRale = Time.time + Random.Range(ecartRale.x, ecartRale.y);
                }
            }
            else prochainRale = -1f;

            // Le joueur fonce sur lui : il s'écarte d'un côté (pas tant qu'il tire ; une seconde de répit entre deux écarts).
            Vector3 loin = cheval.transform.position - joueur.position;
            loin.y = 0f;
            float approche = loin.sqrMagnitude > 0.0001f ? Vector3.Dot(vitesseJoueur, loin.normalized) : 0f;
            if (parMinute > 0f && !EnEcart && !EnTraction && Time.time > finEcart + 1f && distanceJoueur < distanceEcart && approche > vitesseApproche)
            {
                finEcart = Time.time + Random.Range(dureeEcart.x, dureeEcart.y);
                sensEcart = Random.value < 0.5f ? -1f : 1f;
                Ecarts++;
            }

            bool tendue = false;
            if (EnEcart)
            {
                // En biais, loin du joueur, de son côté : il tourne vers ce cap et part (au trot par défaut).
                Vector3 voulu = (Vector3.Cross(Vector3.up, loin.normalized) * sensEcart + loin.normalized * 0.4f).normalized;
                float angle = Vector3.SignedAngle(Vector3.ProjectOnPlane(cheval.transform.forward, Vector3.up), voulu, Vector3.up);
                direction = Mathf.Clamp(angle / 30f, -1f, 1f);
                avancer = true;
                allure = allureEcart;
                tendue = tension > 0.97f;
            }
            else if (EnTraction)
            {
                // Il n'avance plus vers le joueur : il recule (Recule), face à lui. Tant que la corde est tendue, il ne lâche pas (Benjamin, 2026-10-30 : « si je ne
                // bouge pas et que le cheval se débat, rien ne se passe » : chaque traction finissait avant la jauge pleine, 92 % au plus) ; et il entraîne le
                // joueur (Entraine, appliqué par Longe).
                avancer = false;
                direction = 0f;
                // Tendue dès 90 % de la longueur : en entraînant le joueur, la corde se détendait une image sur deux (la jauge retombait, 30 % au plus).
                tendue = tension > 0.9f;
                if (tendue) finTraction = Mathf.Max(finTraction, Time.time + 0.3f);
            }
            Entraine = tendue && EnTraction;

            // La traction monte tant que la corde est tendue pendant qu'il tire (ou s'écarte), redescend (deux fois plus vite) quand on se rapproche.
            tirage = tendue ? tirage + dt : Mathf.Max(0f, tirage - 2f * dt);
            // Un râle (le sien, ou un râle sans raison) : il tire la tête. La corde tendue à ce moment-là prend un à-coup (`partCoupDeTete` de la jauge : l'écran
            // vibre d'un coup) mais ne tombe JAMAIS sans prévenir (Benjamin, 2026-10-29 : « je n'ai eu aucun feedback que la longe allait
            // lâcher » : avant, ce coup de tête la faisait tomber d'un coup) ; seule la jauge pleine, après son avertissement, la fait tomber.
            if (cheval.Rales != ralesVus)
            {
                ralesVus = cheval.Rales;
                if (mauvais > 0f)
                {
                    CoupsDeTete++;
                    if (tension > tensionCoupDeTete && !EnTraction)
                        tirage = Mathf.Min(Mathf.Max(tirage, partCoupDeTete * secondesAvantArrachage), 0.9f * secondesAvantArrachage);
                }
            }
            bool tombe = tirage >= secondesAvantArrachage;
            if (tombe)
            {
                Arrachages++;
                tirage = 0f;
                finTraction = finEcart = -1f;
            }
            return tombe;
        }

        // ───── Le débat (SeanceSelle : sellé, on le fait marcher, il se débat) ─────
        public bool EnDebat { get; private set; }
        Vector3 centreDebat, cibleDebat;
        float rayonDebat, prochainChangementDebat;
        Vector2 distanceDebat, changementDebat;
        int allureDebat;

        public void CommencerDebat(Vector3 centre, float rayon, Vector2 distance, Vector2 changement, int allure)
        {
            EnDebat = true;
            centreDebat = centre;
            rayonDebat = rayon;
            distanceDebat = distance;
            changementDebat = changement;
            allureDebat = allure;
            prochainChangementDebat = -1f;
            cibleDebat = centre;
        }

        public void FinirDebat()
        {
            EnDebat = false;
            Entraine = false;
        }

        // La longe n'est plus tenue : il redevient calme.
        public void Oublier()
        {
            EnDebat = false;
            finTraction = finEcart = -1f;
            prochaineTraction = prochainRale = -1f;
            TropPres = Entraine = false;
            tirage = 0f;
            ralesVus = -1;
        }
    }
}
