using UnityEngine;

namespace Ranch
{
    // ELLE NE SE LAISSE PAS FAIRE (2026-12-21, Benjamin : « elle se débat pas… des animations où elle n'est pas contente, elle bouge »). Au bout du lasso, par-dessus
    // l'animation : arc-boutée, le poids en arrière, l'encolure tirée par la corde, la queue qui fouette, les oreilles couchées ; et à chaque coup, un geste :
    // elle secoue la tête, se jette en arrière, balance la croupe, rue, se dresse ou bondit. Les sabots posés restent au sol (PoserLesPieds) : ce sont les
    // pattes qui plient. Chaque clic du joueur la calme ; elle cède : elle se détend. Commandé par Bovin.TenirTete ; ampleur : ReglagesRanch.ampleurLutte.
    // Les limites des poses : mesurées sur les os de la vache et du taureau (au-delà, les sabots s'enfoncent dans le sol).
    public partial class CorpsBovin
    {
        public enum Geste { SecoueLaTete, SeJetteEnArriere, BalanceLaCroupe, Rue, SeDresse, Bondit, File }

        Transform osCorps, machoire, oreilleG, oreilleD, queue2, queue3;
        Vector3 corpsAnime, corpsEcrit;
        bool corpsDeplace;
        Geste geste;
        float forceGeste, debutGeste = -10f, dureeGeste = 1f, coteGeste = 1f, debutCri = -10f;
        float lutte, lutteVoulue, tiree;
        int imageLutte = -10;

        // La pose du moment (lissée), en parts de la hauteur du dos et en degrés.
        struct Pose
        {
            public float recul, baisse, cote, tangage, roulis, lacet, encolure, nez, secoue, leveAvant, leveArriere, bond, croupe;
            public static Pose Vers(Pose a, Pose b, float k) => new Pose
            {
                recul = Mathf.Lerp(a.recul, b.recul, k), baisse = Mathf.Lerp(a.baisse, b.baisse, k), cote = Mathf.Lerp(a.cote, b.cote, k),
                tangage = Mathf.Lerp(a.tangage, b.tangage, k), roulis = Mathf.Lerp(a.roulis, b.roulis, k), lacet = Mathf.Lerp(a.lacet, b.lacet, k),
                encolure = Mathf.Lerp(a.encolure, b.encolure, k), nez = Mathf.Lerp(a.nez, b.nez, k), secoue = Mathf.Lerp(a.secoue, b.secoue, k),
                leveAvant = Mathf.Lerp(a.leveAvant, b.leveAvant, k), leveArriere = Mathf.Lerp(a.leveArriere, b.leveArriere, k), bond = Mathf.Lerp(a.bond, b.bond, k), croupe = Mathf.Lerp(a.croupe, b.croupe, k)
            };
        }
        Pose pose;

        // Une image de lutte : sa force (1 : toute fraîche), et si le joueur la tire en ce moment (0 à 1).
        public void SeDebattre(float force, float traction)
        {
            imageLutte = Time.frameCount;
            lutteVoulue = force;
            tiree = traction;
        }

        // POUR AVANCER, IL FAUT SES APPUIS (2026-12-21, Benjamin : « la bête se cabre et les pattes arrière se déplacent, en vrai c'est pas possible »).
        // Les gestes sur place : dressée (elle tient sur l'arrière), elle rue (sur l'avant), elle secoue la tête (les quatre au sol), elle balance la croupe
        // (l'avant fixe, seul l'arrière fait des pas). Les gestes où elle se déplace : elle recule, file de côté, ou bondit (les quatre en l'air).
        static readonly Geste[] surPlace = { Geste.SeDresse, Geste.Rue, Geste.SecoueLaTete, Geste.BalanceLaCroupe }, surPlaceFatiguee = { Geste.SecoueLaTete, Geste.BalanceLaCroupe },
            enRoute = { Geste.SeJetteEnArriere, Geste.File, Geste.Bondit }, enRouteFatiguee = { Geste.SeJetteEnArriere, Geste.File };
        static bool EstSurPlace(Geste g) => g != Geste.SeJetteEnArriere && g != Geste.File && g != Geste.Bondit;

        bool EnGeste => Time.time - debutGeste < dureeGeste;
        // Elle fait un geste sur place, ou ses sabots ne sont pas encore reposés : elle ne peut ni se déplacer ni se tourner.
        public bool SurPlace => EnLutte && EstSurPlace(geste) && (EnGeste || pose.leveAvant > 0.06f || pose.leveArriere > 0.06f);
        public Geste GesteEnCours => geste;
        public float DureeGeste => dureeGeste;
        public bool FaitUnGeste => EnLutte && EnGeste;

