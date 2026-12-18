using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // L'HOMME DES HILL QUI LIVRE LA BOUCHERIE (2026-12-16, Benjamin : « les Hill, ils ont des ranchs avec du bétail, et ils les vendent en grosse
    // quantité » ; Docs/NegociationBoucherie.md) : chaque semaine il sort LEUR PART de bêtes noires de leur ranch, les mène en file à l'enclos de
    // la boucherie et rentre. Leur part est tombée à 0 : il reste chez lui.
    public class ConvoiDesHill : MonoBehaviour
    {
        [Tooltip("Où il attend, devant leur ranch.")]
        [SerializeField] Transform chezLui;
        [Tooltip("Où il se tient à la boucherie pendant que ses bêtes entrent dans l'enclos.")]
        [SerializeField] Transform chezLeBoucher;
        [Tooltip("Son chemin, de chez lui à la boucherie (points de passage).")]
        [SerializeField] Transform[] route;
        [Tooltip("Son allure (m/s).")]
        [SerializeField] float allure = 2f;

        CorpsPnj corps;
        FileDeBetes file;
        bool dehors;
        int aLivrer;

        public string Etat { get; private set; } = "devant son ranch";
        public FileDeBetes File => file;

        // Leur part de la semaine (remplace une livraison pas encore partie).
        public void Livrer(int betes)
        {
            aLivrer = betes;
            if (!dehors) StartCoroutine(Tournee());
        }

        // La part des Hill a baissé : une livraison pas encore partie est réduite.
        public void Reduire(int betes) => aLivrer = Mathf.Min(aLivrer, betes);

        IEnumerator Tournee()
        {
            dehors = true;
            if (!corps) corps = CorpsPnj.De(transform);
            if (!file) file = FileDeBetes.De(transform);
            while (aLivrer > 0)
            {
                var n = NegociationBoucherie.Instance;
                int nombre = aLivrer;
                aLivrer = 0;
                // les bêtes les plus proches de l'ouverture d'abord
                var leurs = new List<BeteFictive>();
                foreach (var b in BeteFictive.Toutes) if (b.AQui == BeteFictive.Maitre.Hill && !b.File && b.Enclos == n.EnclosHill) leurs.Add(b);
                Vector3 porte = n.EnclosHill.PorteDehors;
                leurs.Sort((a, b) => (a.transform.position - porte).sqrMagnitude.CompareTo((b.transform.position - porte).sqrMagnitude));
                for (int i = 0; i < nombre && i < leurs.Count; i++) file.Prendre(leurs[i]);
                Etat = $"mène {file.Betes.Count} bêtes à la boucherie";
                NegociationBoucherie.Noter($"l'homme des Hill part livrer {file.Betes.Count} bêtes");
                corps.AllureMarche = allure;
                var aller = new List<Vector3>();
                foreach (var p in route) if (p) aller.Add(p.position);
                aller.Add(chezLeBoucher.position);
                yield return Marcher(aller, chezLeBoucher.forward);

                Etat = "fait entrer ses bêtes";
                n.RecevoirDesHill(file);
                yield return new WaitForSeconds(4f);

                Etat = "rentre à son ranch";
                var retour = new List<Vector3>();
                for (int i = route.Length - 1; i >= 0; i--) if (route[i]) retour.Add(route[i].position);
                retour.Add(chezLui.position);
                yield return Marcher(retour, chezLui.forward);
            }
            Etat = "devant son ranch";
            dehors = false;
        }

        // Jusqu'au bout, même si le joueur l'arrête pour lui parler (le corps garde son chemin et le reprend).
        IEnumerator Marcher(List<Vector3> chemin, Vector3 face)
        {
            corps.SuivreChemin(chemin, face);
            Vector3 fin = chemin[chemin.Count - 1];
            yield return null;
            for (float limite = Time.time + 150f; Time.time < limite; )
            {
                Vector3 d = fin - transform.position;
                d.y = 0f;
                if (d.magnitude < 0.8f) break;
                if (!corps.Suspendu && corps.Arrive) corps.SuivreChemin(new[] { fin }, face);
                yield return new WaitForSeconds(0.2f);
            }
        }
    }
}
