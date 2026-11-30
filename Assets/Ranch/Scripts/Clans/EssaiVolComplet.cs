using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // L'ESSAI DU VOL COMPLET (scène Assets/Ranch/Scenes/Essais/VolComplet.unity ; 2026-11-25, Benjamin : « ne fais pas les essais sur la carte
    // principale, ça plante ; un bouton pour l'appliquer sur une scène séparée ») : le vrai système de la carte (VolsDesHill, RouteVol, la
    // route, l'employé qui prévient), sur une petite boucle de route à lui. Le réseau routier de la carte est remplacé le temps de la scène.
    [DefaultExecutionOrder(-200)]
    public class EssaiVolComplet : MonoBehaviour
    {
        [Tooltip("Les Hill viennent tout seuls après … s.")]
        [SerializeField, Min(0f)] float departAuto = 6f;
        [SerializeField, Range(0f, 24f)] float heure = 10f;
        [SerializeField, Min(0)] int argentDepart = 1000;
        [SerializeField] Employe employe;
        [Tooltip("La loyauté de l'employé au début de l'essai.")]
        [SerializeField, Range(0f, 100f)] float loyaute = 70f;
        [Tooltip("Coché : une SAISIE de la banque (la bête la plus chère, sa valeur retirée de la dette) au lieu d'un vol (le bouton TOUT LANCER le règle).")]
        [SerializeField] bool saisie;

        ReseauRoutier reseau;
        bool lance, embauche;

        // La boucle : deux lignes droites (z = −45, le long du pâturage, et z = −150) reliées par des coins arrondis de 20 m.
        public static List<List<Vector3>> Axes()
        {
            var droite = new List<Vector3> { new Vector3(90f, 0f, -45f) };
            Coin(droite, new Vector3(110f, 0f, -65f), 90f, 0f);
            Coin(droite, new Vector3(110f, 0f, -130f), 0f, -90f);
            droite.Add(new Vector3(90f, 0f, -150f));
            var gauche = new List<Vector3> { new Vector3(-90f, 0f, -150f) };
            Coin(gauche, new Vector3(-110f, 0f, -130f), -90f, -180f);
            Coin(gauche, new Vector3(-110f, 0f, -65f), 180f, 90f);
            gauche.Add(new Vector3(-90f, 0f, -45f));
            return new List<List<Vector3>>
            {
                new List<Vector3> { new Vector3(-90f, 0f, -45f), new Vector3(90f, 0f, -45f) },
                droite,
                new List<Vector3> { new Vector3(90f, 0f, -150f), new Vector3(-90f, 0f, -150f) },
                gauche,
            };
        }

        static void Coin(List<Vector3> axe, Vector3 centre, float de, float a)
        {
            for (int i = 0; i <= 9; i++)
            {
                float angle = Mathf.Lerp(de, a, i / 9f) * Mathf.Deg2Rad;
                axe.Add(centre + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * 20f);
            }
        }

        void Awake()
        {
            reseau = ScriptableObject.CreateInstance<ReseauRoutier>();
            reseau.name = "Route de l'essai";
            reseau.hideFlags = HideFlags.DontSave;
            var axes = Axes();
            for (int i = 0; i < axes.Count; i++) reseau.noeuds.Add(new ReseauRoutier.Noeud { position = axes[i][0] });
            for (int i = 0; i < axes.Count; i++)
            {
                var t = new ReseauRoutier.Troncon { a = i, b = (i + 1) % axes.Count, axe = axes[i], demiChaussee = 4f };
                for (int k = 1; k < t.axe.Count; k++) t.longueur += Vector3.Distance(t.axe[k - 1], t.axe[k]);
                reseau.troncons.Add(t);
                reseau.noeuds[t.a].troncons.Add(i);
                reseau.noeuds[t.b].troncons.Add(i);
            }
            ReseauRoutier.Remplacer(reseau);
        }

        void OnDestroy()
        {
            ReseauRoutier.Remplacer(null);
            if (reseau) Destroy(reseau);
        }

        void Start()
        {
            var temps = FindAnyObjectByType<Temps>();
            if (temps) temps.Restaurer(temps.Jour, heure);
            Argent.Restaurer(argentDepart);
            // le téléphone de John (posé tout seul d'habitude)
            if (!FindAnyObjectByType<TelephoneJoueur>()) new GameObject("Téléphone du joueur").AddComponent<TelephoneJoueur>();
        }

        void Update()
        {
            if (!VolsDesHill.Instance) return;
            // l'employé d'abord, et le téléphone s'ouvre sur les contacts : on l'y voit ([Tab] le range)
            if (!embauche && Time.timeSinceLevelLoad > 2f)
            {
                embauche = true;
                if (employe)
                {
                    employe.Embaucher();
                    employe.ChangerLoyaute(loyaute - employe.Loyaute, "essai du vol");
                    VolsDesHill.Instance.essaiSurPlace = employe;
                }
                TelephoneJoueur.EssaiContacts();
            }
            if (lance || !embauche || Time.timeSinceLevelLoad < departAuto) return;
            lance = true;
            string refus = saisie ? VolsDesHill.Instance.EssaiSaisie() : VolsDesHill.Instance.EssaiLancer();
            if (refus != null) Debug.LogError($"Essai du vol : {refus}.", this);
        }
    }
}