        // Un coup : un geste sur place, puis un où elle se déplace, et ainsi de suite. À la prise, elle se dresse ; fatiguée, elle ne rue plus.
        // « tendue » : au bout de la corde, elle ne peut plus reculer.
        public Geste DonnerUnCoup(float force, bool premier, bool fatiguee, bool tendue)
        {
            var nouveau = Geste.SeDresse;
            if (!premier)
            {
                var choix = EstSurPlace(geste) ? (fatiguee ? enRouteFatiguee : enRoute) : fatiguee ? surPlaceFatiguee : surPlace;
                nouveau = choix[Random.Range(0, choix.Length)];
                if (tendue && nouveau == Geste.SeJetteEnArriere) nouveau = Geste.File;
            }
            geste = nouveau;
            forceGeste = force;
            debutGeste = Time.time;
            coteGeste = Random.value < 0.5f ? -1f : 1f;
            dureeGeste = geste == Geste.Bondit ? 0.6f : geste == Geste.Rue ? 0.7f : geste == Geste.SeDresse ? 0.95f : 0.8f;
            if (premier) debutCri = Time.time;
            return geste;
        }

        void LierLutte(System.Collections.Generic.List<Transform> liste)
        {
            osCorps = Os("Corps"); machoire = Os("Machoire"); oreilleG = Os("Oreille.L"); oreilleD = Os("Oreille.R"); queue2 = Os("Queue2"); queue3 = Os("Queue3");
            foreach (var t in new[] { osCorps, machoire, oreilleG, oreilleD, queue, queue2, queue3 }) if (t) liste.Add(t);
        }

        // Avant de lire la pose animée : le corps là où l'animation le met (sans cumuler le décalage de l'image d'avant).
        void RendreLeCorps()
        {
            if (!osCorps) return;
            if (corpsDeplace && osCorps.localPosition == corpsEcrit) osCorps.localPosition = corpsAnime;
            corpsAnime = osCorps.localPosition;
            corpsDeplace = false;
        }

        // Après la lecture des sabots animés, avant les virages et les pattes.
        void Lutter(float dt)
        {
            bool enLutte = Time.frameCount - imageLutte <= 1;
            lutte = Mathf.MoveTowards(lutte, enLutte ? lutteVoulue : 0f, (enLutte ? 5f : 2f) * dt);
            if (!enLutte) tiree = Mathf.MoveTowards(tiree, 0f, 4f * dt);
            if (!osCorps || (lutte <= 0f && Mathf.Abs(pose.recul) + Mathf.Abs(pose.tangage) + Mathf.Abs(pose.nez) < 0.01f)) { lutte = 0f; pose = default; return; }

            float t = Time.time, f = lutte;
            var v = new Pose
            {
                recul = 0.08f * f, baisse = 0.06f * f, tangage = -4f * f, cote = 0.045f * f * Mathf.Sin(t * 4.2f), roulis = 5f * f * Mathf.Sin(t * 4.2f + 0.4f),
                lacet = 8f * f * Mathf.Sin(t * 3.3f), encolure = 7f * f, nez = -12f * f, secoue = 14f * f * Mathf.Sin(t * 9f)
            };
            // (dressée ou en train de ruer, elle ne se dandine plus : elle est sur deux pattes)
            float appui = 1f - 0.8f * Mathf.Clamp01(Mathf.Max(pose.leveAvant, pose.leveArriere) * 1.5f);
            v.cote *= appui; v.lacet *= appui; v.roulis *= appui;
            float u = (t - debutGeste) / dureeGeste;
            if (u < 1f && enLutte)
            {
                float e = Mathf.Sin(u * Mathf.PI) * forceGeste, onde = Mathf.Sin(u * Mathf.PI * 2f * 3.5f) * e;
                switch (geste)
                {
                    case Geste.SecoueLaTete: v.secoue += 42f * onde; v.recul += 0.05f * e; v.roulis += 6f * onde; v.nez += 12f * e; break;
                    case Geste.SeJetteEnArriere: v.recul += 0.09f * e; v.baisse += 0.04f * e; v.tangage -= 5f * e; v.nez -= 22f * e; v.encolure -= 10f * e; v.secoue += 14f * onde; break;
                    case Geste.BalanceLaCroupe: v.cote -= 0.14f * coteGeste * e; v.lacet += 24f * coteGeste * e; v.croupe = coteGeste * e;   // (elle tourne autour de ses épaules)
                        v.roulis -= 10f * coteGeste * e; v.secoue += 18f * onde; break;
                    case Geste.Rue:
                        float h = Mathf.Sin(Mathf.Clamp01((u - 0.15f) / 0.7f) * Mathf.PI) * forceGeste;
                        v.recul = Mathf.Lerp(v.recul, -0.02f, e); v.baisse = Mathf.Lerp(v.baisse, -0.09f, e); v.tangage = Mathf.Lerp(v.tangage, 17f, e);
                        v.leveArriere = h; v.encolure += 20f * e; v.nez += 14f * e; break;
                    case Geste.SeDresse:
                        v.recul = Mathf.Lerp(v.recul, 0.05f, e); v.baisse = Mathf.Lerp(v.baisse, -0.05f, e); v.tangage = Mathf.Lerp(v.tangage, -19f, e);
                        v.leveAvant = e; v.encolure -= 16f * e; v.nez -= 8f * e; v.secoue += 16f * onde; break;
                    case Geste.File: v.secoue += 16f * onde; v.roulis -= 5f * e; v.nez -= 8f * e; break;
                    // les quatre sabots en l'air, le dos rond
                    case Geste.Bondit:
                        v.bond = e; v.baisse = Mathf.Lerp(v.baisse, 0f, e); v.recul = Mathf.Lerp(v.recul, 0f, e); v.tangage = Mathf.Lerp(v.tangage, 4f, e);
                        v.encolure += 16f * e; v.nez += 12f * e; v.lacet += 14f * coteGeste * e; v.roulis += 7f * coteGeste * e; break;
                }
            }
            // il tire : la corde l'emmène vers lui, encolure tendue
            v.recul = Mathf.Lerp(v.recul, -0.07f, tiree); v.tangage = Mathf.Lerp(v.tangage, 2f, tiree); v.encolure += 9f * tiree; v.nez -= 12f * tiree;
            pose = Pose.Vers(pose, v, 1f - Mathf.Exp(-22f * dt));

            float taille = hauteur * Mathf.Abs(transform.lossyScale.y);
            Vector3 devant = transform.forward, haut = transform.up, droite = transform.right;
            osCorps.position += (droite * pose.cote - devant * pose.recul + haut * (0.16f * pose.bond - pose.baisse)) * taille;
            Tourner(osCorps, pose.lacet, haut);
            Tourner(osCorps, pose.tangage, droite);
            Tourner(osCorps, pose.roulis, devant);
            corpsEcrit = osCorps.localPosition;
            corpsDeplace = true;

            // l'encolure et la tête : elles gardent le regard sur le joueur (moins le lacet du corps), tirées par la corde
            float cou1 = pose.secoue - pose.lacet * 0.7f;
            Tourner(cou, cou1 * 0.3f, haut); Tourner(cou2, cou1 * 0.35f, haut); Tourner(osTete, cou1 * 0.35f, haut);
            Tourner(cou, pose.encolure * 0.5f, droite); Tourner(cou2, pose.encolure * 0.5f, droite); Tourner(osTete, pose.nez, droite);
            Tourner(osTete, pose.secoue * 0.7f, devant);
            float cri = Mathf.Clamp01(1f - Mathf.Abs((t - debutCri) / 0.9f - 0.5f) * 2f);
            if (machoire) Tourner(machoire, 5f * f + 13f * Mathf.Sqrt(cri), droite);
            // les oreilles couchées, qui battent quand elle secoue la tête
            if (oreilleG) { Tourner(oreilleG, -35f * f, haut); Tourner(oreilleG, pose.secoue * 0.9f, devant); }
            if (oreilleD) { Tourner(oreilleD, 35f * f, haut); Tourner(oreilleD, pose.secoue * 0.9f, devant); }
            // la queue fouette
            if (queue) Tourner(queue, 18f * f * Mathf.Sin(t * 6.5f), devant);
            if (queue2) Tourner(queue2, 20f * f * Mathf.Sin(t * 6.5f - 0.7f), devant);
            if (queue3) Tourner(queue3, 22f * f * Mathf.Sin(t * 6.5f - 1.4f), devant);
        }

