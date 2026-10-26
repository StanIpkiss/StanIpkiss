using UnityEngine;

namespace Ranch
{
    // Le mouvement du cheval, calculé (pas d'animation faite à la main) : à chaque allure ses foulées (les jambes
    // balancent dans l'ordre de l'allure : quatre temps au pas, les diagonales ensemble au trot, trois temps au galop),
    // le dos qui monte et descend, le corps qui bascule, la tête qui hoche ; d'une allure à l'autre, tout se mélange
    // selon la vitesse. Il se penche dans les virages, suit la pente, se cabre en sautant, replie les jambes en l'air et
    // se tasse en retombant. Dans le sable (SolPoussiereux), ses sabots soulèvent la poussière.
    // Le cavalier ressent tout ça : ses yeux sont dans le modèle, et Cheval lui passe le tangage et le roulis.
    // Posé sur le prefab Chevaux/Cheval, à côté de Cheval, qui l'anime avant de placer le cavalier.
    public class AnimationCheval : MonoBehaviour
    {
        [System.Serializable]
        public struct Foulee
        {
            [Tooltip("Longueur d'une foulée (m) : avec la vitesse, elle donne le rythme.")]
            public float longueur;
            [Tooltip("Balancement des jambes (degrés).")]
            public float jambes;
            [Tooltip("Les genoux plient quand la jambe revient vers l'avant (degrés).")]
            public float genoux;
            [Tooltip("Le dos monte et descend de tant (m).")]
            public float rebond;
            [Tooltip("Le corps bascule d'avant en arrière (degrés) : le « cheval à bascule » du galop.")]
            public float bascule;
            [Tooltip("La tête hoche (degrés).")]
            public float tete;
        }

        [SerializeField] Cheval cheval;
        [Tooltip("Le corps : tout ce qui bouge avec le dos (selle, cou, jambes, yeux du cavalier). Pivot au milieu du corps.")]
        [SerializeField] Transform modele;
        [SerializeField] Transform cou;
        [SerializeField] Transform queue;
        [Tooltip("Les jambes, pivot à l'épaule ou à la hanche : avant gauche, avant droite, arrière gauche, arrière droite.")]
        [SerializeField] Transform[] jambes = new Transform[4];
        [Tooltip("Le bas des jambes, pivot au genou (même ordre).")]
        [SerializeField] Transform[] canons = new Transform[4];
        [Tooltip("La poussière des sabots (simulée dans le monde : lâchée à chaque mètre parcouru).")]
        [SerializeField] ParticleSystem poussiere;

        [Header("Foulées (dans l'ordre des allures du cheval : pas, trot, galop)")]
        [SerializeField] Foulee[] foulees =
        {
            new Foulee { longueur = 1.7f, jambes = 18f, genoux = 30f, rebond = 0.025f, bascule = 0.8f, tete = 5f },
            new Foulee { longueur = 2.6f, jambes = 28f, genoux = 50f, rebond = 0.07f, bascule = 1f, tete = 1.5f },
            new Foulee { longueur = 3.6f, jambes = 40f, genoux = 65f, rebond = 0.08f, bascule = 4f, tete = 8f },
        };

        [Header("Virages, pente, saut")]
        [Tooltip("Part de l'inclinaison « physique » dans un virage (vitesse × rotation, comme une moto) : 0, il reste droit.")]
        [SerializeField, Range(0f, 1.5f)] float penchementVirage = 0.6f;
        [Tooltip("Inclinaison maximum dans un virage (degrés).")]
        [SerializeField, Min(0f)] float roulisMax = 12f;
        [Tooltip("En l'air, il se cabre en montant et plonge en descendant : degrés par m/s de vitesse verticale.")]
        [SerializeField, Min(0f)] float cabreSaut = 2f;
        [Tooltip("Quand il s'élance (talonné avec [Maj]), son avant se lève de tant (degrés) : il pousse avec l'arrière-main.")]
        [SerializeField, Min(0f)] float cabreElan = 5f;
        [Tooltip("Tassement (m) par m/s de vitesse de chute, à l'atterrissage.")]
        [SerializeField, Min(0f)] float tassement = 0.02f;
        [SerializeField, Min(0f)] float tassementMax = 0.15f;
        [Tooltip("Secondes pour se redresser après un atterrissage.")]
        [SerializeField, Min(0.01f)] float dureeTassement = 0.25f;

