using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // CHACUNE SA PLACE (2026-12-19, Benjamin : « on se marche beaucoup dessus… il faut pas qu'elles puissent se mettre les unes sur les autres »).
    // Une bête fait 3,5 m de long, mais son corps physique n'est qu'un cylindre d'un mètre en son centre : têtes et croupes se traversaient.
    // Ici, chacune occupe toute sa longueur (museau → croupe, mesurée sur son modèle) ; deux bêtes qui se touchent s'écartent doucement.
    // Celle qu'on conduit a priorité : celle qui broute lui fait place. Calculé une fois par image, pour toutes.
    public partial class Bovin
    {
        const float MargeEntreBetes = 0.2f, VitesseEcart = 1.3f;

        struct Place
        {
            public Bovin bete;
            public Vector2 centre, museau, croupe;
            public float rayon, cede;       // cede : 0, elle ne bouge pas ; plus grand, c'est elle qui fait place
            public Vector2 pousse;
        }
        static readonly List<Place> places = new List<Place>();
        static int imageEspace = -1;

        float DemiLargeur => corps.radius * Mathf.Abs(transform.lossyScale.x);

        Place MaPlace()
        {
            Vector3 p = transform.position, f = transform.forward;
            var avant = new Vector2(f.x, f.z);
            avant = avant.sqrMagnitude > 0.0001f ? avant.normalized : Vector2.up;
            var c = new Vector2(p.x, p.z);
            float r = DemiLargeur;
            return new Place
            {
                bete = this, centre = c, rayon = r, cede = Cede(),
                museau = c + avant * Mathf.Max(0f, BoutAvantMetres - r), croupe = c - avant * Mathf.Max(0f, BoutArriereMetres - r)
            };
        }

        float Cede()
        {
            switch (activite)
            {
                case Activite.Errance: case Activite.Broute: case Activite.Echappee: case Activite.VersLaBarriere: case Activite.Sort: return 1f;
                case Activite.VersAbreuvoir: case Activite.VersRatelier: return 0.6f;
                case Activite.Choisie: return 0.3f;
                default: return 0f;
            }
        }

        // Elle boit, mange, ou fait ses derniers pas vers sa place au bord (celles qui attendent qu'une place se libère gardent leurs distances).
        bool AuxBacs => activite == Activite.Boit || activite == Activite.MangeFoin
            || (((activite == Activite.VersAbreuvoir && abreuvoir && abreuvoir.AuBord(this)) || (activite == Activite.VersRatelier && ratelier && ratelier.AuBord(this)))
                && Vector3.ProjectOnPlane(destination - transform.position, Vector3.up).sqrMagnitude < 9f);

        static void EcarterToutes()
        {
            if (imageEspace == Time.frameCount) return;
            imageEspace = Time.frameCount;
            places.Clear();
            foreach (var b in toutes)
                if (b && !b.Sauvage && !b.Transportee && b.corps && b.isActiveAndEnabled && b.activite != Activite.Reproduction) places.Add(b.MaPlace());
            MesurerDeplacements();
            for (int i = 0; i < places.Count; i++)
                for (int j = i + 1; j < places.Count; j++)
                {
                    if ((places[i].centre - places[j].centre).sqrMagnitude > 30f) continue;
                    var a = places[i];
                    var b = places[j];
                    float total = a.cede + b.cede;
                    // (côte à côte aux bacs, leurs places sont déjà réglées)
                    if (total <= 0f || (a.bete.AuxBacs && b.bete.AuxBacs) || a.bete.traversee == b.bete || b.bete.traversee == a.bete) continue;
                    float manque = a.rayon + b.rayon + MargeEntreBetes - Distance(a, b, out Vector2 vers);
                    if (manque <= 0f) continue;
                    Vector2 pousse = vers * Mathf.Min(VitesseEcart, manque * 4f);
                    a.pousse += pousse * (a.cede / total);
                    b.pousse -= pousse * (b.cede / total);
                    places[i] = a;
                    places[j] = b;
                }
            foreach (var p in places)
            {
                if (p.pousse.sqrMagnitude < 0.0004f || !p.bete.corps.enabled) continue;
                Vector2 d = Vector2.ClampMagnitude(p.pousse, VitesseEcart) * Time.deltaTime;
                // une bête qui vit dans son pâturage n'en est pas poussée dehors par une autre qui passe la barrière
                var b = p.bete;
                if ((b.activite == Activite.Errance || b.activite == Activite.Broute) && b.paturage && b.paturage.Contient(b.transform.position)
                    && b.paturage.AvantLaCloture(b.transform.position, new Vector3(d.x, 0f, d.y).normalized, 0.6f) < 0.1f) continue;
                p.bete.corps.Move(new Vector3(d.x, -0.02f, d.y));
            }
        }

        // L'écart entre deux corps (de museau à croupe), et la direction qui éloigne a de b.
        static float Distance(in Place a, in Place b, out Vector2 vers)
        {
            float mieux = float.MaxValue;
            Vector2 ecart = Vector2.zero;
            void Essayer(Vector2 e) { float d = e.sqrMagnitude; if (d < mieux) { mieux = d; ecart = e; } }
            Essayer(a.museau - Proche(a.museau, b.croupe, b.museau));
            Essayer(a.croupe - Proche(a.croupe, b.croupe, b.museau));
            Essayer(Proche(b.museau, a.croupe, a.museau) - b.museau);
            Essayer(Proche(b.croupe, a.croupe, a.museau) - b.croupe);
            bool croises = Cote(a.croupe, a.museau, b.croupe) * Cote(a.croupe, a.museau, b.museau) < 0f
                        && Cote(b.croupe, b.museau, a.croupe) * Cote(b.croupe, b.museau, a.museau) < 0f;
            float distance = croises ? 0f : Mathf.Sqrt(mieux);
            if (croises || distance < 0.05f) ecart = a.centre - b.centre;   // l'une sur l'autre : par les centres
            if (ecart.sqrMagnitude < 0.0001f) ecart = new Vector2(1f, 0.3f);
            vers = ecart.normalized;
            return distance;
        }

        static Vector2 Proche(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float l = ab.sqrMagnitude;
            return l < 0.0001f ? a : a + ab * Mathf.Clamp01(Vector2.Dot(p - a, ab) / l);
        }

        static float Cote(Vector2 a, Vector2 b, Vector2 p) => (b.x - a.x) * (p.y - a.y) - (b.y - a.y) * (p.x - a.x);

        // Du bord de son corps (museau, flanc ou croupe) à ce point, à plat.
        public float EcartDuCorps(Vector3 point)
        {
            var p = MaPlace();
            var la = new Vector2(point.x, point.z);
            return Mathf.Max(0f, (la - Proche(la, p.croupe, p.museau)).magnitude - p.rayon);
        }

        // Conduite, elle suit celle de devant au lieu de lui rentrer dedans : 1, la voie est libre ; 0, elle attend.
        float VoieLibre()
        {
            var moi = MaPlace();
            Vector2 avant = (moi.museau - moi.croupe).sqrMagnitude > 0.0001f ? (moi.museau - moi.croupe).normalized : Vector2.up;
            float libre = 1f, monReste = CheminTroupeau.Reste(transform.position);
            foreach (var b in toutes)
            {
                if (!b || b == this || b.Sauvage || b.Transportee || b == traversee) continue;
                if ((b.transform.position - transform.position).sqrMagnitude > 49f) continue;
                // seulement celles qui passent avant elle (les autres lui font place)
                // (celles qui montent : l'ordre de la file, pas la distance ; sinon la première attendait la deuxième, qui l'attendait)
                bool avantMoi = b.DansLeCheminDuVan || (b.Choisie && (VersLaRampe || b.VersLaRampe
                    ? b.VersLaRampe && (!VersLaRampe || TroupeauChoisi.Rang(b) < TroupeauChoisi.Rang(this))
                    : CheminTroupeau.Reste(b.transform.position) < monReste));
                if (!avantMoi) continue;
                var elle = b.MaPlace();
                Vector2 vers = Proche(moi.museau, elle.croupe, elle.museau) - moi.museau;
                float d = vers.magnitude;
                if (d > 0.05f && Vector2.Dot(vers / d, avant) < 0.5f) continue;
                libre = Mathf.Min(libre, Mathf.Clamp01((d - moi.rayon - elle.rayon - MargeEntreBetes) / 1.2f));
            }
            return libre;
        }
    }
}
