#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Ranch
{
    // [F11] « Signaler » (voir Docs/Outils.md), POUR LE DÉVELOPPEMENT seulement (éditeur et builds de développement) : quand quelque chose
    // ne va pas en jouant, F11 fige le jeu, prend une petite image, relève l'état du moment (joueur, ce qu'il tient, ce qu'il vise, le cheval
    // monté ou le plus proche, leurs réglages, les dernières erreurs de la console) et demande une phrase. Tout va dans
    // Logs/Retours/<date>/ (retour.txt + vue.jpg) : Claude part de ces chiffres au lieu d'une description.
    // Se met en place tout seul au lancement de chaque partie : rien à poser dans les scènes.
    public class Signalement : MonoBehaviour
    {
        const int LargeurImage = 960;
        const int MessagesGardes = 40;
        const float DistanceChevaux = 15f;

        static readonly Queue<string> messages = new Queue<string>();

        readonly JoueurFigePourMenu figeage = new JoueurFigePourMenu();
        bool ouvert, focusDonne;
        string phrase = "", etat, dossier;
        byte[] image;
        // La fenêtre de saisie est dessinée par un composant à part, allumé seulement quand elle est ouverte (un OnGUI permanent est appelé
        // plusieurs fois par image même sans rien dessiner) ; la lecture de [F11] reste dans Update.
        DessinIMGUI dessin;

        void Awake() => dessin = DessinIMGUI.Poser(gameObject, Dessiner);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Ecouter()
        {
            messages.Clear();
            Application.logMessageReceived -= Noter;
            Application.logMessageReceived += Noter;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Creer()
        {
            if (FindAnyObjectByType<Signalement>()) return;
            var objet = new GameObject("Signalement (F11)");
            objet.AddComponent<Signalement>();
            DontDestroyOnLoad(objet);
        }

        static void Noter(string texte, string pile, LogType type)
        {
            string ligne = $"[{Time.realtimeSinceStartup:0.0} s] {type} : {texte}";
            // La pile des erreurs, courte : les premières lignes disent où.
            if (type != LogType.Log && type != LogType.Warning && !string.IsNullOrEmpty(pile))
                ligne += "\n    " + string.Join("\n    ", pile.Split('\n').Take(5));
            messages.Enqueue(ligne);
            while (messages.Count > MessagesGardes) messages.Dequeue();
        }

        void Update()
        {
            var clavier = Keyboard.current;
            if (!ouvert && clavier != null && clavier.f11Key.wasPressedThisFrame) StartCoroutine(Ouvrir());
        }

        IEnumerator Ouvrir()
        {
            ouvert = true;
            etat = Relever();
            // L'image d'abord, telle que le joueur la voyait (avant la fenêtre de saisie).
            yield return new WaitForEndOfFrame();
            image = Capturer();
            figeage.Figer(this);
            phrase = "";
            focusDonne = false;
            if (dessin) dessin.enabled = true;
        }

        void Fermer(bool enregistrer)
        {
            if (enregistrer) Enregistrer();
            figeage.Rendre(this);
            ouvert = false;
            if (dessin) dessin.enabled = false;
        }

        void OnDestroy()
        {
            if (ouvert) figeage.Rendre(this);
        }

        void Dessiner()
        {
            if (!ouvert || image == null) return;
            var e = Event.current;
            if (e.type == EventType.KeyDown && (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter)) { Fermer(true); e.Use(); return; }
            if (e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape) { Fermer(false); e.Use(); return; }

            var cadre = new Rect(Screen.width / 2f - 300f, Screen.height / 2f - 70f, 600f, 140f);
            GUI.Box(cadre, "Signaler un problème (F11)");
            GUI.Label(new Rect(cadre.x + 12f, cadre.y + 26f, 576f, 20f), "Qu'est-ce qui ne va pas ? (Entrée : enregistrer, Échap : annuler)");
            GUI.SetNextControlName("PhraseSignalement");
            phrase = GUI.TextField(new Rect(cadre.x + 12f, cadre.y + 50f, 576f, 24f), phrase, 500);
            if (!focusDonne) { GUI.FocusControl("PhraseSignalement"); focusDonne = true; }
            if (GUI.Button(new Rect(cadre.x + 12f, cadre.y + 90f, 280f, 30f), "Enregistrer")) Fermer(true);
            if (GUI.Button(new Rect(cadre.x + 308f, cadre.y + 90f, 280f, 30f), "Annuler")) Fermer(false);
        }

        void Enregistrer()
        {
            string racine = Application.isEditor
                ? Path.Combine(Path.GetDirectoryName(Application.dataPath), "Logs", "Retours")
                : Path.Combine(Application.persistentDataPath, "Retours");
            dossier = Path.Combine(racine, System.DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss"));
            Directory.CreateDirectory(dossier);
            File.WriteAllText(Path.Combine(dossier, "retour.txt"), "Ce que Benjamin a vu : " + (phrase.Trim().Length > 0 ? phrase.Trim() : "(rien écrit)") + "\n\n" + etat, Encoding.UTF8);
            if (image != null) File.WriteAllBytes(Path.Combine(dossier, "vue.jpg"), image);
            Debug.Log("Ranch : signalement enregistré dans " + dossier);
        }

        static byte[] Capturer()
        {
            var ecran = ScreenCapture.CaptureScreenshotAsTexture();
            int largeur = Mathf.Min(LargeurImage, ecran.width);
            int hauteur = Mathf.Max(1, ecran.height * largeur / ecran.width);
            var rt = RenderTexture.GetTemporary(largeur, hauteur);
            Graphics.Blit(ecran, rt);
            var avant = RenderTexture.active;
            RenderTexture.active = rt;
            var petite = new Texture2D(largeur, hauteur, TextureFormat.RGB24, false);
            petite.ReadPixels(new Rect(0, 0, largeur, hauteur), 0, 0);
            petite.Apply();
            RenderTexture.active = avant;
            RenderTexture.ReleaseTemporary(rt);
            byte[] jpg = petite.EncodeToJPG(75);
            Destroy(ecran);
            Destroy(petite);
            return jpg;
        }

        // L'état du jeu au moment de F11, en texte (chiffres avec un point décimal).
        static string Relever()
        {
            var s = new StringBuilder();
            var culture = CultureInfo.InvariantCulture;
            string V(Vector3 v) => v.ToString("0.00");
            s.AppendLine($"Scène : {SceneManager.GetActiveScene().path}");
            s.AppendLine($"Temps de jeu : {Time.time.ToString("0.0", culture)} s, {(1f / Mathf.Max(Time.smoothDeltaTime, 1e-4f)).ToString("0", culture)} images/s");

            var joueur = Joueur.Actuel;
            if (joueur)
            {
                var cc = joueur.GetComponent<CharacterController>();
                var cam = Camera.main;
                s.AppendLine();
                s.AppendLine("== Joueur ==");
                s.AppendLine($"Position {V(joueur.transform.position)}, cap {joueur.transform.eulerAngles.y.ToString("0", culture)}°, accroupi {joueur.Accroupi}");
                if (cc) s.AppendLine($"Vitesse {V(cc.velocity)} ({cc.velocity.magnitude.ToString("0.00", culture)} m/s), au sol {cc.isGrounded}");
                if (cam) s.AppendLine($"Caméra {V(cam.transform.position)}, regard {V(cam.transform.forward)}, inclinaison {Mathf.DeltaAngle(0f, cam.transform.eulerAngles.x).ToString("0", culture)}°");
                s.AppendLine($"Déplacement bloqué {joueur.DeplacementBloque}, regard bloqué {joueur.RegardBloque}");

                var mains = joueur.GetComponent<Mains>();
                if (mains)
                {
                    s.AppendLine();
                    s.AppendLine("== Mains ==");
                    var enMain = mains.Inventaire ? mains.Inventaire.EnMain : null;
                    s.AppendLine($"Objet en main : {(enMain != null ? enMain.GetType().Name + " " + enMain.Type : "rien")}");
                    if (mains.Inventaire)
                        s.AppendLine("Inventaire : " + string.Join(", ", mains.Inventaire.Cases.Select((c, i) => $"{i + 1}={(c != null ? c.Type.ToString() : "-")}")));
                    void Si(string nom, Object o) { if (o) s.AppendLine($"{nom} : {o.name}"); }
                    Si("Brouette", mains.Brouette); Si("Bête menée", mains.BeteMenee); Si("Poule tenue", mains.PouleTenue); Si("Objet porté", mains.Porte);
                    Si("Pancarte", mains.Pancarte); Si("Véhicule", mains.Vehicule); Si("Monture", mains.Monture);
                    Si("Siège", mains.Siege); Si("Tuyau", mains.Tuyau);
                    s.AppendLine($"Mini-jeu en cours {mains.MiniJeuEnCours}, menu ouvert {mains.MenuOuvert}");
                    if (enMain is Component objet) Composants(s, "Objet en main", objet.gameObject);
                }

                if (cam && Physics.Raycast(cam.transform.position, cam.transform.forward, out var vise, 30f, ~0, QueryTriggerInteraction.Ignore))
                {
                    s.AppendLine();
                    s.AppendLine($"== Visé : {Chemin(vise.collider.transform)} à {vise.distance.ToString("0.00", culture)} m ==");
                    var racine = vise.collider.attachedRigidbody ? vise.collider.attachedRigidbody.gameObject : vise.collider.gameObject;
                    Composants(s, "Visé", racine);
                    // ce que [E] ferait sur lui (2026-11-26 : « l'interaction avec un PNJ n'affiche rien »)
                    var interactif = vise.collider.GetComponentInParent<IInteractif>();
                    var mainsJoueur = joueur ? joueur.GetComponent<Mains>() : null;
                    if (interactif != null && mainsJoueur)
                    {
                        string texte = interactif.Decrire(mainsJoueur, out bool possible);
                        s.AppendLine($"[E] : {interactif.GetType().Name} « {texte} » {(possible ? "possible" : "PAS possible")}");
                    }
                    else s.AppendLine("[E] : rien d'interactif");
                    var dialogue = vise.collider.GetComponentInParent<DialoguePnj>();
                    if (dialogue) s.AppendLine($"Dialogue : nœud « {dialogue.Noeud} », projet {(dialogue.Projet ? dialogue.Projet.name : "AUCUN")}, peut parler {dialogue.PeutParler}, assez près {dialogue.Proche(mainsJoueur)}");
                }
            }

            var cheval = Cheval.Tous.FirstOrDefault(c => c && c.EnSelle);
            if (!cheval && joueur)
                cheval = Cheval.Tous.Where(c => c && Vector3.Distance(c.transform.position, joueur.transform.position) < DistanceChevaux)
                                    .OrderBy(c => Vector3.Distance(c.transform.position, joueur.transform.position)).FirstOrDefault();
            if (cheval)
            {
                s.AppendLine();
                s.AppendLine($"== Cheval {(cheval.EnSelle ? "monté" : "le plus proche")} : {cheval.name} ==");
                s.AppendLine($"Position {V(cheval.transform.position)}, cap {cheval.transform.eulerAngles.y.ToString("0", culture)}°");
                var corps = cheval.GetComponent<Rigidbody>();
                if (corps) s.AppendLine($"Vitesse {V(corps.linearVelocity)} ({corps.linearVelocity.magnitude.ToString("0.00", culture)} m/s)");
                s.AppendLine($"Rodéo : à débourrer {cheval.ADebourrer}, en cours {cheval.Rodeo.EnCours}, {cheval.Rodeo.Reussites} réussites, {cheval.Rodeo.Erreurs} erreurs ; {cheval.Rales} râles depuis le début");
                Composants(s, "Cheval", cheval.gameObject);
            }

            s.AppendLine();
            s.AppendLine("== Dernières lignes de la console ==");
            foreach (var m in messages) s.AppendLine(m);
            return s.ToString();
        }

        // Les réglages des scripts du jeu sur l'objet (ce que montre l'inspecteur), en JSON.
        static void Composants(StringBuilder s, string titre, GameObject objet)
        {
            foreach (var c in objet.GetComponents<MonoBehaviour>())
            {
                if (!c || c.GetType().Namespace != "Ranch") continue;
                string json;
                try { json = JsonUtility.ToJson(c, true); } catch { continue; }
                s.AppendLine($"-- {titre} / {c.GetType().Name} {(c.enabled ? "" : "(désactivé)")}");
                s.AppendLine(json);
            }
        }

        static string Chemin(Transform t)
        {
            var parts = new List<string>();
            for (; t; t = t.parent) parts.Add(t.name);
            parts.Reverse();
            return string.Join("/", parts);
        }
    }
}
#endif
