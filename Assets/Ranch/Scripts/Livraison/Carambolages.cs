using System;
using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // LES CHOCS ENTRE LE CONVOI ET LES HILL (2026-12-27, Benjamin : « j'ai pas senti qu'ils pouvaient me percuter, il faudrait accentuer ça » ; « améliorer
    // les collisions dans la phase de confrontation »). Le pick-up de John, sa remorque, les pick-up des Hill : des boîtes. Quand deux se touchent, l'élan
    // passe de l'une à l'autre selon leur poids : on se fait pousser, on les pousse, ils tournent si on les prend de coin. Un Hill qui attaque
    // (PiloteTraqueHill.EnAttaque) pousse plus fort : ReglagesLivraison.forcePercute.
    // POUSSER (6e essai : « quand je pousse la voiture, faudrait que je sente que je puisse quand même gérer ») : le nez contre eux, en accélérant, leur
    // pick-up cède toujours. Au milieu il recule devant nous, lentement ; vers un bout, il tourne et le passage s'ouvre (ReglagesLivraison.vitessePousser).
    // L'ESCORTE DE JOHN (VoitureDEscorte) : elle rentre dans les Hill, leur moteur cale ; le convoi, lui, la pousse sans rien sentir : elle ne le gêne jamais.
    // (après PareChocs, avant la conduite)
    [DefaultExecutionOrder(-45)]
    public class Carambolages : MonoBehaviour
    {
        // Un coup entre le convoi et un pick-up des Hill.
        public struct Coup
        {
            public GuetHill hill;
            public bool surRemorque;   // (faux : sur le pick-up de John)
            public bool parEux;        // ils l'ont fait exprès
            public float force;        // m/s : à quelle vitesse ils se sont touchés
            public Vector3 pousse;     // de combien la vitesse du pick-up de John a changé
            public Vector3 point;
        }

        const float Rebond = 0.15f, ForceCoup = 1.2f, Silence = 0.3f, MasseRemorque = 2.4f;
        const float Colle = 0.05f, Peine = 0.9f, SansConducteur = 1.35f;   // m ; ce que pousser lui coûte de reprise (m/s²) ; plus facile quand personne ne freine

        public event Action<Coup> Choc;
        // John pousse un pick-up des Hill de tout son moteur.
        public bool Pousse => Time.time - dernierePoussee < 0.15f;
        float dernierePoussee = -1f, prochaineGomme;

        PareChocs john;
        Remorque remorque;
        IReadOnlyList<GuetHill> groupes;
        ReglagesLivraison reglages;
        Vector3 dernierLieu, vitesseRemorque, milieuRemorque;
        float demiLargeurRemorque = 1.55f, demiLongueurRemorque = 4.45f;
        readonly Dictionary<GuetHill, float> dernier = new Dictionary<GuetHill, float>();

        public bool Actif { get; set; }
        public List<PiloteTraqueHill> Escorte { get; } = new List<PiloteTraqueHill>();
        const float ChocEscorte = 2.5f, ForceEscorte = 1.6f;   // m/s ; de combien elle pousse plus fort qu'un simple contact

        public void Preparer(PareChocs lui, Remorque r, IReadOnlyList<GuetHill> hill, ReglagesLivraison regles)
        {
            john = lui;
            remorque = r;
            groupes = hill;
            reglages = regles;
            john.Masse = 1.8f;       // (avec ce qu'il tire)
            john.Adherence = 7f;
            var boite = r.GetComponent<BoxCollider>();
            if (boite)
            {
                milieuRemorque = boite.center;
                demiLargeurRemorque = boite.size.x / 2f;
                demiLongueurRemorque = boite.size.z / 2f;
            }
            dernierLieu = r.transform.position;
        }

        static Vector2 Plan(Vector3 v) => new Vector2(v.x, v.z);
        static Vector3 Monde(Vector2 v, float y = 0f) => new Vector3(v.x, y, v.y);

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f || !john) return;
            Vector3 lieu = remorque.transform.position;
            vitesseRemorque = Vector3.ProjectOnPlane(lieu - dernierLieu, Vector3.up) / dt;
            if (vitesseRemorque.sqrMagnitude > 1600f) vitesseRemorque = Vector3.zero;   // (déplacée d'un coup)
            dernierLieu = lieu;
            if (!Actif) return;
            for (int i = 0; i < groupes.Count; i++)
            {
                var g = groupes[i];
                if (!g || !g.PickUp.gameObject.activeInHierarchy) continue;
                var p = PareChocs.De(g.PickUp);
                ContreJohn(g, p);
                ContreRemorque(g, p);
                for (int j = i + 1; j < groupes.Count; j++)
                    if (groupes[j] && groupes[j].PickUp.gameObject.activeInHierarchy) EntreEux(p, PareChocs.De(groupes[j].PickUp));
            }
            for (int i = 0; i < Escorte.Count; i++)
            {
                var e = Escorte[i];
                if (!e || !e.gameObject.activeInHierarchy) continue;
                var p = PareChocs.De(e.Vehicule);
                foreach (var g in groupes) if (g && g.PickUp.gameObject.activeInHierarchy) LEscorte(e, p, g);
                for (int j = i + 1; j < Escorte.Count; j++)
                    if (Escorte[j] && Escorte[j].gameObject.activeInHierarchy) EntreEux(p, PareChocs.De(Escorte[j].Vehicule));
                Ecarter(p, john.Boite, Plan(john.Vitesse));
                var t = remorque.transform;
                Ecarter(p, new ChocsDeBoites.Boite(t.TransformPoint(milieuRemorque), t.forward, demiLargeurRemorque, demiLongueurRemorque), Plan(vitesseRemorque));
            }
        }

        // À quelle vitesse ces deux points se rapprochent (m/s ; négatif : ils s'écartent).
        static float Rapprochement(PareChocs a, Vector2 vitesseB, Vector2 point, Vector2 sens)
            => Vector2.Dot(ChocsDeBoites.VitesseAuPoint(Plan(a.Vitesse), a.Vrille, Plan(a.transform.position), point) - vitesseB, sens);

        void ContreJohn(GuetHill g, PareChocs p)
        {
            var lui = john.Boite;
            bool gaz = john.Vehicule.Gaz > 0f;
            if (gaz) lui.demiLongueur += Colle;   // (en poussant, il reste contre eux)
            if (!ChocsDeBoites.Toucher(p.Boite, lui, out var sens, out float profondeur, out var point)) return;
            float c = Rapprochement(p, ChocsDeBoites.VitesseAuPoint(Plan(john.Vitesse), john.Vrille, Plan(john.transform.position), point), point, sens);
            Vector3 ou = Monde(point, john.transform.position.y + 0.8f), vers = Monde(sens), pousse = Vector3.zero;
            bool expres = g.Pilote.EnAttaque, nez = Vector3.Dot(john.transform.forward, -vers) > 0.5f;
            if (gaz && nez) profondeur = Mathf.Max(0f, profondeur - Colle);
            // pousser : pas un choc, ils avancent ensemble
            float v = Vector3.Dot(john.Vitesse, -vers), vite = (g.SeDefend ? Mathf.Min(reglages.vitessePousserArme, reglages.vitessePousser) : reglages.vitessePousser) / 3.6f * (g.Pilote.Cale || g.Pilote.Ordre == PiloteTraqueHill.Consigne.Arret ? SansConducteur : 1f);
            if (gaz && nez && vite > 0f && c < 1.5f && v < vite + 0.6f) { Pousser(p, -vers, Mathf.Clamp(v, 0.2f, vite), vite, profondeur, ou); return; }
            // Qui a tapé ? Lui, s'il allait vers eux, ou si, côte à côte, il a donné un coup de volant de leur côté.
            float versEux = Vector3.Dot(john.transform.right, -vers);
            bool coupDeVolant = Mathf.Abs(versEux) > 0.6f && john.Vehicule.Braquage * Mathf.Sign(versEux) > 3f;
            bool ilFonce = c > 0f && !expres && (coupDeVolant || Vector3.Dot(john.Vitesse, -vers) > c * 0.5f);
            if (c > 0f)
            {
                float elan = ChocsDeBoites.Elan(c, p.Masse, john.Masse, c > 1.5f ? Rebond : 0f);
                pousse = vers * (elan / john.Masse * (expres && c > 1f ? reglages.forcePercute : 1f));
                p.Encaisser(-vers * (elan / p.Masse), ou);
                john.Encaisser(pousse, ou);
            }
            if (ilFonce) g.Pilote.Caler(c * 3.6f, Mathf.Abs(Vector3.Dot(vers, john.transform.forward)) < 0.5f);   // (c'est lui qui leur rentre dedans)
            float part = john.Masse / (john.Masse + p.Masse);
            p.Deplacer(-vers * (profondeur * part));
            john.Deplacer(vers * (profondeur * (1f - part)));
            Prevenir(g, false, expres, c, pousse, ou);
        }

        void Pousser(PareChocs p, Vector3 sens, float v, float vite, float profondeur, Vector3 ou)
        {
            dernierePoussee = Time.time;
            p.Trainer(sens, v, ou);
            if (v > 0.4f) john.Vehicule.Heurter(-Peine * Time.deltaTime);
            float reste = vite;
            if (profondeur > 0f)
            {
                float cede = Vector3.Dot(p.Deplacer(sens * profondeur), sens);
                if (cede < profondeur) john.Deplacer(-sens * (profondeur - cede));
                if (profondeur > 0.02f && cede < profondeur * 0.4f) reste = 0.3f;   // (une haie derrière lui : ça ne passe pas)
            }
            john.Vehicule.ButerDevant(reste);
            // ses pneus raclent
            if (v < 0.5f || Time.time < prochaineGomme) return;
            prochaineGomme = Time.time + 0.05f;
            var t = p.transform;
            EclatsDeChoc.Fumer(t.TransformPoint(new Vector3(UnityEngine.Random.value < 0.5f ? -0.85f : 0.85f, 0.2f, UnityEngine.Random.value < 0.5f ? -1.4f : 1.4f)), new Color(0.88f, 0.86f, 0.82f, 0.4f), 0.8f, Vector3.up * 0.4f);
        }

        void ContreRemorque(GuetHill g, PareChocs p)
        {
            var t = remorque.transform;
            var boite = new ChocsDeBoites.Boite(t.TransformPoint(milieuRemorque), t.forward, demiLargeurRemorque, demiLongueurRemorque);
            if (!ChocsDeBoites.Toucher(p.Boite, boite, out var sens, out float profondeur, out var point)) return;
            float c = Rapprochement(p, Plan(vitesseRemorque), point, sens);
            bool expres = g.Pilote.FonceDansLaRemorque;   // (le bélier : il vise la remorque)
            Vector3 ou = Monde(point, t.position.y + 1f), vers = Monde(sens), pousse = Vector3.zero;
            if (c > 0f)
            {
                float elan = ChocsDeBoites.Elan(c, p.Masse, MasseRemorque, c > 1.5f ? Rebond : 0f);
                Vector3 dv = vers * (elan / MasseRemorque * (expres && c > 1f ? reglages.forcePercute : 1f));
                p.Encaisser(-vers * (elan / p.Masse), ou);
                // dans son sens : tout le convoi le sent ; de côté : elle se balance et chasse, et tire un peu l'arrière du pick-up
                Vector3 local = t.InverseTransformDirection(dv);
                float bras = t.InverseTransformPoint(ou).z;
                remorque.Cogner(local.x, local.x * bras * 3f);
                pousse = t.forward * (local.z * 0.8f) + t.right * (local.x * 0.25f);
                john.Encaisser(pousse, john.transform.position - john.transform.forward * 2f);
            }
            p.Deplacer(-vers * profondeur);
            Prevenir(g, true, expres, c, pousse, ou);
        }

        // Une voiture de John contre un pick-up des Hill.
        void LEscorte(PiloteTraqueHill e, PareChocs p, GuetHill g)
        {
            var lui = PareChocs.De(g.PickUp);
            float c = EntreEux(p, lui, out var ou);
            if (c < ChocEscorte || e.Ordre != PiloteTraqueHill.Consigne.Percuter || e.Cible != g.PickUp) return;
            Vector3 vers = Vector3.ProjectOnPlane(g.PickUp.transform.position - p.transform.position, Vector3.up).normalized;
            lui.Encaisser(vers * (c * 0.5f * (ForceEscorte - 1f)), ou);
            EclatsDeChoc.Jaillir(ou, c);
            g.Pilote.CalerParLEscorte(c * 3.6f);
            e.APercute();
        }

        // Le convoi de John la pousse ; lui ne sent rien.
        static void Ecarter(PareChocs p, ChocsDeBoites.Boite boite, Vector2 vitesse)
        {
            if (!ChocsDeBoites.Toucher(p.Boite, boite, out var sens, out float profondeur, out var point)) return;
            float c = Rapprochement(p, vitesse, point, sens);
            if (c > 0f) p.Encaisser(-Monde(sens) * c, Monde(point, p.transform.position.y + 0.8f));
            p.Deplacer(-Monde(sens) * profondeur);
        }

        static void EntreEux(PareChocs a, PareChocs b) => EntreEux(a, b, out _);
        // Rend à quelle vitesse ils se sont touchés (m/s ; 0 : ils ne se touchent pas).
        static float EntreEux(PareChocs a, PareChocs b, out Vector3 ou)
        {
            ou = default;
            if (!ChocsDeBoites.Toucher(a.Boite, b.Boite, out var sens, out float profondeur, out var point)) return 0f;
            float c = Rapprochement(a, ChocsDeBoites.VitesseAuPoint(Plan(b.Vitesse), b.Vrille, Plan(b.transform.position), point), point, sens);
            ou = Monde(point, a.transform.position.y + 0.8f);
            Vector3 vers = Monde(sens);
            if (c > 0f)
            {
                float elan = ChocsDeBoites.Elan(c, a.Masse, b.Masse, c > 1.5f ? Rebond : 0f);
                a.Encaisser(-vers * (elan / a.Masse), ou);
                b.Encaisser(vers * (elan / b.Masse), ou);
            }
            a.Deplacer(-vers * (profondeur * 0.5f));
            b.Deplacer(vers * (profondeur * 0.5f));
            return Mathf.Max(0f, c);
        }

        void Prevenir(GuetHill g, bool surRemorque, bool parEux, float force, Vector3 pousse, Vector3 point)
        {
            if (force < ForceCoup) return;
            if (dernier.TryGetValue(g, out float quand) && Time.time - quand < Silence) return;
            dernier[g] = Time.time;
            g.Pilote.ATouche();
            EclatsDeChoc.Jaillir(point, force);
            Choc?.Invoke(new Coup { hill = g, surRemorque = surRemorque, parEux = parEux, force = force, pousse = pousse, point = point });
        }
    }
}
