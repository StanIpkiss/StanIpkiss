using System.IO;
using UnityEngine;

namespace Ranch
{
    // L'ESSAI DU VOL DE BÊTES (scène Assets/Ranch/Scenes/Essais/VolDeBetes.unity) : la nuit tombe, le vol part tout seul après quelques secondes.
    // Boutons et état dans l'inspecteur (EssaiVolDeBetesEditeur) ; journal Logs/Tests/vol_betes.txt : chaque étape, l'heure de l'essai, où est
    // le joueur, les vies.
    public class EssaiVolDeBetes : MonoBehaviour
    {
        [SerializeField] VolDeBetes vol;
        [Tooltip("Le vol part tout seul après … s (0 : seulement avec le bouton).")]
        [SerializeField, Min(0f)] float departAuto = 8f;
        [SerializeField, Range(0f, 24f)] float heure = 22f;
        [Tooltip("L'argent de John au début de l'essai (de quoi les payer).")]
        [SerializeField, Min(0)] int argentDepart = 1000;

        const string Journal = "Logs/Tests/vol_betes.txt";
        Temps temps;
        bool lance;
        float prochaineMesure;

        public VolDeBetes Vol => vol;

        void Start()
        {
            temps = FindAnyObjectByType<Temps>();
            Heure(heure);
            Argent.Restaurer(argentDepart);
            vol.Evenement += Noter;
            Directory.CreateDirectory(Path.GetDirectoryName(Journal));
            File.WriteAllText(Journal, $"Essai du vol de bêtes — {System.DateTime.Now:yyyy-MM-dd HH:mm:ss}\n");
        }

        void OnDestroy() { if (vol) vol.Evenement -= Noter; }

        void Update()
        {
            if (!lance && departAuto > 0f && Time.timeSinceLevelLoad > departAuto) Lancer();
            if (vol.EtapeEnCours == VolDeBetes.Etape.Attend || vol.EtapeEnCours == VolDeBetes.Etape.Parti || vol.EtapeEnCours == VolDeBetes.Etape.Repousse) return;
            if (Time.time < prochaineMesure) return;
            prochaineMesure = Time.time + 2f;
            Noter($"(mesure) {Etat()}");
        }

        public void Lancer()
        {
            lance = true;
            vol.Lancer();
        }

        // Le lendemain matin (comme après une nuit au lit).
        public void Lendemain() { if (temps) temps.Dormir(); }

        public void Heure(float h) { if (temps) temps.Restaurer(temps.Jour, h); }

        // Tout en une phrase : qui est où, dans quel état.
        public string Etat()
        {
            var j = Joueur.Actuel;
            string Homme(string nom, HommeDeMain h) => $"{nom} {Position(h.transform)}{(h.Assis ? " assis" : "")}{(h.EnBagarre ? " en bagarre" : h.Pris ? " parle" : "")}{(h.Battu ? " BATTU" : "")} vie {Vie.De(h).Valeur:0}";
            return $"{vol.EtapeEnCours} ; alerte {(vol.Alerte ? "oui" : "non")} ; chargées {vol.Chargees}/{vol.Quota} ; pick-up {Position(vol.PickUp.transform)} {vol.PickUp.Vitesse:0.0} m/s ; "
                   + $"{Homme("chargeur", vol.Chargeur)} ; {Homme("guetteur", vol.Guetteur)} ; joueur {(j ? Position(j.transform) + $" vie {Vie.De(j).Valeur:0}" : "absent")}";
        }

        static string Position(Transform t) => $"({t.position.x:0},{t.position.z:0})";

        void Noter(string quoi)
        {
            string ligne = $"[{Time.timeSinceLevelLoad:0.0} s] {quoi}";
            if (!quoi.StartsWith("(mesure)")) Debug.Log("Ranch : vol de bêtes : " + ligne, this);
            try { File.AppendAllText(Journal, ligne + "\n"); } catch (System.Exception) { }
        }
    }
}
