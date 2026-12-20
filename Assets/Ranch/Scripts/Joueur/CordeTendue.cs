using UnityEngine;

namespace Ranch
{
    // LA CORDE RETIENT LE JOUEUR (2026-12-20, Benjamin : « le joueur peut aller hyper loin avec la corde ; qu'il soit bloqué et qu'on sente la corde
    // tirée, dure, qu'on ne peut pas reculer » ; journal : 29 m, la bête bloquée derrière la clôture). À pied, une bête au lasso ou qui le suit :
    // entre lui et son cou, `longueurCordeAPied` au plus. Les derniers `souplesseCorde` m freinent de plus en plus, puis la corde ne cède plus ; il peut
    // toujours tourner autour d'elle ou revenir. Quand elle se tend : un à-coup du regard et de la main vers la bête, la corde droite qui vibre (Lasso).
    // Appelée par Joueur, une fois par image ; à cheval, par le cheval (RetenirCheval) : corde plus longue, pour ne pas freiner le galop. Une bête sauvage a sa propre lutte (BeteSauvage).
    public class CordeTendue
    {
        const float DureeChoc = 0.45f, SouplesseACheval = 2f, SansLasso = 14f;
        Bovin bete;
        float permise, debutChoc = -10f;
        bool tendue;

        // 0 : elle pend ; 1 : elle est au bout.
        public float Tension { get; private set; }
        // 0 à 1, lissé : il tire dessus.
        public float Effort { get; private set; }
        // Du joueur vers la bête, à plat.
        public Vector3 Vers { get; private set; } = Vector3.forward;
        // L'à-coup quand elle vient de se tendre : 1, puis s'éteint.
        public float Choc => Mathf.Pow(Mathf.Clamp01(1f - (Time.time - debutChoc) / DureeChoc), 2f);
        // ───── La bête se débat au bout (Bovin.TenirTete) : tout tire vers elle, par coups. ─────
        const float DureeCoup = 0.5f;
        float lutte, forceCoup, debutCoup = -10f;
        int imageLutte = -10;
        // 0 à 1 : elle se débat.
        public float Lutte => lutte;
        // Le coup en cours : 1, puis s'éteint.
        public float Coup => forceCoup * Mathf.Pow(Mathf.Clamp01(1f - (Time.time - debutCoup) / DureeCoup), 2f);
        // « deLaBete » : c'est elle qui tire (sinon, lui, d'un clic). CoupsDeLaBete : leur compte, pour les mains et la corde (LassoTraction).
        public void DonnerUnCoup(float force, bool deLaBete = true)
        {
            forceCoup = force;
            debutCoup = Time.time;
            if (deLaBete) CoupsDeLaBete++;
        }
        public int CoupsDeLaBete { get; private set; }
        public float ForceDuCoup => forceCoup;
        public void Lutter(float force) { imageLutte = Time.frameCount; lutte = Mathf.MoveTowards(lutte, force, Time.deltaTime * 6f); }

        // L'écran secoué (degrés : tangage, roulis).
        public Vector2 Secousse
        {
            get
            {
                var r = ReglagesRanch.Charges;
                float force = (r ? r.secousseLutte : 1.8f) * (0.22f * lutte + Coup);
                return force < 0.001f ? Vector2.zero : new Vector2(Mathf.Sin(Time.time * 41f) + 0.5f * Mathf.Sin(Time.time * 67f), Mathf.Sin(Time.time * 33f + 1.3f)) * force * 0.7f;
            }
        }

        // De combien tourner le regard vers elle à cette image (degrés) : un coup tire de `regardLutte` degrés ; la souris reste libre.
        public float Tourner(Vector3 regard, float dt)
        {
            if (Time.frameCount - imageLutte > 2) lutte = Mathf.MoveTowards(lutte, 0f, dt * 4f);
            float coup = Coup;
            if (coup < 0.01f || !bete) return 0f;
            var r = ReglagesRanch.Charges;
            float ecart = Vector3.SignedAngle(Vector3.ProjectOnPlane(regard, Vector3.up), Vers, Vector3.up);
            // (la somme d'un coup entier : sa force × DureeCoup / 3)
            return Mathf.Sign(ecart) * Mathf.Min(Mathf.Abs(ecart), coup * (r ? r.regardLutte : 4f) * 3f / DureeCoup * dt);
        }

        // Le regard tiré vers la bête (m, dans le monde).
        public Vector3 Decalage => Vers * (0.05f * Effort + 0.09f * Choc + 0.04f * lutte + 0.16f * Coup);
        public bool Retient(Bovin b) => bete && b == bete;

