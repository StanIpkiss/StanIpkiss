using UnityEngine;

namespace Ranch
{
    // ON SENT LE LASSO TIRER (2026-12-20, Benjamin : « pas forcément la bête, vraiment le lasso ; une sensation qu'il soit tiré vers la bête »). Une bête du ranch au
    // bout de la corde :
    //  - à pied, la main gauche EMPOIGNE la corde devant le rouleau (CorpsJoueur.MainDroiteSur) : entre les deux mains elle pend, au-delà elle est droite jusqu'au cou ;
    //    en selle pareil (la gauche quitte le pommeau), sauf s'il regarde derrière lui : la droite fait tout ;
    //  - les mains sont sur un RESSORT : chaque coup de la bête les arrache vers elle, elles résistent et reviennent ; chaque clic les lance en avant puis les ramène au corps ;
    //  - une ONDE court sur la corde : du cou vers les mains quand elle tire, des mains vers le cou quand il tire.
    // Réglage : `ressentiTraction` (sur le lasso).
    public partial class Lasso
    {
        [Header("Une bête tire dessus")]
        [Tooltip("Combien les mains et la corde sont tirées vers la bête (0 : pas du tout, 1 : normal, 2 : le double).")]
        [SerializeField, Range(0f, 2f)] float ressentiTraction = 1f;
        [Tooltip("Où la main gauche empoigne la corde, par rapport à la caméra (m).")]
        [SerializeField] Vector3 poigneeGauche = new Vector3(-0.06f, -0.27f, 0.6f);

        const float PoigneeEnSelle = 0.4f;   // en selle, le corps ne s'avance pas : la corde est empoignée plus près (m devant la caméra)
        const float DureeOnde = 0.4f, DureeGesteClic = 0.32f;
        const int PointsEntreLesMains = 14;
        float etire, vitesseEtire;       // les mains, le long de la corde (m) : + vers la bête, − vers lui
        float poidsPoignee;              // la main gauche sur la corde (0 à 1)
        int coupsVus;
        float debutOnde = -10f, forceOnde;
        bool ondeDeLaBete;
        Vector3 poignee;
        CorpsJoueur corpsDuJoueur;

        void OublierTraction()
        {
            etire = vitesseEtire = poidsPoignee = 0f;
            debutOnde = -10f;
        }

        void AnimerTraction(float dt)
        {
            if (!TientJoueur)
            {
                OublierTraction();
                if (mains && mains.Joueur) coupsVus = mains.Joueur.Corde.CoupsDeLaBete;
                FaireEntendreLaCorde(false, false, dt);
                return;
            }
            dt = Mathf.Min(dt, 0.033f);
            var c = mains.Joueur.Corde;
            bool coup = c.CoupsDeLaBete != coupsVus;
            FaireEntendreLaCorde(true, coup, dt);
            if (coup)
            {
                // elle tire un coup : les mains partent avec la corde
                coupsVus = c.CoupsDeLaBete;
                vitesseEtire += 3.4f * c.ForceDuCoup;
                Onde(true, c.ForceDuCoup);
            }
            float depuis = Time.time - dernierTirage;
            if (depuis < dt * 1.5f) Onde(false, 1f);
            // le clic : les mains vont chercher la corde, puis la ramènent au corps ; sinon elles tiennent, un peu étirées
            bool geste = depuis < DureeGesteClic;
            float cible = geste ? (depuis < 0.06f ? 0.07f : -0.24f) : 0.07f * c.Lutte + 0.05f * c.Tension;
            float raideur = geste ? 420f : 170f, frein = geste ? 30f : 11f;
            vitesseEtire += ((cible - etire) * raideur - vitesseEtire * frein) * dt;
            etire = Mathf.Clamp(etire + vitesseEtire * dt, -0.26f, 0.24f);
            angleRouleau += Mathf.Max(0f, -vitesseEtire) * dt * tourParMetre * 3f;   // ce qu'il ramène s'enroule

            bool empoigne = (!mains.Monture || (corpsDuJoueur && corpsDuJoueur.DeuxMainsDevant)) && (c.Lutte > 0.05f || c.Tension > 0.3f || depuis < 0.6f);
            poidsPoignee = Mathf.MoveTowards(poidsPoignee, empoigne ? 1f : 0f, dt / 0.18f);
        }

        void Onde(bool deLaBete, float force)
        {
            ondeDeLaBete = deLaBete;
            forceOnde = force;
            debutOnde = Time.time;
        }

