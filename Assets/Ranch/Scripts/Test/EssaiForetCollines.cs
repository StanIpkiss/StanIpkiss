using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Ranch
{
    // L'ESSAI DE LA FORÊT DES COLLINES (2026-12-08, Docs/Exterieur.md « Forêt des collines ») : un morceau des vraies collines de la carte
    // (relief, sols, sapins copiés), et ce qui peut remplacer les sapins des collines (hors de la zone jouable) :
    //   [1] les vrais sapins (comme aujourd'hui) ; [2] la forêt des collines (le choix de Benjamin, 2026-12-08 : ForetDesCollines, sapins dessinés
    //   en série au pied des collines, canopée en relief au-delà de 150 m du bord, des sapins plantés en plus) ; [3] les collines sans arbres.
    //   [C] point de vue suivant (au bord de la zone, à 150 m, à 400 m, en l'air) ; [M] mesure chaque effet au même endroit (journal
    //   Logs/Tests/foret_collines.txt). La caméra vole (CameraVitrine : touches du joueur, Maj, Espace / Ctrl ; B saison, V vent, N nuit).
    // Le terrain garde son asset (tous les sapins) : pour 2, 3 et 4, il montre une copie sans les sapins des collines, faite au lancement.
    public class EssaiForetCollines : MonoBehaviour
    {
        [SerializeField] Terrain terrain;
        [Tooltip("Index (dans les arbres du terrain) des sapins des collines, posé par la construction de la scène.")]
        [SerializeField] int[] arbresDesCollines;
        [Tooltip("L'objet de la forêt des collines (ForetDesCollines).")]
        [SerializeField] GameObject foret;
        [SerializeField] Transform[] pointsDeVue;
        [SerializeField] CameraVitrine cameraVol;
        [Tooltip("Pour chaque effet : secondes pour se poser, puis secondes mesurées.")]
        [SerializeField] float repos = 1.5f, duree = 3f;

        static readonly string[] Effets = { "Vrais sapins", "Forêt des collines", "Collines sans arbres" };
        const string Journal = "Logs/Tests/foret_collines.txt";

        TerrainData avec, sans;
        int effet, point;
        bool mesureEnCours;
        string derniereMesure = "";
        readonly FrameTiming[] temps = new FrameTiming[1];
        float imageLissee, gpuLissee;

        void Start()
        {
            if (!terrain) { Debug.LogWarning("Essai de la forêt des collines : pas de terrain."); enabled = false; return; }
            avec = terrain.terrainData;
            var collines = new HashSet<int>(arbresDesCollines ?? new int[0]);
            sans = Instantiate(avec);
            sans.name = avec.name + " (sans les sapins des collines)";
            sans.SetTreeInstances(avec.treeInstances.Where((a, i) => !collines.Contains(i)).ToArray(), false);
            Choisir(0);
            AllerAuPoint(0);
            Debug.Log($"Essai de la forêt des collines : {avec.treeInstances.Length} sapins, dont {collines.Count} dans les collines. " +
                      "[1] vrais sapins, [2] la forêt des collines, [3] sans arbres ; [C] point de vue ; [M] mesurer.");
        }

        void OnDestroy()
        {
            if (terrain && avec) terrain.terrainData = avec;
            if (sans) Destroy(sans);
        }

        void Update()
        {
            FrameTimingManager.CaptureFrameTimings();
            if (FrameTimingManager.GetLatestTimings(1, temps) > 0)
            {
                imageLissee = Mathf.Lerp(imageLissee, (float)temps[0].cpuFrameTime, 0.05f);
                gpuLissee = Mathf.Lerp(gpuLissee, (float)temps[0].gpuFrameTime, 0.05f);
            }
            var clavier = Keyboard.current;
            if (clavier == null || mesureEnCours) return;
            if (clavier.digit1Key.wasPressedThisFrame) Choisir(0);
            if (clavier.digit2Key.wasPressedThisFrame) Choisir(1);
            if (clavier.digit3Key.wasPressedThisFrame) Choisir(2);
            if (clavier.cKey.wasPressedThisFrame) AllerAuPoint(point + 1);
            // la touche marquée M sur le clavier du joueur (sur un clavier français, mKey est la touche « , » : position d'un clavier anglais)
            var toucheM = clavier.FindKeyOnCurrentKeyboardLayout("m") ?? clavier.mKey;
            if (toucheM.wasPressedThisFrame) StartCoroutine(Mesurer());
        }

        void Choisir(int e)
        {
            effet = e;
            terrain.terrainData = e == 0 ? avec : sans;
            if (foret) foret.SetActive(e == 1);
            Debug.Log($"Essai de la forêt des collines : {Effets[e]}");
        }

        void AllerAuPoint(int p)
        {
            if (pointsDeVue == null || pointsDeVue.Length == 0 || !cameraVol) return;
            point = (p % pointsDeVue.Length + pointsDeVue.Length) % pointsDeVue.Length;
            var cible = pointsDeVue[point];
            if (cible) cameraVol.Placer(cible.position, cible.rotation);
        }

        // Chaque effet au même endroit : temps d'image (processeur) et carte graphique, médianes ; puis l'effet d'avant revient.
        IEnumerator Mesurer()
        {
            mesureEnCours = true;
            int avant = effet;
            var t = new StringBuilder();
            t.AppendLine($"Forêt des collines : mesure du {System.DateTime.Now:yyyy-MM-dd HH:mm:ss}");
            t.AppendLine($"Point de vue : {(pointsDeVue != null && point < pointsDeVue.Length && pointsDeVue[point] ? pointsDeVue[point].name : "?")}, " +
                         $"caméra {(cameraVol ? cameraVol.transform.position : Vector3.zero):F0} ; écran {Screen.width} × {Screen.height}");
            t.AppendLine($"Sapins : {avec.treeInstances.Length}, dont {arbresDesCollines?.Length ?? 0} dans les collines. Médianes par image ({repos:0.0} s pour se poser, {duree:0} s mesurées).");
            t.AppendLine();
            t.AppendLine($"  {"Effet",-26} {"image",7} {"i/s",5} {"CPU jeu",8} {"carte gr.",10} {"batches",8} {"triangles",10}");
            var resultats = new List<string>();
            for (int e = 0; e < Effets.Length; e++)
            {
                Choisir(e);
                yield return new WaitForSecondsRealtime(repos);
                var image = new List<float>();
                var jeu = new List<float>();
                var gpu = new List<float>();
                var batches = new List<int>();
                var triangles = new List<int>();
                float fin = Time.realtimeSinceStartup + duree;
                while (Time.realtimeSinceStartup < fin)
                {
                    yield return null;
                    image.Add(Time.unscaledDeltaTime * 1000f);
                    if (FrameTimingManager.GetLatestTimings(1, temps) > 0)
                    {
                        jeu.Add((float)temps[0].cpuMainThreadFrameTime);
                        gpu.Add((float)temps[0].gpuFrameTime);
                    }
#if UNITY_EDITOR
                    batches.Add(UnityEditor.UnityStats.batches);
                    triangles.Add(UnityEditor.UnityStats.triangles);
#endif
                }
                float im = Mediane(image);
                string ligne = $"  {Effets[e],-26} {im,7:0.0} {(im > 0f ? 1000f / im : 0f),5:0} {Mediane(jeu),8:0.0} {Mediane(gpu),10:0.0} " +
                               $"{MedianeEntiere(batches),8} {MedianeEntiere(triangles) / 1000,9}k";
                t.AppendLine(ligne);
                Debug.Log("Essai de la forêt des collines :" + ligne);
            }
            Choisir(avant);
            Directory.CreateDirectory(Path.GetDirectoryName(Journal));
            File.WriteAllText(Journal, t.ToString(), Encoding.UTF8);
            derniereMesure = $"mesure écrite : {Journal}";
            Debug.Log($"Essai de la forêt des collines : mesure finie ({Journal}).");
            mesureEnCours = false;
        }

        static float Mediane(List<float> l) => l.Count == 0 ? 0f : l.OrderBy(x => x).ElementAt(l.Count / 2);
        static int MedianeEntiere(List<int> l) => l.Count == 0 ? 0 : l.OrderBy(x => x).ElementAt(l.Count / 2);

        // L'état en clair (scène d'essai seulement) : l'effet montré, le point de vue, le temps d'image.
        void OnGUI()
        {
            string vue = pointsDeVue != null && point < pointsDeVue.Length && pointsDeVue[point] ? pointsDeVue[point].name : "";
            string texte = $"{Effets[effet]}  ·  {vue}\nimage {imageLissee:0.0} ms ({(imageLissee > 0f ? 1000f / imageLissee : 0f):0} i/s), carte graphique {gpuLissee:0.0} ms" +
                           (mesureEnCours ? "\nmesure en cours…" : derniereMesure.Length > 0 ? "\n" + derniereMesure : "");
            GUI.Box(new Rect(10f, 10f, 430f, mesureEnCours || derniereMesure.Length > 0 ? 62f : 44f), GUIContent.none);
            GUI.Label(new Rect(18f, 14f, 420f, 60f), texte);
        }
    }
}
