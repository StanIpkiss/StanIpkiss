using UnityEngine;

namespace Ranch
{
    // La poussière du désert : là où le sol est du sable (la couche « Sable » du terrain), de fins grains flottent dans
    // l'air autour du joueur, des nappes de poussière filent au ras du sol avec le vent, et une brume ocre voile le
    // lointain. Le vent souffle par rafales, qui soulèvent plus de poussière. Tout suit la caméra du joueur ; l'effet
    // monte et descend en douceur quand on entre dans le sable ou qu'on en sort, et s'éteint avec la lumière la nuit.
    // Posé sur le prefab Meteo/PoussiereSable, avec ses deux systèmes de particules.
    public class PoussiereSable : MonoBehaviour
    {
        [Tooltip("Le relief où lire le sable (vide : le terrain de la scène).")]
        [SerializeField] Terrain terrain;
        [Tooltip("Le nom de la couche de sol qui fait lever la poussière.")]
        [SerializeField] string coucheSable = "Sable";
        [Tooltip("Les fins grains qui flottent dans l'air.")]
        [SerializeField] ParticleSystem grains;
        [Tooltip("Les nappes de poussière au ras du sol.")]
        [SerializeField] ParticleSystem nappes;

        [Header("Quantité")]
        [Tooltip("Grains lâchés par seconde en plein sable (hors rafale).")]
        [SerializeField, Min(0f)] float grainsParSeconde = 350f;
        [Tooltip("Nappes lâchées par seconde en plein sable (hors rafale).")]
        [SerializeField, Min(0f)] float nappesParSeconde = 5f;
        [Tooltip("Secondes pour que l'effet apparaisse (ou disparaisse) quand on entre dans le sable (ou qu'on en sort).")]
        [SerializeField, Min(0.1f)] float dureeTransition = 4f;
        [Tooltip("Rayon (m) autour du joueur où l'on regarde le sol : l'effet ne clignote pas au bord d'une tache de sable.")]
        [SerializeField, Min(0f)] float rayonSol = 12f;

        [Header("Vent")]
        [Tooltip("D'où vient le vent : 0 = du nord, 90 = de l'est, 180 = du sud, 270 = de l'ouest.")]
        [SerializeField, Range(0f, 360f)] float directionVent = 250f;
        [Tooltip("Vitesse du vent hors rafale (m/s).")]
        [SerializeField, Min(0f)] float vitesseVent = 4f;
        [Tooltip("Secondes entre deux rafales (au hasard entre les deux valeurs).")]
        [SerializeField] Vector2 intervalleRafales = new Vector2(12f, 30f);
        [Tooltip("Durée d'une rafale en secondes (au hasard entre les deux valeurs).")]
        [SerializeField] Vector2 dureeRafale = new Vector2(3f, 7f);
        [Tooltip("Au plus fort d'une rafale, le vent et la poussière sont multipliés par cette valeur.")]
        [SerializeField, Min(1f)] float forceRafale = 2.5f;

        [Header("Brume")]
        [SerializeField] Color couleurBrume = new Color(0.78f, 0.68f, 0.52f);
        [Tooltip("Distance (m) où la brume commence, en plein sable.")]
        [SerializeField, Min(0f)] float debutBrume = 40f;
        [Tooltip("Distance (m) où la brume cache tout, en plein sable : plus elle est grande, plus le lointain reste visible " +
                 "(à 2000 m, les montagnes à 700 m sont voilées au tiers). Les rafales la rapprochent un peu.")]
        [SerializeField, Min(1f)] float finBrume = 2000f;

        Transform cameraJoueur;
        int indexSable = -1;
        float intensite, cible, prochaineLecture;
        float debutRafale = -1f, finRafale = -1f, prochaineRafale;
        Color couleurGrains, couleurNappes;
        // La lumière ambiante de la scène en plein jour : la poussière s'assombrit avec elle la nuit.
        float lumiereJour = 1f;
        // Le brouillard de la scène avant nous : remis tel quel hors du sable.
        bool brouillardAvant;
        FogMode modeAvant;
        float densiteAvant, debutAvant, finAvant;
        Color couleurAvant;
        // Dernier instant où l'effet était actif, et durée de vie (s) la plus longue d'une particule : au-delà, plus rien à régler.
        float finActive, vieMax;