        // Les sabots qu'elle lève (rue, se dresse) : de combien, en mètres. Une patte après l'autre, à peine.
        Vector3 SabotLeve(int i, float taille)
        {
            bool arrierePatte = i >= 2;
            float part = Mathf.Max(0f, arrierePatte ? pose.leveArriere : pose.leveAvant) * (i % 2 == (coteGeste > 0f ? 0 : 1) ? 1f : 0.8f);
            Vector3 bond = transform.up * (0.16f * pose.bond * taille);
            if (part < 0.03f) return pose.bond < 0.03f ? Vector3.zero : bond;
            return bond + (transform.up * (arrierePatte ? 0.36f : 0.28f) - (arrierePatte ? transform.forward * 0.26f : Vector3.zero)) * (part * taille);
        }

        // Pendant la lutte, les pattes plient plus que pour un simple virage : plus de souplesse, et déjà un peu pliées dans le bon sens.
        static readonly float[] souple = { 28f, 24f, 20f }, tresSouple = { 45f, 45f, 45f };
        void PlierLaPatte(ChaineProcedurale patte, bool arrierePatte)
        {
            float k = Mathf.Clamp01(lutte * 3f + Mathf.Abs(pose.recul) * 20f);
            patte.passes = 5 + Mathf.RoundToInt(15f * k);
            for (int i = 0; i < 3; i++) patte.angleMax[i] = Mathf.Lerp(souple[i], tresSouple[i], k);
            if (k <= 0f) return;
            float s = (arrierePatte ? 14f : -14f) * k;
            Vector3 droite = transform.right;
            Tourner(patte.Os[0], -0.5f * s, droite);
            Tourner(patte.Os[1], s, droite);
            Tourner(patte.Os[2], -0.7f * s, droite);
        }
    }
}
