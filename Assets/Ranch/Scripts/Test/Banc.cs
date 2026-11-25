#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Ranch.Tests
{
    // Le banc d'essai : tout ce dont un scénario a besoin (voir Docs/Tests.md). Il monte un monde vide, fait jouer chaque scénario à pas de temps fixe
    // (60 images par seconde de jeu : le même résultat à chaque fois) et écrit un rapport. Se lance par « Ranch > Tests > Lancer les scénarios »
    // ou en ligne de commande (Tools/Test/lancer-tests.ps1). Éditeur seulement.
    public class Banc : MonoBehaviour
    {
        // ───── Démarrage (après le passage en Play demandé par LanceurTests) ─────
        public static string FichierDemande => Path.Combine(Path.GetDirectoryName(Application.dataPath), "Temp", "banc_demande.txt");
        public static string DossierRapport => Path.Combine(Path.GetDirectoryName(Application.dataPath), "Logs", "Tests", "derniere");

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Demarrer()
        {
            if (!File.Exists(FichierDemande)) return;
            // Une demande de plus d'une minute est un reste (le passage en Play demandé a échoué : compilation, dialogue…) : sans ça, le banc se
            // lançait au Play suivant de Benjamin, sans qu'il l'ait voulu.
            bool perimee = (DateTime.Now - File.GetLastWriteTime(FichierDemande)).TotalSeconds > 60;
            string[] noms = File.ReadAllText(FichierDemande).Split(new[] { ',', '\n', '\r', ' ' }, StringSplitOptions.RemoveEmptyEntries);
            File.Delete(FichierDemande);
            if (perimee) { Debug.Log("Banc : ancienne demande d'essai ignorée (plus d'une minute)."); return; }
            var banc = new GameObject("Banc d'essai").AddComponent<Banc>();
            DontDestroyOnLoad(banc.gameObject);
            banc.StartCoroutine(banc.ToutSecurise(noms));
        }

        public static List<Scenario> Tous()
        {
            return typeof(Scenario).Assembly.GetTypes()
                .Where(t => typeof(Scenario).IsAssignableFrom(t) && !t.IsAbstract && !t.IsNested && t.GetConstructor(Type.EmptyTypes) != null)
                .Select(t => (Scenario)Activator.CreateInstance(t))
                .OrderBy(s => s.Nom).ToList();
        }

        // ───── L'exécution ─────
        class Resultat { public Scenario scenario; public bool ok = true; public float duree; public string erreur; }

        readonly List<Resultat> resultats = new List<Resultat>();
        Scenario courant;
        Resultat resultat;
        string dossier;
        float debut;
        readonly List<string> notes = new List<string>();
        readonly List<string> echecs = new List<string>();
        readonly Dictionary<string, List<(float t, float v)>> series = new Dictionary<string, List<(float t, float v)>>();
        readonly Dictionary<string, List<(float t, Vector3 p)>> traces = new Dictionary<string, List<(float t, Vector3 p)>>();
        readonly List<(string nom, Transform cible)> pistes = new List<(string nom, Transform cible)>();
        readonly List<Camera> cameras = new List<Camera>();
        readonly HashSet<Key> enfoncees = new HashSet<Key>();
        public Transform Monde { get; private set; }
        Keyboard clavier;

        // Secondes de jeu écoulées depuis le début du scénario.
        public float Temps => Time.time - debut;

        // Une erreur du banc lui-même ne doit jamais laisser Unity tourner dans le vide : on la note et on quitte.
        IEnumerator ToutSecurise(string[] noms)
        {
            var interne = Tout(noms);
            while (true)
            {
                bool suite;
                try { suite = interne.MoveNext(); }
                catch (Exception e)
                {
                    Remettre();
                    Debug.LogError("Banc : erreur du banc d'essai : " + e);
                    Directory.CreateDirectory(DossierRapport);
                    File.WriteAllText(Path.Combine(DossierRapport, "rapport.txt"), "ERREUR DU BANC : " + e);
                    if (Application.isBatchMode) EditorApplication.Exit(2); else EditorApplication.isPlaying = false;
                    yield break;
                }
                if (!suite) yield break;
                yield return interne.Current;
            }
        }

        IEnumerator Tout(string[] noms)
        {
            Time.captureFramerate = 60;
            // Sans fenêtre de jeu active (lancement en ligne de commande), l'Input System coupe les appareils : on lui dit de les garder (rétabli à la fin,
            // ou par Remettre si l'essai est interrompu).
            var reglagesEntree = InputSystem.settings;
            comportementAvant = reglagesEntree.backgroundBehavior;
            editeurAvant = reglagesEntree.editorInputBehaviorInPlayMode;
            aRemettre = true;
            reglagesEntree.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            reglagesEntree.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            if (Directory.Exists(DossierRapport)) Directory.Delete(DossierRapport, true);
            Directory.CreateDirectory(DossierRapport);
            var disponibles = Tous();
            var choisis = noms.Length == 0 || noms.Contains("*") ? disponibles : disponibles.Where(s => noms.Contains(s.Nom)).ToList();
            foreach (var inconnu in noms.Where(n => n != "*" && disponibles.All(s => s.Nom != n)))
                resultats.Add(new Resultat { scenario = new Inconnu(inconnu), ok = false, erreur = "scénario introuvable" });
            yield return null;
            foreach (var s in choisis)
            {
                yield return Jouer(s);
                yield return null;   // le monde est vidé entre deux scénarios
            }
            Ecrire();
            Remettre();
            bool echec = resultats.Any(r => !r.ok);
            Debug.Log($"Banc : {resultats.Count(r => r.ok)}/{resultats.Count} scénarios réussis. Rapport : {DossierRapport}");
            if (Application.isBatchMode) EditorApplication.Exit(echec ? 1 : 0);
            else EditorApplication.isPlaying = false;
        }

        class Inconnu : Scenario
        {
            readonly string nom;
            public Inconnu(string nom) { this.nom = nom; }
            public override string Nom => nom;
            public override string Description => "";
            public override IEnumerator Jouer(Banc banc) { yield break; }
        }

        InputSettings.BackgroundBehavior comportementAvant;
        InputSettings.EditorInputBehaviorInPlayMode editeurAvant;
        bool aRemettre;

        // Tout ce que le banc a changé, remis comme avant : à la fin normale, sur une erreur du banc, et quand le banc est détruit (Benjamin quitte le
        // mode Play pendant un essai). Sans ça, les réglages de l'Input System, l'écoute de la console et le clavier simulé restaient.
        void Remettre()
        {
            Application.logMessageReceived -= Journaliser;
            Time.captureFramerate = 0;
            if (aRemettre)
            {
                InputSystem.settings.backgroundBehavior = comportementAvant;
                InputSystem.settings.editorInputBehaviorInPlayMode = editeurAvant;
                aRemettre = false;
            }
            RetirerClaviersDuBanc();
        }

        void OnDestroy() => Remettre();

        const string NomClavier = "Clavier du banc";

        // Tous les claviers simulés du banc encore branchés (ceux des essais d'avant compris).
        void RetirerClaviersDuBanc()
        {
            foreach (var appareil in InputSystem.devices.Where(d => d is Keyboard && (d.name.StartsWith("Clavier") && d.name.Contains("banc"))).ToList())
                InputSystem.RemoveDevice(appareil);
            clavier = null;
        }

        IEnumerator Jouer(Scenario s)
        {
            courant = s;
            resultat = new Resultat { scenario = s };
            resultats.Add(resultat);
            notes.Clear(); echecs.Clear(); series.Clear(); traces.Clear(); pistes.Clear(); cameras.Clear(); enfoncees.Clear();
            dossier = Path.Combine(DossierRapport, s.Nom);
            Directory.CreateDirectory(dossier);
            if (Monde) Destroy(Monde.gameObject);
            Monde = new GameObject("Monde de test").transform;
            // Un seul clavier simulé, retiré en fin d'essai : dans l'éditeur, un appareil ajouté survit à la sortie du mode Play ; un nouveau à
            // chaque essai, ils s'accumulaient (plus de 255 touches liées : « Control count per binding cannot exceed 255 » dans l'Input System).
            int avant = InputSystem.devices.Count(d => d is Keyboard);
            string noms = string.Join(", ", InputSystem.devices.Where(d => d is Keyboard).Select(d => d.name).Distinct().Take(5));
            RetirerClaviersDuBanc();
            Note($"claviers branchés : {avant} avant le nettoyage ({noms}…), {InputSystem.devices.Count(d => d is Keyboard)} après");
            clavier = InputSystem.AddDevice<Keyboard>(NomClavier);
            Application.logMessageReceived += Journaliser;
            debut = Time.time;
            IEnumerator enumerateur = s.Jouer(this);
            while (true)
            {
                bool suite;
                try { suite = enumerateur.MoveNext(); }
                catch (Exception e)
                {
                    resultat.ok = false;
                    resultat.erreur = e.GetType().Name + " : " + e.Message + "\n" + e.StackTrace;
                    break;
                }
                if (!suite) break;
                if (Temps > s.DureeMax)
                {
                    resultat.ok = false;
                    resultat.erreur = $"bloqué : plus de {s.DureeMax:F0} s de jeu";
                    break;
                }
                EnregistrerPistes();
                yield return enumerateur.Current;
            }
            Application.logMessageReceived -= Journaliser;
            LacherLesTouches();
            RetirerClaviersDuBanc();
            resultat.duree = Temps;
            if (echecs.Count > 0) resultat.ok = false;
            EcrireSeries();
        }

        // Les erreurs et exceptions que le jeu écrit pendant un scénario comptent comme des échecs (pas les avertissements).
        void Journaliser(string message, string pile, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
                echecs.Add($"{type} dans le jeu : {message}");
        }

        void EnregistrerPistes()
        {
            foreach (var (nom, cible) in pistes)
            {
                if (!cible) continue;
                if (!traces.TryGetValue(nom, out var liste)) traces[nom] = liste = new List<(float t, Vector3 p)>();
                liste.Add((Temps, cible.position));
            }
        }

        // ───── Ce qu'offre le banc aux scénarios ─────

        public void Note(string texte) { notes.Add($"[{Temps:F2} s] {texte}"); }

        public void Mesurer(string nom, float valeur)
        {
            if (!series.TryGetValue(nom, out var liste)) series[nom] = liste = new List<(float t, float v)>();
            liste.Add((Temps, valeur));
        }

        public float Derniere(string nom) => series.TryGetValue(nom, out var l) && l.Count > 0 ? l[l.Count - 1].v : float.NaN;
        public float Maximum(string nom) => series.TryGetValue(nom, out var l) && l.Count > 0 ? l.Max(x => x.v) : float.NaN;
        public float Minimum(string nom) => series.TryGetValue(nom, out var l) && l.Count > 0 ? l.Min(x => x.v) : float.NaN;

        public void Verifier(bool condition, string message)
        {
            notes.Add($"[{Temps:F2} s] {(condition ? "OK   " : "ÉCHEC")} {message}");
            if (!condition) echecs.Add(message);
        }

        public IEnumerator Attendre(float secondes)
        {
            float fin = Temps + secondes;
            while (Temps < fin) yield return null;
        }

        // Attend que la condition soit vraie (échec si elle ne l'est pas au bout de `max` secondes).
        public IEnumerator AttendreJusqua(Func<bool> condition, float max, string quoi)
        {
            float fin = Temps + max;
            while (!condition())
            {
                if (Temps > fin) { Verifier(false, $"trop long : {quoi} (plus de {max:F1} s)"); yield break; }
                yield return null;
            }
            Note($"atteint : {quoi}");
        }

        // Garde la position d'un point à chaque image (pour GlissementDesAppuis...).
        public void Suivre(string nom, Transform cible) { pistes.Add((nom, cible)); }

        // Arrête de suivre les points (les traces déjà gardées restent) : pour changer de phase sans mélanger les mesures.
        public void ArreterDeSuivre() { pistes.Clear(); }

        public IReadOnlyList<(float t, Vector3 p)> Trace(string nom) => traces.TryGetValue(nom, out var l) ? l : new List<(float t, Vector3 p)>();

        // Un pied qui touche le sol ne doit pas bouger : (médiane, 90e centile) de la vitesse horizontale (m/s) d'une trace quand elle est près de son
        // point le plus bas (à `marge` m près). C'est la mesure du glissement des sabots.
        public (float mediane, float p90) GlissementDesAppuis(string nom, float marge = 0.04f)
        {
            var l = Trace(nom);
            if (l.Count < 3) return (float.NaN, float.NaN);
            float bas = l.Min(x => x.p.y);
            var vitesses = new List<float>();
            for (int i = 1; i < l.Count; i++)
            {
                if (l[i].p.y > bas + marge || l[i - 1].p.y > bas + marge) continue;
                float dt = l[i].t - l[i - 1].t;
                if (dt <= 0f) continue;
                var d = l[i].p - l[i - 1].p;
                d.y = 0f;
                vitesses.Add(d.magnitude / dt);
            }
            if (vitesses.Count == 0) return (float.NaN, float.NaN);
            vitesses.Sort();
            return (vitesses[vitesses.Count / 2], vitesses[Mathf.Min(vitesses.Count - 1, (int)(vitesses.Count * 0.9f))]);
        }

        // Charge une vraie scène du jeu (chemin « Assets/Ranch/Scenes/BacASable.unity ») : le joueur, l'interface, les cheveaux... comme en vrai. Le monde de test
        // (Sol, Boite, Poser) se pose ensuite dans cette scène ; mettre l'arène LOIN du reste (`Arene`) pour ne pas la mélanger au décor.
        // Si cette scène est déjà celle qui joue (essai lancé dans l'éditeur de Benjamin, depuis sa scène ouverte), elle n'est PAS rechargée :
        // on teste exactement ce qu'il a, y compris ce qui n'est pas enregistré.
        public IEnumerator ChargerScene(string chemin)
        {
            if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().path != chemin)
            {
                var operation = UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(chemin, new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
                while (!operation.isDone) yield return null;
            }
            else Note($"scène {chemin} déjà ouverte : jouée telle quelle (pas rechargée)");
            Monde = new GameObject("Monde de test").transform;
            yield return Attendre(1f);   // les Start() de la scène
        }

        // Le point où poser une arène : très loin de tout (2000, 0, 2000).
        public static readonly Vector3 Arene = new Vector3(2000f, 0f, 2000f);

        // Le monde : un sol plat (collider) et un soleil.
        public GameObject Sol(float taille = 200f, Vector3? centre = null)
        {
            var sol = GameObject.CreatePrimitive(PrimitiveType.Plane);
            sol.name = "Sol de test";
            sol.transform.SetParent(Monde, false);
            sol.transform.position = centre ?? Vector3.zero;
            sol.transform.localScale = Vector3.one * (taille / 10f);
            sol.GetComponent<Renderer>().sharedMaterial = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = new Color(0.45f, 0.5f, 0.4f) };
            var soleil = new GameObject("Soleil de test").AddComponent<Light>();
            soleil.type = LightType.Directional;
            soleil.shadows = LightShadows.Soft;
            soleil.transform.SetParent(Monde, false);
            soleil.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            return sol;
        }

        // Une boîte fixe (mur, clôture, marche...) : centre `centre`, taille `taille`.
        public GameObject Boite(string nom, Vector3 centre, Vector3 taille, Color? couleur = null)
        {
            var b = GameObject.CreatePrimitive(PrimitiveType.Cube);
            b.name = nom;
            b.transform.SetParent(Monde, false);
            b.transform.position = centre;
            b.transform.localScale = taille;
            b.GetComponent<Renderer>().sharedMaterial = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = couleur ?? new Color(0.6f, 0.4f, 0.25f) };
            return b;
        }

        // Un prefab du projet (chemin « Assets/... », ou nom de prefab dans Assets/Ranch/Prefabs), posé dans le monde.
        public GameObject Poser(string prefab, Vector3 position, float cap = 0f)
        {
            string chemin = prefab.StartsWith("Assets/") ? prefab
                : AssetDatabase.FindAssets(prefab + " t:Prefab", new[] { "Assets/Ranch/Prefabs" })
                    .Select(AssetDatabase.GUIDToAssetPath).FirstOrDefault(c => Path.GetFileNameWithoutExtension(c) == prefab);
            var modele = chemin != null ? AssetDatabase.LoadAssetAtPath<GameObject>(chemin) : null;
            if (!modele) throw new InvalidOperationException($"prefab introuvable : {prefab}");
            var objet = Instantiate(modele, position, Quaternion.Euler(0f, cap, 0f), Monde);
            objet.name = modele.name;
            return objet;
        }

        // Une caméra qui regarde `vise` depuis `position` (fixe) ...
        public Camera Camera(string nom, Vector3 position, Vector3 vise, float champ = 40f)
        {
            var c = NouvelleCamera(nom, champ);
            c.transform.SetPositionAndRotation(position, Quaternion.LookRotation(vise - position));
            return c;
        }

        // ... ou qui suit `cible` avec un décalage dans le repère de la cible.
        public Camera CameraSuit(string nom, Transform cible, Vector3 decalage, float hauteurVisee = 1f, float champ = 40f, bool repereMonde = false)
        {
            var c = NouvelleCamera(nom, champ);
            var suit = c.gameObject.AddComponent<SuiviCamera>();
            suit.cible = cible;
            suit.decalage = decalage;
            suit.hauteurVisee = hauteurVisee;
            suit.repereMonde = repereMonde;   // le décalage est dans le repère du monde (cible qui culbute : la caméra reste droite)
            suit.Placer();
            return c;
        }

        Camera NouvelleCamera(string nom, float champ)
        {
            var objet = new GameObject("Caméra " + nom);
            objet.transform.SetParent(Monde, false);
            var c = objet.AddComponent<Camera>();
            c.enabled = false;   // elle ne rend que sur demande (Capturer)
            c.fieldOfView = champ;
            c.clearFlags = CameraClearFlags.SolidColor;
            c.backgroundColor = new Color(0.55f, 0.68f, 0.82f);
            c.nearClipPlane = 0.1f;
            c.farClipPlane = 400f;
            cameras.Add(c);
            return c;
        }

        class SuiviCamera : MonoBehaviour
        {
            public Transform cible;
            public Vector3 decalage;
            public float hauteurVisee;
            public bool repereMonde;
            void LateUpdate() => Placer();
            public void Placer()
            {
                if (!cible) return;
                transform.position = repereMonde ? cible.position + decalage : cible.TransformPoint(decalage);
                transform.rotation = Quaternion.LookRotation(cible.position + Vector3.up * hauteurVisee - transform.position);
            }
        }

        // Une image de chaque caméra : <étiquette>_<caméra>_t<temps>.png dans le dossier du scénario.
        public void Capturer(string etiquette, int largeur = 800, int hauteur = 450)
        {
            foreach (var c in cameras)
            {
                if (!c) continue;
                if (c.TryGetComponent<SuiviCamera>(out var suit)) suit.Placer();
                var rt = new RenderTexture(largeur, hauteur, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                c.targetTexture = rt;
                c.Render();
                var avant = RenderTexture.active;
                RenderTexture.active = rt;
                var tex = new Texture2D(largeur, hauteur, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, largeur, hauteur), 0, 0);
                tex.Apply();
                File.WriteAllBytes(Path.Combine(dossier, $"{etiquette}_{c.name.Replace("Caméra ", "")}_t{Temps:F1}.png"), tex.EncodeToPNG());
                RenderTexture.active = avant;
                c.targetTexture = null;
                Destroy(rt);
                Destroy(tex);
            }
        }

        // Le clavier simulé (le jeu lit Keyboard.current) : Touche(Key.W, true) l'enfonce, Touche(Key.W, false) la relâche.
        // L'événement part de l'état ACTUEL du clavier : une touche relâchée doit y être remise à 0 explicitement (sinon elle reste enfoncée).
        public void Touche(Key touche, bool enfoncee)
        {
            if (enfoncee) enfoncees.Add(touche); else enfoncees.Remove(touche);
            using (StateEvent.From(clavier, out var evenement))
            {
                if (!enfoncee) clavier[touche].WriteValueIntoEvent(0f, evenement);
                foreach (var k in enfoncees) clavier[k].WriteValueIntoEvent(1f, evenement);
                InputSystem.QueueEvent(evenement);
            }
        }

        // Une touche appuyée un court instant.
        public IEnumerator Appuyer(Key touche, float secondes = 0.1f)
        {
            Touche(touche, true);
            yield return Attendre(secondes);
            Touche(touche, false);
        }

        // Toutes en un seul événement : plusieurs événements dans la même image partiraient chacun de l'état d'avant et se contrediraient.
        public void LacherLesTouches()
        {
            if (enfoncees.Count == 0 || clavier == null || !clavier.added) { enfoncees.Clear(); return; }
            var relachees = enfoncees.ToArray();
            enfoncees.Clear();
            using (StateEvent.From(clavier, out var evenement))
            {
                foreach (var k in relachees) clavier[k].WriteValueIntoEvent(0f, evenement);
                InputSystem.QueueEvent(evenement);
            }
        }

        // ───── Le rapport ─────
        void EcrireSeries()
        {
            foreach (var kv in series)
                File.WriteAllLines(Path.Combine(dossier, "mesure_" + kv.Key.Replace('/', '_').Replace(' ', '_') + ".csv"),
                    new[] { "t;valeur" }.Concat(kv.Value.Select(x => $"{x.t:F3};{x.v:F4}")));
            var texte = new StringBuilder();
            texte.AppendLine($"Scénario : {courant.Nom} — {courant.Description}");
            texte.AppendLine($"Résultat : {(resultat.ok ? "RÉUSSI" : "ÉCHEC")} en {resultat.duree:F1} s de jeu");
            if (resultat.erreur != null) texte.AppendLine("Erreur : " + resultat.erreur);
            foreach (var e in echecs.Distinct()) texte.AppendLine("Échec : " + e);
            foreach (var kv in series)
                texte.AppendLine($"Mesure {kv.Key} : min {kv.Value.Min(x => x.v):F3}, max {kv.Value.Max(x => x.v):F3}, dernière {kv.Value[kv.Value.Count - 1].v:F3} ({kv.Value.Count} valeurs)");
            foreach (var n in notes) texte.AppendLine(n);
            File.WriteAllText(Path.Combine(dossier, "rapport.txt"), texte.ToString());
        }

        void Ecrire()
        {
            var texte = new StringBuilder();
            texte.AppendLine($"BANC D'ESSAI — {DateTime.Now:yyyy-MM-dd HH:mm:ss} — {resultats.Count(r => r.ok)}/{resultats.Count} réussis");
            foreach (var r in resultats)
            {
                texte.AppendLine($"{(r.ok ? "OK    " : "ÉCHEC ")} {r.scenario.Nom} ({r.duree:F1} s) — {r.scenario.Description}");
                if (r.erreur != null) texte.AppendLine("       " + r.erreur.Split('\n')[0]);
                string detail = Path.Combine(DossierRapport, r.scenario.Nom, "rapport.txt");
                if (File.Exists(detail))
                    foreach (var l in File.ReadAllLines(detail).Skip(2).Where(l => l.StartsWith("Échec") || l.StartsWith("Mesure") || l.Contains("ÉCHEC")))
                        texte.AppendLine("       " + l);
            }
            File.WriteAllText(Path.Combine(DossierRapport, "rapport.txt"), texte.ToString());
        }
    }
}
#endif
