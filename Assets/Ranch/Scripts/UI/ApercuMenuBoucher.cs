using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace Ranch
{
    // La scène d'essai du menu du boucher (2026-11-10, Benjamin : « c'est long de lancer le jeu pour tester l'interface : fais-moi une scène
    // où tu me montres l'interface »). Faite par « Ranch > Essais > Scène d'essai du menu du boucher » (Assets/Ranch/Scenes/Essais/MenuBoucher.unity).
    // En Play : cinq bêtes posées sur le sol, réglées d'après les paliers du boucher (deux qui atteignent le plus haut, une le premier, deux
    // refusées), puis le menu s'ouvre tout seul, sans joueur. Fermé (Échap, [E]) ou tout vendu : [Espace] (ou R) le rouvre avec cinq
    // bêtes neuves. Aucun joueur, aucune carte : le Play démarre vite.
    public class ApercuMenuBoucher : MonoBehaviour
    {
        [Tooltip("Le boucher de la scène (prefab PnjBoucher) : ses paliers et ses prix.")]
        [SerializeField] Boucher boucher;
        [SerializeField] GameObject prefabVache, prefabTaureau;
        [Tooltip("La caméra de la scène (le joueur absent) : les bêtes restent visibles pendant leur photo.")]
        [SerializeField] Camera cameraScene;

        readonly List<Bovin> betes = new List<Bovin>();

        IEnumerator Start()
        {
            // sans oreille, aucun son (Benjamin, 2026-11-10 : « les sons ne marchent pas ») : en jeu, c'est la caméra du joueur qui l'a
            if (!FindAnyObjectByType<AudioListener>())
            {
                var cam = cameraScene ? cameraScene : Camera.main;
                if (cam) cam.gameObject.AddComponent<AudioListener>();
                else gameObject.AddComponent<AudioListener>();
            }
            yield return Ouvrir();
        }

        void Update()
        {
            var clavier = UnityEngine.InputSystem.Keyboard.current;
            if (clavier == null || MenuBoucher.ApercuOuvert) return;
            if (clavier.spaceKey.wasPressedThisFrame || clavier.rKey.wasPressedThisFrame) StartCoroutine(Ouvrir());
        }

        IEnumerator Ouvrir()
        {
            if (!boucher || !prefabVache || !prefabTaureau) { Debug.LogError("Aperçu du boucher : boucher ou prefabs de bêtes manquants.", this); yield break; }
            foreach (var b in betes) if (b) Destroy(b.gameObject);
            betes.Clear();
            var paliers = boucher.LesPaliers;
            if (paliers.Length == 0) { Debug.LogError("Aperçu du boucher : il n'a aucun palier (ReglagesRanch > paliersBoucher).", this); yield break; }
            var haut = paliers[paliers.Length - 1];
            var bas = paliers[0];
            var r = boucher.Reglages;
            float qualiteExcellente = r ? r.qualiteElevageExcellent + 4f : 95f, qualiteBonne = r ? (r.qualiteElevageBon + r.qualiteElevageExcellent) / 2f : 80f;
            // cinq bêtes (Benjamin, 2026-11-10 : « ajoute 5 bêtes pour voir ») : de tout, pour voir la liste et chaque cas
            var reglages = new (GameObject prefab, float sante, float poids, float mois, float qualite)[]
            {
                (prefabVache, Mathf.Min(100f, haut.santeMin + 5f), haut.poidsMin + 30f, (haut.ageMois.x + haut.ageMois.y) / 2f, qualiteExcellente),      // excellente
                (prefabTaureau, Mathf.Min(100f, bas.santeMin + 4f), bas.poidsMin + 20f, (bas.ageMois.x + bas.ageMois.y) / 2f, qualiteBonne),              // supérieur
                (prefabVache, Mathf.Max(0f, bas.santeMin - 25f), bas.poidsMin - 120f, Mathf.Max(1f, bas.ageMois.x - 8f), r ? r.qualiteElevageMoyen - 10f : 40f), // refusée
                (prefabTaureau, Mathf.Min(100f, haut.santeMin + 3f), haut.poidsMin + 50f, (haut.ageMois.x + haut.ageMois.y) / 2f, qualiteExcellente),    // excellent
                (prefabVache, Mathf.Min(100f, bas.santeMin + 8f), bas.poidsMin + 10f, bas.ageMois.y + 6f, qualiteBonne),                                // trop vieille : refusée
            };
            for (int i = 0; i < reglages.Length; i++)
            {
                var go = Instantiate(reglages[i].prefab, transform.position + Vector3.right * (i - 2) * 4f, Quaternion.Euler(0f, 160f, 0f));
                go.name = $"Bête d'essai {i + 1}";
                if (go.TryGetComponent(out Bovin b)) betes.Add(b);
            }
            // leur Start pose leurs valeurs de départ : les nôtres une image après
            yield return null;
            yield return null;
            for (int i = 0; i < betes.Count; i++)
            {
                var b = betes[i];
                if (!b) continue;
                var (_, sante, poids, mois, qualite) = reglages[i];
                Poser(b, typeof(Bovin), "sante", sante);
                Poser(b, typeof(Bovin), "poids", poids);
                Poser(b, typeof(Bovin), "ageMinutes", mois * (r ? r.secondesParMois : 60f) / 60f);
                Poser(b, typeof(Animal), "cumulJauges", qualite * 100000f);
                Poser(b, typeof(Animal), "minutesSuivies", 100000f);
                Poser(b, typeof(Animal), "cumulNoteNourriture", 0f);
                Poser(b, typeof(Animal), "unitesMangees", 0f);
            }
            MenuBoucher.OuvrirApercu(boucher, new List<Bovin>(betes), cameraScene ? cameraScene : Camera.main);
        }

        static void Poser(object cible, System.Type type, string champ, float valeur)
        {
            var f = type.GetField(champ, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            if (f != null) f.SetValue(cible, valeur);
        }
    }
}