        // La vitesse (à plat) qu'il lui reste.
        public Vector3 Retenir(Mains mains, Vector3 position, Vector3 vitesse, float dt)
        {
            var r = ReglagesRanch.Charges;
            if (!Mesurer(mains, position, vitesse, r ? r.longueurCordeAPied : 0f, r ? r.souplesseCorde : 0f, dt, out float distance, out float sortant)) return vitesse;
            if (sortant > 0f) vitesse += Vers * (sortant * Mathf.Max(Mathf.SmoothStep(0f, 1f, Tension), 0.55f * lutte));
            vitesse += Vers * (1.2f * Coup);   // elle se débat : chaque coup l'entraîne
            // elle s'éloigne de lui, la corde au bout : elle l'entraîne un peu
            if (distance > permise) vitesse += Vers * Mathf.Min((distance - permise) * 4f, 1.5f);
            return vitesse;
        }

        // À CHEVAL (2026-12-20, Benjamin : « il faudrait ajouter une limite aussi avec le cheval ») : la bête est tirée à `LongueurTenue` et court derrière lui
        // (au galop, jusqu'à 5 m de plus) ; bloquée, la corde va au plus `resteCordeEnSelle` m plus loin, jamais plus que le lasso. Il n'avance que dans
        // son axe : la corde freine son allure d'autant plus qu'il s'éloigne droit ; de côté ou vers elle, il marche.
        public float RetenirCheval(Mains mains, Vector3 position, Vector3 avant, float vitesse, float dt)
        {
            var r = ReglagesRanch.Charges;
            var b = mains ? mains.BeteMenee : null;
            float longueur = 0f;
            if (r && b)
            {
                var lasso = Lasso.QuiTient(b);
                longueur = lasso ? Mathf.Min(lasso.LongueurCorde, (b.LongueurTenue > 0f ? b.LongueurTenue : lasso.LongueurCorde) + r.resteCordeEnSelle) : SansLasso;
            }
            if (!Mesurer(mains, position, avant * vitesse, longueur, SouplesseACheval, dt, out float distance, out float sortant)) return vitesse;
            if (sortant <= 0f) return vitesse;
            if (lutte > 0.1f && Mathf.Abs(vitesse) > 2f) vitesse = Mathf.MoveTowards(vitesse, 2f * Mathf.Sign(vitesse), 9f * dt);   // il ne l'emmène pas au galop
            float droit = sortant / Mathf.Max(0.01f, Mathf.Abs(vitesse));
            float ferme = Mathf.Lerp(2f, 10f, Mathf.InverseLerp(permise, permise + 0.5f, distance));
            return vitesse * (1f - Mathf.SmoothStep(0f, 1f, Tension) * Mathf.Clamp01(droit * ferme));
        }

        // Où en est la corde. Faux : aucune.
        bool Mesurer(Mains mains, Vector3 position, Vector3 vitesse, float longueur, float souplesse, float dt, out float distance, out float sortant)
        {
            distance = sortant = 0f;
            var premiere = longueur > 0f && mains && !mains.Vehicule ? mains.BeteMenee : null;
            if (!premiere || premiere.AttendPresDuVan)
            {
                bete = null;
                tendue = false;
                Tension = 0f;
                Effort = Mathf.MoveTowards(Effort, 0f, dt * 6f);
                return false;
            }
            Vector3 vers = Vector3.ProjectOnPlane(Lasso.CouDeLaBete(premiere) - position, Vector3.up);
            distance = vers.magnitude;
            if (distance < 0.5f) { Tension = Effort = 0f; return false; }
            Vers = vers / distance;
            // prise de plus loin (le lasso porte à 16 m) : la corde raccourcit à mesure qu'elle approche, elle ne se rallonge pas
            permise = Mathf.Max(longueur, premiere != bete ? distance : Mathf.Min(permise, distance));
            bete = premiere;
            Tension = Mathf.InverseLerp(permise - souplesse, permise, distance);

            sortant = -Vector3.Dot(vitesse, Vers);
            float tire = sortant > 0.2f ? Tension : 0f;
            Effort = Mathf.MoveTowards(Effort, tire, dt * (tire > Effort ? 8f : 4f));
            if (tire > 0.5f && !tendue)
            {
                tendue = true;
                debutChoc = Time.time;
                TroupeauChoisi.Noter($"CORDE TENDUE : {(mains.Monture ? "le cheval" : "John")} retenu à {distance:0.0} m du cou de {premiere.Nom} (au plus {permise:0.0}), il allait à {sortant:0.0} m/s");
            }
            else if (Tension < 0.1f) tendue = false;
            return true;
        }
    }
}
