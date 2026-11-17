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

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Abonner()
        {
            EnAttente = false;
            SuiteActive = false;
            PoseAutomatique.Abonner<ArriveeApresTutoriel>("ArriveeApresTutoriel", scene =>
            {
                // Seulement à l'arrivée depuis le tutoriel (2026-11-17 : tout le tutoriel se fait dans sa scène ; avant, la carte lancée seule
                // posait aussi John devant le terrain, même par-dessus une sauvegarde rechargée).
                bool poser = EnAttente;
                EnAttente = false;
                return poser;
            });
        }

        IEnumerator Start()
        {
            // Tout le monde a fait son Start (le joueur et son inventaire se règlent à ce moment-là).
            yield return null;
            yield return null;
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
            Destroy(gameObject);
        }
    }
}
