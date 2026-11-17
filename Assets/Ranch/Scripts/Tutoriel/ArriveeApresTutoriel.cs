using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Ranch
{
    // La carte principale s'ouvre à la fin du tutoriel (EtapeVisiteHill) : John commence au repère « DepartApresTutoriel »
    // (devant « Ton terrain », posé par la migration « Mettre à jour la carte ouverte »). Hors de cette arrivée, la carte
    // s'ouvre comme d'habitude (aucun effet). Le composant se pose tout seul au chargement de la scène.
    public class ArriveeApresTutoriel : MonoBehaviour
    {
        public const string NomRepere = "DepartApresTutoriel";
        public const string NomRepereStanley = "DepartChezStanley";

        // Vrai quand la scène qui va s'ouvrir vient du tutoriel (survit au rechargement de la scène).
        public static bool EnAttente;

        // Vrai quand la carte s'est ouverte à la fin du tutoriel : la suite du tutoriel (le terrain, le poulailler…) peut
        // commencer (voir EtapeAvecStanley.seulementApresLeTutoriel). Sans cela, la carte s'ouvre sans suite de tutoriel.
        public static bool SuiteActive;

        // Vrai de la pose de ce composant (l'arrivée depuis le tutoriel) jusqu'à ce que John soit placé (2026-11-17, audit : le placement ne
        // tenait qu'au décalage d'images entre la Sauvegarde et ce composant). Pendant ce temps, la sauvegarde transmise par le tutoriel,
        // rechargée, ne place pas John (Sauvegarde.Restaurer le lit) ; et ce composant attend la fin de ce chargement pour le placer.
        public static bool PlacementEnAttente { get; private set; }

        // Ce composant va placer John (il attend, et la carte a son repère) : la sauvegarde ne le place pas. Sans repère, rien ne change :
        // la sauvegarde le place, comme avant.
        public static bool VaPlacerJohn => PlacementEnAttente && (GameObject.Find(NomRepere) || GameObject.Find(NomRepereStanley));

        // Vrai quand ce composant a placé John dans la scène ouverte (jusqu'au prochain chargement de scène ; 2026-11-17, relecture) : une
        // reprise plus longue que son attente (20 s) ne le replace plus à la position sauvée dans le tutoriel (Sauvegarde.Restaurer le lit).
        public static bool JohnPlace { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Abonner()
        {
            EnAttente = false;
            SuiteActive = false;
            PlacementEnAttente = false;
            JohnPlace = false;
            PoseAutomatique.Abonner<ArriveeApresTutoriel>("ArriveeApresTutoriel", scene =>
            {
                // (à chaque scène ouverte : une partie rechargée par [F10] replace John normalement)
                JohnPlace = false;
                // Seulement à l'arrivée depuis le tutoriel (2026-11-17 : tout le tutoriel se fait dans sa scène ; avant, la carte lancée seule
                // posait aussi John devant le terrain, même par-dessus une sauvegarde rechargée).
                bool poser = EnAttente;
                EnAttente = false;
                return poser;
            });
        }

        void Awake() => PlacementEnAttente = true;
        void OnDestroy() => PlacementEnAttente = false;

        IEnumerator Start()
        {
            // Tout le monde a fait son Start (le joueur et son inventaire se règlent à ce moment-là).
            yield return null;
            yield return null;
            // Puis la partie transmise par le tutoriel est rechargée (Sauvegarde, écran noir) : John est placé APRÈS, quel que soit le
            // nombre d'images qu'elle prend (au plus 20 s, au cas où ; si elle dure plus, JohnPlace l'empêche de le replacer ensuite).
            float limite = Time.unscaledTime + 20f;
            while (Sauvegarde.Reprise && Time.unscaledTime < limite) yield return null;
            // Devant Ton terrain : le tutoriel fini, John est chez lui (2026-11-17 : tout le tutoriel, Stanley compris, se fait dans sa scène).
            var repere = GameObject.Find(NomRepere) ?? GameObject.Find(NomRepereStanley);
            var joueur = FindAnyObjectByType<Joueur>();
            if (!repere || !joueur)
            {
                Debug.LogWarning($"Ranch : pas de repère « {NomRepere} » dans cette carte : John reste à son départ habituel. " +
                                 "Ouvre la carte principale et lance « Ranch > Mettre à jour la carte ouverte ».");
                Destroy(gameObject);
                yield break;
            }
            Vector3 position = repere.transform.position;
            position.y = TrajetVoiture.HauteurSol(position, position.y) + 0.1f;
            var controleur = joueur.GetComponent<CharacterController>();
            if (controleur) controleur.enabled = false;
            joueur.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, repere.transform.eulerAngles.y, 0f));
            var mains = FindAnyObjectByType<Mains>();
            if (mains && mains.CameraJoueur) mains.CameraJoueur.localRotation = Quaternion.identity;
            if (controleur) controleur.enabled = true;
            joueur.ReprendreRegard();
            JohnPlace = true;
            Destroy(gameObject);
        }
    }
}