        void Start()
        {
            finActive = Time.time;
            vieMax = Mathf.Max(VieMax(grains), VieMax(nappes)) + 1f;
            if (!terrain) terrain = TerrainJeu.Principal;
            var mains = FindAnyObjectByType<Mains>();
            cameraJoueur = mains ? mains.CameraJoueur : Camera.main ? Camera.main.transform : null;
            if (terrain)
            {
                var couches = terrain.terrainData.terrainLayers;
                for (int i = 0; i < couches.Length; i++)
                    if (couches[i] && couches[i].name == coucheSable) indexSable = i;
            }
            if (indexSable < 0) Debug.LogWarning($"Ranch : pas de couche de sol « {coucheSable} » sur le terrain : pas de poussière.", this);
            if (grains) couleurGrains = grains.main.startColor.color;
            if (nappes) couleurNappes = nappes.main.startColor.color;
            lumiereJour = Mathf.Max(0.01f, RenderSettings.ambientEquatorColor.grayscale);
            brouillardAvant = RenderSettings.fog;
            modeAvant = RenderSettings.fogMode;
            densiteAvant = RenderSettings.fogDensity;
            debutAvant = RenderSettings.fogStartDistance;
            finAvant = RenderSettings.fogEndDistance;
            couleurAvant = RenderSettings.fogColor;
            prochaineRafale = Time.time + Random.Range(intervalleRafales.x, intervalleRafales.y);
        }

        void OnDisable() => RemettreBrouillard();

        void Update()
        {
            if (!cameraJoueur) return;
            transform.position = cameraJoueur.position;

            if (Time.time >= prochaineLecture)
            {
                prochaineLecture = Time.time + 0.25f;
                cible = SableAutour(cameraJoueur.position);
            }
            intensite = Mathf.MoveTowards(intensite, cible, Time.deltaTime / dureeTransition);

            // Plus de sable depuis plus longtemps que la vie d'un grain : plus aucune particule en vol, il n'y a plus rien à régler.
            // (Les rafales continuent de tourner pour garder le même rythme ; le brouillard d'avant est remis comme toujours.)
            bool eteint = intensite <= 0f && cible <= 0f;
            if (!eteint) finActive = Time.time;
            float rafale = Rafale();
            if (eteint && Time.time - finActive > vieMax)
            {
                RemettreBrouillard();
                return;
            }
            float lumiere = Mathf.Clamp01(RenderSettings.ambientEquatorColor.grayscale / lumiereJour);
            float angle = directionVent * Mathf.Deg2Rad;
            // Le vent vient de « directionVent » : il pousse vers l'opposé.
            var vent = -new Vector3(Mathf.Sin(angle), 0f, Mathf.Cos(angle)) * vitesseVent * rafale;

            Regler(grains, grainsParSeconde * intensite * Mathf.Lerp(1f, rafale, 0.5f), vent, couleurGrains, lumiere, 0.25f);
            Regler(nappes, nappesParSeconde * intensite * rafale, vent * 1.4f, couleurNappes, lumiere, 0.05f);
            Brume(lumiere, rafale);
        }

        // La part de sable (0 à 1) sous le joueur et autour de lui.
        float SableAutour(Vector3 centre)
        {
            if (!terrain || indexSable < 0) return 0f;
            float total = SableEn(centre);
            total += SableEn(centre + new Vector3(rayonSol, 0f, 0f)) + SableEn(centre - new Vector3(rayonSol, 0f, 0f));
            total += SableEn(centre + new Vector3(0f, 0f, rayonSol)) + SableEn(centre - new Vector3(0f, 0f, rayonSol));
            return total / 5f;
        }

        float SableEn(Vector3 point)
        {
            var donnees = terrain.terrainData;
            Vector3 local = point - terrain.transform.position;
            float u = local.x / donnees.size.x, v = local.z / donnees.size.z;
            if (u < 0f || v < 0f || u > 1f || v > 1f) return 0f;
            int x = Mathf.Clamp((int)(u * donnees.alphamapWidth), 0, donnees.alphamapWidth - 1);
            int y = Mathf.Clamp((int)(v * donnees.alphamapHeight), 0, donnees.alphamapHeight - 1);
            return donnees.GetAlphamaps(x, y, 1, 1)[0, 0, indexSable];
        }