        // Vers la bête, dans le repère de la caméra ; il regarde ailleurs : la main reste dans l'image.
        Vector3 SensDeLaCorde()
        {
            Vector3 v = mains.CameraJoueur.InverseTransformDirection((PointCou() - mains.CameraJoueur.position).normalized);
            v.z = Mathf.Max(v.z, 0.35f);
            return v.normalized;
        }

        // La main droite (le rouleau) : tirée, elle monte dans la ligne de la corde ; il tire, elle descend vers sa hanche. Tendue, elle tremble à peine.
        Vector3 GesteDeTraction()
        {
            float part = Mathf.Lerp(1f, 0.6f, poidsPoignee);   // (la gauche sur la corde prend l'effort)
            float tremble = 0.004f * mains.Joueur.Corde.Lutte;
            return (SensDeLaCorde() * etire + Vector3.up * (0.35f * etire)) * (part * ressentiTraction)
                   + new Vector3(Mathf.Sin(Time.time * 31f), Mathf.Sin(Time.time * 43f + 1f), 0f) * tremble;
        }

        // La corde : du rouleau à la main gauche (elle pend, plus encore quand il ramène), puis droite jusqu'au cou.
        void TracerCordeTiree(Vector3 main, Vector3 noeud, float pend)
        {
            float s = Mathf.SmoothStep(0f, 1f, poidsPoignee);
            int n = s > 0.001f ? PointsEntreLesMains : 0;
            Vector3 depart = main;
            float creux = 0f;
            if (n > 0)
            {
                var camera = mains.CameraJoueur;
                Vector3 sens = SensDeLaCorde();
                Vector3 tenue = camera.TransformPoint((mains.Monture ? new Vector3(poigneeGauche.x, poigneeGauche.y, Mathf.Min(poigneeGauche.z, PoigneeEnSelle)) : poigneeGauche) + sens * (etire * ressentiTraction));
                // (prise ou lâchée : la corde rejoint ou quitte la main en douceur)
                poignee = Vector3.Lerp(Vector3.Lerp(main, noeud, 0.3f / Mathf.Max(0.5f, Vector3.Distance(main, noeud))), tenue, s);
                depart = poignee;
                creux = (0.05f + 0.5f * Mathf.Max(0f, -etire)) * s;
                PoserMainGauche(tenue, camera);
            }
            for (int i = 0; i < PointsCorde; i++)
            {
                if (i < n)
                {
                    float u = i / (float)n;
                    pointsCorde[i] = Vector3.Lerp(main, depart, u) + Vector3.down * (creux * 4f * u * (1f - u));
                    continue;
                }
                float t = (i - n) / (float)(PointsCorde - 1 - n);
                Vector3 p = Vector3.Lerp(depart, noeud, t) + Vector3.down * (pend * 4f * t * (1f - t));
                pointsCorde[i] = AuSol(p + Vibration(t), false);
            }
            corde.enabled = true;
            corde.positionCount = PointsCorde;
            corde.SetPositions(pointsCorde);
        }

        // L'onde qui court, et la corde tendue qui frémit. « t » : 0 à la main, 1 au cou (les deux bouts ne bougent pas).
        Vector3 Vibration(float t)
        {
            var c = mains.Joueur.Corde;
            float bouts = Mathf.Sin(t * Mathf.PI);
            float h = bouts * Mathf.Sin(Time.time * 75f) * 0.05f * Mathf.Max(c.Choc, 0.2f * c.Lutte + 0.6f * c.Coup);
            float e = (Time.time - debutOnde) / DureeOnde;
            if (e < 1f)
            {
                float centre = ondeDeLaBete ? 1f - e : e, x = (t - centre) / 0.11f;
                h += Mathf.Exp(-x * x) * Mathf.Min(1f, bouts * 3f) * 0.16f * forceOnde * (1f - 0.5f * e);
            }
            return Vector3.up * (h * ressentiTraction);
        }

        // Le poing gauche autour de la corde : le poignet en arrière, la paume vers l'intérieur et vers le bas.
        void PoserMainGauche(Vector3 tenue, Transform camera)
        {
            if (!corpsDuJoueur) corpsDuJoueur = mains.Joueur.GetComponentInChildren<CorpsJoueur>();
            if (!corpsDuJoueur || poidsPoignee < 0.3f) return;
            Vector3 doigts = (camera.forward * 0.8f + camera.right * 0.6f).normalized;
            Vector3 paume = Vector3.ProjectOnPlane(-camera.up + camera.right * 0.4f, doigts).normalized;
            corpsDuJoueur.MainDroiteSur = tenue - doigts * 0.09f - paume * 0.03f;
            corpsDuJoueur.PaumeVers = paume;
            corpsDuJoueur.DoigtsSens = doigts;
        }
    }
}