        [Header("Arrêt glissé (freiner au galop)")]
        [Tooltip("Il s'assoit sur les postérieurs : le corps bascule en arrière de tant (degrés).")]
        [SerializeField, Min(0f)] float inclinaisonGlisse = 16f;
        [Tooltip("La croupe descend de tant (m).")]
        [SerializeField, Min(0f)] float creuxGlisse = 0.14f;
        [Tooltip("Poussière lâchée par seconde pendant la glisse, dans le sable.")]
        [SerializeField, Min(0f)] float poussiereGlisse = 160f;

        [Header("Poussière (dans le sable)")]
        [Tooltip("Bouffées lâchées par mètre parcouru, au galop (moins au pas).")]
        [SerializeField, Min(0f)] float poussiereParMetre = 3f;
        [Tooltip("Bouffées lâchées d'un coup à l'atterrissage.")]
        [SerializeField, Min(0)] int poussiereAtterrissage = 25;

        // Ce que le cavalier ressent : tangage (degrés, positif : le nez plonge) et roulis (positif : penché à gauche).
        public float Tangage { get; private set; }
        public float Roulis { get; private set; }

        // Le décalage de chaque jambe dans la foulée (0 à 1), par allure, dans l'ordre AvG, AvD, ArG, ArD.
        static readonly float[][] Decalages =
        {
            new[] { 0.25f, 0.75f, 0f, 0.5f },   // pas : arrière gauche, avant gauche, arrière droit, avant droit
            new[] { 0f, 0.5f, 0.5f, 0f },       // trot : les diagonales ensemble
            new[] { 0.55f, 0.65f, 0f, 0.12f },  // galop : les deux postérieurs, les deux antérieurs, puis la suspension
        };

        Vector3 positionModele;
        Quaternion rotationCou, rotationQueue;
        Quaternion[] rotationsJambes, rotationsCanons;
        float phase, pente, penche, cabre, enLAir, creux, retourCreux, vitesseChute, glisse, refus, cabrage, ruade, tension, detente, soupir;
        Transform[] oreilles = new Transform[0];
        Quaternion[] rotationsOreilles = new Quaternion[0];
        bool etaitAuSol = true;
        Collider dernierSol;
        SolPoussiereux sable;
        float[] poids = new float[0];

        void Awake()
        {
            // La pose du prefab est la pose de repos : tout le mouvement s'y ajoute.
            positionModele = modele.localPosition;
            rotationCou = cou ? cou.localRotation : Quaternion.identity;
            rotationQueue = queue ? queue.localRotation : Quaternion.identity;
            // Les oreilles (enfants du cou) : elles se couchent en arrière quand il est tendu.
            var liste = new System.Collections.Generic.List<Transform>();
            if (cou) foreach (var enfant in cou.GetComponentsInChildren<Transform>(true)) if (enfant.name == "Oreille") liste.Add(enfant);
            oreilles = liste.ToArray();
            rotationsOreilles = new Quaternion[oreilles.Length];
            for (int i = 0; i < oreilles.Length; i++) rotationsOreilles[i] = oreilles[i].localRotation;
            rotationsJambes = new Quaternion[jambes.Length];
            rotationsCanons = new Quaternion[canons.Length];
            for (int i = 0; i < jambes.Length; i++) rotationsJambes[i] = jambes[i] ? jambes[i].localRotation : Quaternion.identity;
            for (int i = 0; i < canons.Length; i++) rotationsCanons[i] = canons[i] ? canons[i].localRotation : Quaternion.identity;
        }

