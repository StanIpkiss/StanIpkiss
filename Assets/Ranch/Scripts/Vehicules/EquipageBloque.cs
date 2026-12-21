using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // UN VÉHICULE DE PNJ QUE LE JOUEUR BLOQUE (2026-12-21 ; Docs/Agacement.md) : arrêté depuis quelques secondes parce que le joueur (à pied, à cheval, son
    // véhicule, sa remorque, ses bêtes) est juste devant lui, ou derrière quand il recule : quelqu'un descend et va lui parler (Agacement). Pendant ce temps le
    // véhicule reste à l'arrêt ; après, il remonte et ils repartent.
    // Celui qui conduit dit seulement : quand il est arrêté (Arrete), qui descend (Descendre) et comment il remonte (Remonter).
    public class EquipageBloque : MonoBehaviour
    {
        public Func<bool> Arrete;
        public Func<Transform> Descendre;            // le met dehors, et rend celui qui descend (null : personne)
        public Func<Transform, IEnumerator> Remonter;
        public Transform Arriere;                    // il recule : le bout de derrière est celui-ci (sa remorque) ; null : il regarde devant
        public Action<string> Noter;

        public bool EnCours { get; private set; }
        public bool ParVehicule => parVehicule;
        // L'homme descendu a perdu la bagarre.
        public bool Battu { get; private set; }

        VehiculeAMoteur vehicule;
        float bloqueDepuis, prochainRegard;
        bool parVehicule;
        static readonly Collider[] touches = new Collider[32];

        public static EquipageBloque Sur(VehiculeAMoteur v)
        {
            var e = v.GetComponent<EquipageBloque>();
            if (!e) e = v.gameObject.AddComponent<EquipageBloque>();
            e.vehicule = v;
            return e;
        }

        void Update()
        {
            if (EnCours || Arrete == null || Time.time < prochainRegard) return;
            prochainRegard = Time.time + 0.2f;
            // (une seconde où il avance d'un rien n'efface pas tout)
            if (vehicule.EstConduite || !Arrete() || Mathf.Abs(vehicule.Vitesse) > 0.3f || !JoueurDansLePassage()) { bloqueDepuis = Mathf.Max(0f, bloqueDepuis - 0.2f); return; }
            bloqueDepuis += 0.2f;
            var r = ReglagesRanch.Charges;
            if (bloqueDepuis >= (r ? r.agacementAvantDescendre : 3f) && Agacement.Loin(transform.position) < 25f) Reagir(JoueurDansLePassage, () => parVehicule);
        }

        // Il descend régler ça ; « gene » : tant que c'est bloqué.
        public void Reagir(Func<bool> gene, Func<bool> avecSonVehicule, float portee = 25f)
        {
            if (!EnCours && Descendre != null) StartCoroutine(Regler(gene, avecSonVehicule, portee));
        }

        IEnumerator Regler(Func<bool> gene, Func<bool> avecSonVehicule, float portee)
        {
            bloqueDepuis = 0f;
            var lui = Descendre();
            if (!lui) yield break;
            EnCours = vehicule.Retenu = true;
            Battu = false;
            var agacement = Agacement.De(lui);
            yield return agacement.Regler(gene, avecSonVehicule, Noter, portee);
            Battu = agacement.Battu;
            if (lui && Remonter != null) yield return Remonter(lui);
            EnCours = vehicule.Retenu = false;
        }

        void OnDisable()
        {
            if (vehicule) vehicule.Retenu = false;
            EnCours = false;
        }

        // Le joueur, ou quelque chose à lui, dans les 4 m devant (ou derrière) lui.
        public bool JoueurDansLePassage()
        {
            parVehicule = false;
            if (Joueur.Actuel && Vie.De(Joueur.Actuel).EstKO) return false;
            bool dedans = false;
            foreach (var c in Passage(vehicule, Arriere, 4f, 1.4f))
                if (Agacement.EstAuJoueur(c, out bool v)) { dedans = true; if (v) parVehicule = true; }
            return dedans;
        }

        // Ce qu'il y a sur « longueur » m devant ce véhicule, ou derrière « arriere » (sans lui ni ce qu'il tire).
        static readonly List<Collider> trouves = new List<Collider>();
        public static List<Collider> Passage(VehiculeAMoteur v, Transform arriere, float longueur, float demiLargeur)
        {
            trouves.Clear();
            if (longueur <= 0f) return trouves;
            var t = arriere ? arriere : v.transform;
            float z = arriere ? Bout(t, false) - longueur / 2f : Bout(t, true) + longueur / 2f;
            int n = Physics.OverlapBoxNonAlloc(t.TransformPoint(new Vector3(0f, 1.1f, z)), new Vector3(demiLargeur, 0.9f, longueur / 2f), touches, t.rotation, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
                if (!touches[i].transform.IsChildOf(v.transform) && !touches[i].transform.IsChildOf(t)) trouves.Add(touches[i]);
            return trouves;
        }

        // Le bout de ce véhicule ou de cette remorque, dans son repère : le plus loin de ses rendus, vers l'avant ou vers l'arrière.
        static readonly Dictionary<(Transform, bool), float> bouts = new Dictionary<(Transform, bool), float>();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Oublier() => bouts.Clear();

        public static float Bout(Transform t, bool avant)
        {
            if (bouts.TryGetValue((t, avant), out float z)) return z;
            z = 0f;
            foreach (var rendu in t.GetComponentsInChildren<MeshRenderer>())
            {
                if (rendu.GetComponentInParent<Animal>() || rendu.GetComponentInParent<CorpsPnj>()) continue;
                // (une remorque accrochée sous le véhicule n'est pas le véhicule)
                var remorque = rendu.GetComponentInParent<Remorque>();
                if (remorque && remorque.transform != t && !t.IsChildOf(remorque.transform)) continue;
                var b = rendu.localBounds;
                var m = t.worldToLocalMatrix * rendu.transform.localToWorldMatrix;
                for (int i = 0; i < 8; i++)
                {
                    float d = m.MultiplyPoint3x4(b.center + Vector3.Scale(b.extents, new Vector3((i & 1) == 0 ? -1f : 1f, (i & 2) == 0 ? -1f : 1f, (i & 4) == 0 ? -1f : 1f))).z;
                    z = avant ? Mathf.Max(z, d) : Mathf.Min(z, d);
                }
            }
            return bouts[(t, avant)] = z;
        }
    }
}
