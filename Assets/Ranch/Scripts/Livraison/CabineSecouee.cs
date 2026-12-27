using UnityEngine;

namespace Ranch
{
    // CE QUE JOHN RESSENT AU VOLANT QUAND ÇA TAPE (2026-12-27, Benjamin : « la voiture elle s'arrête, j'avais même pas vu, je comprenais pas trop ») : sa tête
    // continue sur sa lancée (en avant si on le freine, de côté si on le pousse), revient, et la vue tremble. Bloqué contre eux, pied au plancher : ça vibre.
    // La caisse qui bascule : RouesAuSol.Cogner. (avant Joueur, qui pose la caméra)
    [DefaultExecutionOrder(-44)]
    public class CabineSecouee : MonoBehaviour
    {
        const float Raideur = 13f, Amorti = 0.4f;

        Joueur joueur;
        Transform cabine;
        Vector3 tete, vitesse;   // (repère du véhicule, m)
        float tremble;
        bool actif;

        // Il pousse de tout son moteur contre quelque chose qui ne cède pas.
        public bool Force { get; set; }

        public static CabineSecouee De(Joueur j)
        {
            var c = j.GetComponent<CabineSecouee>();
            if (!c) c = j.gameObject.AddComponent<CabineSecouee>();
            c.joueur = j;
            return c;
        }

        public void MonterDans(Transform vehicule) => cabine = vehicule;

        // La vitesse du véhicule vient de changer de « dv » (m/s, repère du monde).
        public void Cogner(Vector3 dv, float force = 0f)
        {
            if (!cabine) return;
            Vector3 l = cabine.InverseTransformDirection(dv);
            l.y = 0f;
            l = Vector3.ClampMagnitude(l, 11f);
            vitesse -= new Vector3(l.x * 0.34f, 0f, l.z * 0.24f);
            tremble = Mathf.Max(tremble, Mathf.Clamp01(0.2f + Mathf.Max(l.magnitude, force) / 10f));
            actif = true;
        }

        public void Calmer()
        {
            tete = vitesse = Vector3.zero;
            tremble = 0f;
            Force = false;
            if (actif) Poser();
            actif = false;
        }

        void Update()
        {
            if (!actif && !Force) return;
            actif = true;
            float dt = Mathf.Min(Time.deltaTime, 0.04f);
            vitesse += (-tete * (Raideur * Raideur) - vitesse * (2f * Amorti * Raideur)) * dt;
            tete += vitesse * dt;
            tete = new Vector3(Mathf.Clamp(tete.x, -0.14f, 0.14f), 0f, Mathf.Clamp(tete.z, -0.1f, 0.16f));
            tremble = Mathf.MoveTowards(tremble, 0f, dt * 1.9f);
            Poser();
            if (!Force && tremble <= 0f && tete.sqrMagnitude < 0.000004f && vitesse.sqrMagnitude < 0.0004f) Calmer();
        }

        void Poser()
        {
            if (!joueur) return;
            joueur.DecalagePorte = cabine ? cabine.TransformDirection(tete) : Vector3.zero;
            joueur.TangagePorte = tete.z * 75f;
            joueur.RoulisPorte = -tete.x * 110f;
            float t = Time.time, fort = tremble * tremble * 3.4f + (Force ? 0.22f : 0f);
            joueur.SecousseCamera = new Vector2(Mathf.Sin(t * 43f), Mathf.Cos(t * 35f)) * fort;
        }
    }
}