        public void Animer(float dt)
        {
            if (dt <= 0f || !modele) return;
            float v = Mathf.Abs(cheval.Vitesse);
            PoidsAllures(v, out float elan);
            float longueur = 0f;
            for (int i = 0; i < poids.Length; i++) longueur += poids[i] * foulees[i].longueur;
            phase = Mathf.Repeat(phase + v / Mathf.Max(0.1f, longueur) * dt, 1f);
            float a = phase * Mathf.PI * 2f;

            // Le dos, la bascule et la tête, allure par allure.
            float rebond = 0f, bascule = 0f, hoche = 0f;
            for (int i = 0; i < poids.Length; i++)
            {
                if (poids[i] <= 0f) continue;
                var f = foulees[i];
                switch (Mathf.Min(i, 2))
                {
                    case 0: // pas : deux petites montées par foulée, la tête accompagne chaque pas
                        rebond += poids[i] * f.rebond * 0.5f * Mathf.Cos(2f * a);
                        bascule += poids[i] * f.bascule * Mathf.Sin(2f * a);
                        hoche += poids[i] * f.tete * Mathf.Sin(2f * a);
                        break;
                    case 1: // trot : deux rebonds secs par foulée, la tête presque immobile
                        rebond += poids[i] * f.rebond * (Mathf.Abs(Mathf.Sin(a)) - 0.5f);
                        bascule += poids[i] * f.bascule * Mathf.Sin(2f * a);
                        hoche += poids[i] * f.tete * Mathf.Sin(2f * a);
                        break;
                    default: // galop : une grande vague par foulée, la tête à contretemps du dos
                        rebond += poids[i] * f.rebond * 0.5f * Mathf.Sin(a);
                        bascule += poids[i] * f.bascule * Mathf.Sin(a + Mathf.PI / 2f);
                        hoche += poids[i] * f.tete * Mathf.Sin(a + Mathf.PI);
                        break;
                }
            }
            rebond *= elan;
            bascule *= elan;
            hoche *= elan;

            Atterrir(dt);
            SuivrePente(dt);
            Pencher(dt);
            enLAir = Mathf.MoveTowards(enLAir, cheval.AuSol ? 0f : 1f, dt / 0.15f);
            float cabreVoulu = cheval.AuSol ? 0f : Mathf.Clamp(-cheval.VitesseVerticale * cabreSaut, -15f, 15f);
            cabre = Mathf.Lerp(cabre, cabreVoulu, 1f - Mathf.Exp(-12f * dt));

            // La glisse : il s'assoit (0 à 1, qui monte vite et redescend doucement).
            // (Mal éduqué, il s'assoit moins : la pose est moins marquée.)
            glisse = Mathf.MoveTowards(glisse, cheval.Glisse ? Mathf.Lerp(0.35f, 1f, cheval.QualiteGlisse) : 0f, dt / (cheval.Glisse ? 0.12f : 0.35f));
            // Le refus : la tête se lève et secoue, le corps se raidit (il ne tient pas compte du frein).
            refus = Mathf.MoveTowards(refus, cheval.EnRefus ? 1f : 0f, dt / 0.15f);
            // Mal éduqué, la glisse est brouillonne : il se balance d'un côté à l'autre.
            float tremblement = glisse * (1f - cheval.QualiteGlisse) * Mathf.Sin(Time.time * 13f) * 7f;
            // La peur : il cabre (l'avant se lève, les antérieurs se plient) ou il rue (l'arrière part en l'air, l'avant plonge) ; tendu, la tête haute.
            cabrage = Mathf.MoveTowards(cabrage, cheval.Cabrage, dt / 0.15f);
            ruade = Mathf.MoveTowards(ruade, cheval.Ruade, dt / 0.1f);
            tension = Mathf.MoveTowards(tension, cheval.Tension, dt / 0.35f);
            // Détendu (caressé) : la tête descend, les oreilles tombent de côté.
            detente = Mathf.MoveTowards(detente, cheval.Detente, dt / 0.6f);
            // Un souffle (signe de confiance) : la tête s'abaisse un instant et les oreilles se tournent vers le joueur.
            soupir = Mathf.MoveTowards(soupir, cheval.Soupir, dt / 0.18f);
            Tangage = pente + bascule + cabre - cabreElan * cheval.Elan - inclinaisonGlisse * glisse - 6f * refus - 34f * cabrage + 17f * ruade;
            Roulis = penche + tremblement;
            modele.localPosition = positionModele + Vector3.up * (rebond + creux - creuxGlisse * glisse + 0.12f * cabrage + 0.05f * ruade);
            modele.localRotation = Quaternion.Euler(Tangage, 0f, Roulis);
            if (cou) cou.localRotation = rotationCou * Quaternion.Euler(hoche - cabre * 0.5f - 10f * glisse - 25f * refus + Mathf.Sin(Time.time * 16f) * 7f * refus - 20f * cabrage + 24f * ruade - 14f * tension + 9f * Mathf.Clamp01(0.3f - tension) + 26f * detente + 28f * soupir, Mathf.Sin(Time.time * 11f) * 9f * refus, 0f);
            // Les oreilles : en avant, curieuses, quand il est détendu ; plaquées en arrière quand il est tendu.
            for (int i = 0; i < oreilles.Length; i++) if (oreilles[i]) oreilles[i].localRotation = rotationsOreilles[i] * Quaternion.Euler(Mathf.Lerp(Mathf.Lerp(-14f, 58f, tension), 14f, detente) - 30f * soupir, 0f, (i % 2 == 0 ? 1f : -1f) * 24f * detente);
            if (queue) queue.localRotation = rotationQueue * Quaternion.Euler(8f * elan * Mathf.Sin(a) - 25f * enLAir, 0f, 6f * elan * Mathf.Sin(a + 1f) + 16f * tension * Mathf.Sin(Time.time * 9f));
            AnimerJambes(poids, elan, a);
            Poussiere(v, elan);
        }

