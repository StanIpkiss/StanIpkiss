using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // LES BÊTES FICTIVES EN FILE DERRIÈRE QUELQU'UN (2026-12-16, Docs/NegociationBoucherie.md) : le joueur ou l'homme des Hill. Elles marchent
    // dans ses pas, l'une derrière l'autre : plus il en livre, plus la file est longue (c'est ce qu'on compare d'un coup d'œil).
    public class FileDeBetes : MonoBehaviour
    {
        const float EcartMeneur = 2.6f, EcartBetes = 2.5f, Pas = 0.3f;

        readonly List<BeteFictive> betes = new List<BeteFictive>();
        readonly List<Vector3> trace = new List<Vector3>();   // ses pas, du plus ancien au plus récent

        public IReadOnlyList<BeteFictive> Betes => betes;

        public static FileDeBetes De(Transform meneur)
        {
            var file = meneur.GetComponent<FileDeBetes>();
            return file ? file : meneur.gameObject.AddComponent<FileDeBetes>();
        }

        public void Prendre(BeteFictive bete)
        {
            if (!bete || betes.Contains(bete)) return;
            if (betes.Count == 0) { trace.Clear(); trace.Add(transform.position); }
            betes.Add(bete);
            bete.SuivreFile(this);
        }

        public void Lacher(BeteFictive bete) => betes.Remove(bete);

        void Update()
        {
            betes.RemoveAll(b => !b);
            if (betes.Count == 0) return;
            if (trace.Count == 0 || (trace[trace.Count - 1] - transform.position).sqrMagnitude > Pas * Pas) trace.Add(transform.position);
            int garder = Mathf.CeilToInt((EcartMeneur + (betes.Count + 2) * EcartBetes) / Pas) + 20;
            if (trace.Count > garder * 2) trace.RemoveRange(0, trace.Count - garder);
        }

        // Où doit être cette bête (faux : le meneur n'a pas encore assez marché, elle attend son tour sur place).
        public bool Place(BeteFictive bete, out Vector3 place)
        {
            place = bete.transform.position;
            int rang = betes.IndexOf(bete);
            if (rang < 0) return false;
            float reste = EcartMeneur + rang * EcartBetes;
            Vector3 avant = transform.position;
            for (int i = trace.Count - 1; i >= 0; i--)
            {
                float d = Vector3.Distance(avant, trace[i]);
                if (d >= reste && d > 0.0001f) { place = Vector3.Lerp(avant, trace[i], reste / d); return true; }
                reste -= d;
                avant = trace[i];
            }
            return false;
        }
    }
}
