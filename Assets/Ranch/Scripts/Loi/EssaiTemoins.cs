using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // Le PANNEAU de la scène d'essai des témoins (Ranch > Essais > Scène d'essai des témoins ; 2026-11-14, Benjamin : « on fera des tests
    // dans une scène »). Ses boutons sont dans l'inspecteur, en Play (EssaiTemoinsEditeur) : refermer la voiture, remettre les témoins à
    // leur place, changer l'heure (jour, nuit), et ce que fait chaque témoin.
    public class EssaiTemoins : MonoBehaviour
    {
        [SerializeField] VoitureVolable voiture;

        readonly List<(TemoinPnj temoin, Vector3 position, Vector3 face)> departs = new List<(TemoinPnj, Vector3, Vector3)>();

        public IEnumerable<TemoinPnj> Temoins
        {
            get { foreach (var d in departs) if (d.temoin) yield return d.temoin; }
        }

        void Start()
        {
            foreach (var t in FindObjectsByType<TemoinPnj>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                var r = DialoguePnj.RacineDe(t.transform);
                departs.Add((t, r.position, r.forward));
            }
            Delits.Fini += Bilan;
        }

        void OnDestroy() => Delits.Fini -= Bilan;

        // MESURE (2026-11-14, Benjamin : « il n'y a qu'un PNJ qui me voit ») : à la fin de chaque délit, ce qu'a fait chaque témoin, ou
        // pourquoi il n'a rien vu, dans la Console (« [Témoins] »).
        void Bilan(ActeDelit acte)
        {
            var temps = FindAnyObjectByType<Temps>();
            var texte = new System.Text.StringBuilder($"[Témoins] fin du délit {acte.delit?.genre}" +
                (temps ? $" ({Temps.FormatHeure(temps.Heure)})" : "") + (acte.denonce ? ", dénoncé" : ", pas dénoncé") + " :");
            foreach (var (temoin, _, _) in departs)
            {
                if (!temoin) continue;
                var r = DialoguePnj.RacineDe(temoin.transform);
                float d = acte.auteur ? Vector3.Distance(r.position, acte.auteur.position) : -1f;
                texte.Append($"\n  {r.name} (à {d:0} m) : {temoin.BilanDe(acte)}");
            }
            Debug.Log(texte.ToString());
        }

        public void RefermerVoiture()
        {
            if (voiture && voiture.Voiture) voiture.Voiture.Refermer();
        }

        // Les témoins oublient tout et reviennent à leur place.
        public void RemettreTemoins()
        {
            foreach (var (temoin, position, face) in departs)
            {
                if (!temoin) continue;
                temoin.EssaiRemettre();
                CorpsPnj.De(temoin.transform).Teleporter(position, face);
            }
        }

        // Le joueur : vie pleine, debout.
        public void SoignerJoueur()
        {
            var j = FindAnyObjectByType<Joueur>();
            var v = j ? j.GetComponent<Vie>() : null;
            if (v) v.Remettre();
        }

        public void Heure(float h)
        {
            var temps = FindAnyObjectByType<Temps>();
            if (temps) temps.Restaurer(temps.Jour, h);
        }
    }
}