        // La part de chaque allure dans « poids » (somme 1) selon la vitesse, et l'élan (0 à l'arrêt, 1 dès le pas).
        void PoidsAllures(float v, out float elan)
        {
            int n = Mathf.Min(foulees.Length, cheval.NombreAllures);
            if (poids.Length != n) poids = new float[n];
            elan = 0f;
            if (n == 0) return;
            elan = Mathf.Clamp01(v / Mathf.Max(0.01f, cheval.VitesseAllure(0)));
            System.Array.Clear(poids, 0, n);
            poids[n - 1] = 1f;
            for (int i = 0; i < n - 1; i++)
            {
                float bas = cheval.VitesseAllure(i), haut = cheval.VitesseAllure(i + 1);
                if (v > haut) continue;
                float t = Mathf.InverseLerp(bas, haut, v);
                poids[n - 1] = 0f;
                poids[i] = 1f - t;
                poids[i + 1] = t;
                break;
            }
        }

        // Chaque jambe balance dans l'ordre de l'allure ; le genou plie quand elle revient vers l'avant. En l'air, les
        // antérieurs se replient sous le poitrail et les postérieurs s'étirent derrière.
        void AnimerJambes(float[] poids, float elan, float a)
        {
            for (int k = 0; k < jambes.Length && k < 4; k++)
            {
                float angle = 0f, pli = 0f;
                for (int i = 0; i < poids.Length; i++)
                {
                    if (poids[i] <= 0f) continue;
                    float b = a + Decalages[Mathf.Min(i, 2)][k] * Mathf.PI * 2f;
                    // Angle positif : le sabot part vers l'arrière (appui) ; il revient vers l'avant quand l'angle baisse.
                    angle += poids[i] * foulees[i].jambes * Mathf.Sin(b);
                    pli += poids[i] * foulees[i].genoux * Mathf.Max(0f, -Mathf.Cos(b));
                }
                bool avant = k < 2;
                angle = Mathf.Lerp(angle * elan, avant ? -45f : 30f, enLAir);
                pli = Mathf.Lerp(pli * elan, avant ? 90f : 40f, enLAir);
                // Glisse : les antérieurs tendus devant, les postérieurs sous le corps, jarrets pliés.
                angle = Mathf.Lerp(angle, avant ? -30f : -40f, glisse);
                pli = Mathf.Lerp(pli, avant ? 15f : 35f, glisse);
                // Cabré : les antérieurs repliés devant, les postérieurs plantés. Rué : les postérieurs lancés en arrière et en haut, les antérieurs plantés.
                angle = Mathf.Lerp(angle, avant ? -75f : 8f, cabrage);
                pli = Mathf.Lerp(pli, avant ? 115f : 5f, cabrage);
                angle = Mathf.Lerp(angle, avant ? 4f : 85f, ruade);
                pli = Mathf.Lerp(pli, avant ? 5f : 14f, ruade);
                if (jambes[k]) jambes[k].localRotation = rotationsJambes[k] * Quaternion.Euler(angle, 0f, 0f);
                if (k < canons.Length && canons[k]) canons[k].localRotation = rotationsCanons[k] * Quaternion.Euler(pli, 0f, 0f);
            }
        }