        // 1 hors rafale ; pendant une rafale, monte jusqu'à « forceRafale » puis redescend.
        float Rafale()
        {
            if (debutRafale < 0f && Time.time >= prochaineRafale)
            {
                debutRafale = Time.time;
                finRafale = Time.time + Random.Range(dureeRafale.x, dureeRafale.y);
            }
            if (debutRafale < 0f) return 1f;
            if (Time.time >= finRafale)
            {
                debutRafale = -1f;
                prochaineRafale = Time.time + Random.Range(intervalleRafales.x, intervalleRafales.y);
                return 1f;
            }
            float t = Mathf.InverseLerp(debutRafale, finRafale, Time.time);
            return Mathf.Lerp(1f, forceRafale, Mathf.Sin(t * Mathf.PI));
        }

        // Le débit, le vent (avec un peu de hasard, et « montee » m/s vers le haut au plus) et la couleur assombrie la nuit.
        static void Regler(ParticleSystem systeme, float debit, Vector3 vent, Color couleur, float lumiere, float montee)
        {
            if (!systeme) return;
            var emission = systeme.emission;
            emission.rateOverTime = debit;
            var vitesse = systeme.velocityOverLifetime;
            vitesse.x = new ParticleSystem.MinMaxCurve(vent.x * 0.8f, vent.x * 1.2f);
            vitesse.y = new ParticleSystem.MinMaxCurve(-montee * 0.5f, montee);
            vitesse.z = new ParticleSystem.MinMaxCurve(vent.z * 0.8f, vent.z * 1.2f);
            var principal = systeme.main;
            principal.startColor = new Color(couleur.r * lumiere, couleur.g * lumiere, couleur.b * lumiere, couleur.a);
        }

        // La brume ocre : un brouillard linéaire, léger de près comme au loin, qui se rapproche avec le sable et les
        // rafales ; hors du sable, le brouillard d'avant revient.
        void Brume(float lumiere, float rafale)
        {
            if (intensite <= 0.001f)
            {
                RemettreBrouillard();
                return;
            }
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = debutBrume;
            // Hors du sable, la brume est si loin qu'on ne la voit pas ; en plein sable, elle cache tout à « finBrume ».
            const float invisible = 20000f;
            RenderSettings.fogEndDistance = Mathf.Lerp(invisible, finBrume / Mathf.Lerp(1f, rafale, 0.4f), intensite);
            RenderSettings.fogColor = Color.Lerp(couleurAvant, couleurBrume * lumiere, intensite);
        }

        // La durée de vie la plus longue (s, en temps réel) d'une particule du système ; large si elle varie par courbe.
        static float VieMax(ParticleSystem systeme)
        {
            if (!systeme) return 0f;
            var principal = systeme.main;
            var vie = principal.startLifetime;
            float v = vie.mode == ParticleSystemCurveMode.Constant || vie.mode == ParticleSystemCurveMode.TwoConstants
                ? vie.constantMax
                : vie.curveMultiplier;
            return v / Mathf.Max(0.01f, principal.simulationSpeed);
        }

        static bool Egal(Color a, Color b) => a.r == b.r && a.g == b.g && a.b == b.b && a.a == b.a;

        void RemettreBrouillard()
        {
            // Déjà exactement dans l'état voulu : rien à écrire (même résultat, sans toucher aux réglages de rendu).
            if (RenderSettings.fog == brouillardAvant && RenderSettings.fogMode == modeAvant
                && RenderSettings.fogDensity == densiteAvant && RenderSettings.fogStartDistance == debutAvant
                && RenderSettings.fogEndDistance == finAvant && Egal(RenderSettings.fogColor, couleurAvant)) return;
            RenderSettings.fog = brouillardAvant;
            RenderSettings.fogMode = modeAvant;
            RenderSettings.fogDensity = densiteAvant;
            RenderSettings.fogStartDistance = debutAvant;
            RenderSettings.fogEndDistance = finAvant;
            RenderSettings.fogColor = couleurAvant;
        }
    }
}