        // À l'atterrissage : il se tasse selon la chute, et le sable vole.
        void Atterrir(float dt)
        {
            if (!cheval.AuSol) vitesseChute = cheval.VitesseVerticale;
            if (cheval.AuSol && !etaitAuSol)
            {
                creux = -Mathf.Min(tassementMax, Mathf.Max(0f, -vitesseChute - 2f) * tassement);
                if (SurLeSable() && poussiere) poussiere.Emit(Mathf.RoundToInt(poussiereAtterrissage * sable.Quantite));
            }
            etaitAuSol = cheval.AuSol;
            creux = Mathf.SmoothDamp(creux, 0f, ref retourCreux, dureeTassement);
        }

        // Le nez suit la pente : la hauteur du sol sous les antérieurs et sous les postérieurs.
        void SuivrePente(float dt)
        {
            float voulue = 0f;
            if (cheval.AuSol && SolEn(transform.forward, out float devant) && SolEn(-transform.forward, out float derriere))
                voulue = Mathf.Clamp(Mathf.Atan2(derriere - devant, 1.6f) * Mathf.Rad2Deg, -25f, 25f);
            pente = Mathf.Lerp(pente, voulue, 1f - Mathf.Exp(-8f * dt));
        }

        bool SolEn(Vector3 decalage, out float hauteur)
        {
            hauteur = 0f;
            var depart = transform.position + decalage * 0.8f + Vector3.up * 1f;
            if (!Physics.Raycast(depart, Vector3.down, out var impact, 2.5f, ~0, QueryTriggerInteraction.Ignore)) return false;
            hauteur = impact.point.y;
            return true;
        }

        // Dans un virage, il se penche vers l'intérieur, d'autant plus qu'il va vite.
        void Pencher(float dt)
        {
            float physique = Mathf.Atan(cheval.Vitesse * cheval.VitesseLacet * Mathf.Deg2Rad / 9.81f) * Mathf.Rad2Deg;
            float voulu = Mathf.Clamp(-physique * penchementVirage, -roulisMax, roulisMax);
            penche = Mathf.Lerp(penche, voulu, 1f - Mathf.Exp(-6f * dt));
        }

        // La poussière : lâchée au fil des mètres parcourus, seulement au sol et dans le sable, plus forte au galop.
        void Poussiere(float v, float elan)
        {
            if (!poussiere) return;
            var emission = poussiere.emission;
            bool active = cheval.AuSol && SurLeSable() && elan > 0.01f;
            float galop = Mathf.InverseLerp(cheval.VitesseAllure(0), cheval.VitesseAllure(cheval.NombreAllures - 1), v);
            emission.rateOverDistance = active ? poussiereParMetre * Mathf.Lerp(0.3f, 1f, galop) * sable.Quantite : 0f;
            // Pendant la glisse, la poussière monte en gerbe (en plus, et même quand il ralentit).
            bool glissade = glisse > 0.05f && cheval.AuSol && SurLeSable();
            emission.rateOverTime = glissade ? poussiereGlisse * glisse * sable.Quantite : 0f;
            if (active || glissade)
            {
                var principal = poussiere.main;
                principal.startColor = sable.Couleur;
            }
        }

        // Le sol sous les sabots fait-il lever la poussière ? (cherché une fois par sol)
        bool SurLeSable()
        {
            if (cheval.Sol != dernierSol)
            {
                dernierSol = cheval.Sol;
                sable = dernierSol ? dernierSol.GetComponentInParent<SolPoussiereux>() : null;
            }
            return sable;
        }
    }
}
