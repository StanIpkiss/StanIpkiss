using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Ranch
{
    // Les sauvegardes du tutoriel, pour déboguer : « reprendre là où j'en étais ». Une sauvegarde a un nom (donné par le
    // joueur) et retient LE MOMENT en cours (la cinématique, le coffre, la mangeoire…), l'argent, le jour et l'heure. La
    // charger recharge la scène, passe tous les moments d'avant comme [F9] (le monde est réglé d'office : objets en main,
    // Stanley, camionnette…) et recommence le moment sauvegardé depuis son début. La position exacte de John et ce qu'il
    // tenait ne sont pas gardées.
    //
    // [F10] ouvre le menu : « Sauvegarder » (on donne un nom) et « Charger une sauvegarde » (on choisit dans la liste).
    // Un fichier JSON par sauvegarde : Application.persistentDataPath/tutoriel/. Le composant se pose tout seul dans toute
    // scène qui a des moments de tutoriel (aucun réglage dans la scène).
    public class SauvegardeTutoriel : MonoBehaviour
    {
        [Serializable]
        class Sauve
        {
            public string nom;
            public string date;
            public string moment;
            public int indexMoment;
            public int argent;
            public int jour;
            public float heure;
            // Un point de reprise DANS le moment (vide : depuis son début), lu par le moment (Reprendre) : ex. « trajet Hill ».
            public string reprise;
        }

        // ───── Points de reprise de debug (2026-11-16, Benjamin : « mets un point de save en debug quand je monte avec les Hill ») ─────

        // Le point de reprise demandé au moment qui va commencer (consommé par Reprendre).
        static string repriseDemandee;

        // Le moment demande s'il doit reprendre à ce point (une seule fois).
        public static bool Reprendre(string cle)
        {
            if (string.IsNullOrEmpty(cle) || repriseDemandee != cle) return false;
            repriseDemandee = null;
            Debug.Log($"Ranch : tutoriel : reprise au point de debug « {cle} ».");
            return true;
        }

        public const string CleBoutonReprise = "Ranch.TutorielReprise";
        public const string PrefixeMoment = "moment:";
        static string FichierDebug(string reprise) => Path.Combine(Dossier, "debug_" + reprise.Replace(' ', '_') + ".json");

        // Écrit (et remplace) la sauvegarde de debug de ce point : elle apparaît dans la liste [F10] et sert au bouton « TOUT LANCER ».
        public static void PointDeDebug(MomentTutoriel moment, string reprise, string nom)
        {
            var moments = Moments();
            int index = moments.IndexOf(moment);
            if (index < 0) return;
            var temps = FindAnyObjectByType<Temps>();
            var sauve = new Sauve
            {
                nom = nom, date = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"), moment = moment.name, indexMoment = index,
                argent = Argent.Solde, jour = temps ? temps.Jour : 0, heure = temps ? temps.Heure : 0f, reprise = reprise,
            };
            try
            {
                Directory.CreateDirectory(Dossier);
                File.WriteAllText(FichierDebug(reprise), JsonUtility.ToJson(sauve, true));
                Debug.Log($"Ranch : tutoriel : point de debug « {nom} » sauvegardé (menu [F10], ou Tester › TOUT LANCER).");
            }
            catch (Exception erreur) { Debug.LogWarning($"Ranch : point de debug non sauvegardé : {erreur.Message}"); }
        }

        enum Ecran { Menu, Nommer, Liste }

        const Key ToucheMenu = Key.F10;

        // Le fichier à charger dès que la scène sera rechargée (survit au rechargement de la scène).
        static string chargementEnAttente;

        static string Dossier => Path.Combine(Application.persistentDataPath, "tutoriel");

        // Toute scène qui a des moments de tutoriel reçoit le composant : seulement dans la scène du tutoriel (celle qui a la cinématique
        // d'arrivée), pas dans la carte principale, qui n'a que la suite du tutoriel.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Abonner() => PoseAutomatique.Abonner<SauvegardeTutoriel>("SauvegardesTutoriel", scene => FindFirstObjectByType<CinematiqueArrivee>() != null);

        bool ouvert, avance;
        Ecran ecran;
        string nomSaisi = "", message = "";
        readonly List<(string chemin, Sauve sauve)> sauvegardes = new List<(string, Sauve)>();
        Vector2 defilement;

        IEnumerator Start()
        {
            repriseDemandee = null;
            Sauve sauve = null;
#if UNITY_EDITOR
            // Le bouton « TOUT LANCER : le tutoriel au départ avec les Hill » : son point de debug (le fichier s'il existe, sinon le début du
            // moment des Hill avec cette reprise).
            string bouton = UnityEditor.EditorPrefs.GetString(CleBoutonReprise, "");
            // « moment:<nom> » : commencer directement à ce moment (passés d'office ceux d'avant), sans point de reprise dedans.
            if (bouton.StartsWith(PrefixeMoment) && chargementEnAttente == null)
            {
                UnityEditor.EditorPrefs.DeleteKey(CleBoutonReprise);
                yield return null;
                string nom = bouton.Substring(PrefixeMoment.Length);
                var moments = Moments();
                int index = moments.FindIndex(m => m.name == nom);
                var reglages = ReglagesRanch.Charges;
                if (index >= 0) sauve = new Sauve { nom = nom, moment = nom, indexMoment = index, argent = reglages ? reglages.argentDepart : 0 };
                else Debug.LogWarning($"Ranch : tutoriel : pas de moment « {nom} » dans la chaîne (reconstruis le tutoriel) : il commence au début.");
            }
            else if (bouton.Length > 0 && chargementEnAttente == null)
            {
                UnityEditor.EditorPrefs.DeleteKey(CleBoutonReprise);
                sauve = File.Exists(FichierDebug(bouton)) ? Lire(FichierDebug(bouton)) : null;
                if (sauve == null)
                {
                    yield return null;
                    var moments = Moments();
                    int index = moments.FindIndex(m => m is EtapeHillALaFerme);
                    var reglages = ReglagesRanch.Charges;
                    if (index >= 0) sauve = new Sauve { nom = bouton, moment = moments[index].name, indexMoment = index, argent = reglages ? reglages.argentDepart : 0, reprise = bouton };
                }
            }
#endif
            if (sauve == null && chargementEnAttente != null)
            {
                sauve = Lire(chargementEnAttente);
                chargementEnAttente = null;
            }
            if (sauve == null) yield break;
            yield return Avancer(sauve);
        }

        // Le contenu d'un fichier de sauvegarde (null s'il est illisible).
        static Sauve Lire(string chemin)
        {
            try { return JsonUtility.FromJson<Sauve>(File.ReadAllText(chemin)); }
            catch (Exception erreur)
            {
                Debug.LogError($"Ranch : sauvegarde du tutoriel illisible ({chemin}) : {erreur.Message}");
                return null;
            }
        }

        // ───── Les moments, dans l'ordre ─────

        // La chaîne des moments : le premier n'a pas de précédent, chaque suivant a le précédent trouvé.
        static List<MomentTutoriel> Moments()
        {
            var tous = FindObjectsByType<MomentTutoriel>(FindObjectsSortMode.None);
            var liste = new List<MomentTutoriel>();
            // Le premier : sans précédent, et pas la première étape de la suite (carte principale).
            var courant = Array.Find(tous, m => m.Precedent == null && !(m is EtapeAvecStanley e && e.SeulementApresLeTutoriel));
            while (courant && liste.Count < tous.Length)
            {
                liste.Add(courant);
                var precedent = courant;
                courant = Array.Find(tous, m => m.Precedent == precedent);
            }
            return liste;
        }

        // Le moment en cours : le premier qui n'est pas fini (le nombre de moments si tout est fini).
        static int IndexEnCours(List<MomentTutoriel> moments)
        {
            for (int i = 0; i < moments.Count; i++)
                if (!moments[i].Terminee) return i;
            return moments.Count;
        }

        static string NomDuMoment(List<MomentTutoriel> moments, int index) => index < moments.Count ? moments[index].name : "fin";

        // ───── Charger : tout passer jusqu'au moment sauvegardé ─────

        IEnumerator Avancer(Sauve sauve)
        {
            avance = true;
            ActualiserDessin();
            // Tout le monde a fait son Start ; l'argent d'une partie précédente est remis au départ du tutoriel.
            yield return null;
            yield return null;
            var reglages = ReglagesRanch.Charges;
            if (reglages) Argent.Restaurer(reglages.argentDepart);

            var moments = Moments();
            // le moment visé reprendra à ce point (s'il y en a un)
            repriseDemandee = string.IsNullOrEmpty(sauve.reprise) ? null : sauve.reprise;
            // Le dernier moment (le générique) n'est jamais passé : on s'arrête avant lui.
            // Par son NOM d'abord (2026-11-17 : le tutoriel raccourci a changé la place des moments ; l'index d'une ancienne sauvegarde
            // tombait sur un autre moment), sinon par sa place.
            int parNom = string.IsNullOrEmpty(sauve.moment) ? -1 : moments.FindIndex(m => m.name == sauve.moment);
            int cible = Mathf.Clamp(parNom >= 0 ? parNom : sauve.indexMoment, 0, Mathf.Max(0, moments.Count - 1));
            for (int i = 0; i < cible; i++)
            {
                var moment = moments[i];
                float limite = Time.unscaledTime + 15f;
                yield return new WaitUntil(() => moment.EnCours || moment.Terminee || Time.unscaledTime > limite);
                if (!moment.Terminee) moment.PasserMaintenant();
                limite = Time.unscaledTime + 15f;
                yield return new WaitUntil(() => moment.Terminee || Time.unscaledTime > limite);
                if (!moment.Terminee) Debug.LogWarning($"Ranch : sauvegarde du tutoriel : « {moment.name} » n'a pas pu être passée.", moment);
            }
            // Le moment visé commence ; l'argent, le jour et l'heure sont ceux de la sauvegarde.
            yield return null;
            yield return null;
            Argent.Restaurer(sauve.argent);
            var temps = FindAnyObjectByType<Temps>();
            if (temps && sauve.jour > 0) temps.Restaurer(sauve.jour, sauve.heure);
            avance = false;
            ActualiserDessin();
            Debug.Log($"Ranch : sauvegarde du tutoriel « {sauve.nom} » chargée : moment « {sauve.moment} ».");
        }

        // ───── Sauvegarder ─────

        // « aEcraser » : le fichier d'une sauvegarde existante, remplacée par l'état actuel.
        void Sauvegarder(string nom, string aEcraser = null, string nomParDefaut = null)
        {
            var moments = Moments();
            int index = IndexEnCours(moments);
            var temps = FindAnyObjectByType<Temps>();
            var sauve = new Sauve
            {
                nom = string.IsNullOrWhiteSpace(nom) ? (nomParDefaut ?? NomDuMoment(moments, index)) : nom.Trim(),
                date = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
                moment = NomDuMoment(moments, index),
                indexMoment = index,
                argent = Argent.Solde,
                jour = temps ? temps.Jour : 0,
                heure = temps ? temps.Heure : 0f,
            };
            try
            {
                Directory.CreateDirectory(Dossier);
                string fichier = !string.IsNullOrEmpty(aEcraser) ? aEcraser : Path.Combine(Dossier, DateTime.Now.ToString("yyyyMMdd_HHmmss_fff") + ".json");
                File.WriteAllText(fichier, JsonUtility.ToJson(sauve, true));
                message = $"« {sauve.nom} » sauvegardée.";
            }
            catch (Exception erreur)
            {
                message = "Échec de la sauvegarde : " + erreur.Message;
                Debug.LogError("Ranch : " + message);
            }
        }

        void Lister()
        {
            sauvegardes.Clear();
            if (!Directory.Exists(Dossier)) return;
            foreach (var chemin in Directory.GetFiles(Dossier, "*.json"))
            {
                var sauve = Lire(chemin);
                if (sauve != null) sauvegardes.Add((chemin, sauve));
            }
            // Les plus récentes d'abord (le nom du fichier commence par la date).
            sauvegardes.Sort((a, b) => string.CompareOrdinal(b.chemin, a.chemin));
        }

        // ───── Charger : la scène est rechargée, la suite se passe dans Start ─────

        void Charger(string chemin)
        {
            chargementEnAttente = chemin;
            Fermer();
            string scene = SceneManager.GetActiveScene().path;
#if UNITY_EDITOR
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(scene, new LoadSceneParameters(LoadSceneMode.Single));
#else
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
#endif
        }

        // ───── Le menu ─────

        void Ouvrir()
        {
            ouvert = true;
            ActualiserDessin();
            momentsOuverture = null;
            ecran = Ecran.Menu;
            message = "";
            joueurFige.Figer(this);
        }

        void Fermer()
        {
            if (!ouvert) return;
            ouvert = false;
            ActualiserDessin();
            joueurFige.Rendre(this);
        }

        // Le joueur figé pendant que le menu est ouvert (rendu à la fermeture).
        readonly JoueurFigePourMenu joueurFige = new JoueurFigePourMenu();

        void OnDestroy()
        {
            if (ouvert) Pause.Liberer(this);
        }

        void Update()
        {
            var clavier = Keyboard.current;
            if (clavier == null || avance || !clavier[ToucheMenu].wasPressedThisFrame) return;
            if (ouvert) Fermer(); else Ouvrir();
        }

        // Le dessin (IMGUI) est porté par un petit composant, actif seulement quand le menu est ouvert ou l'écran noir affiché : un OnGUI
        // permanent est appelé plusieurs fois par image même quand il ne dessine rien.
        DessinIMGUI dessin;

        void Awake() => dessin = DessinIMGUI.Poser(gameObject, DessinerMenu);

        void ActualiserDessin() => dessin.enabled = ouvert || avance;

        void DessinerMenu()
        {
            // Un écran noir pendant que les moments d'avant sont passés.
            if (avance)
            {
                GUI.color = Color.black;
                GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
                GUI.color = Color.white;
                GUI.Label(new Rect(20f, 20f, 400f, 30f), Langue.T("Chargement de la sauvegarde…"));
                return;
            }
            if (!ouvert) return;
            GUI.matrix = Matrix4x4.Scale(Vector3.one * 1.5f);
            float largeur = Screen.width / 1.5f, hauteur = Screen.height / 1.5f;
            GUILayout.BeginArea(new Rect(largeur * 0.25f, hauteur * 0.15f, largeur * 0.5f, hauteur * 0.7f), GUI.skin.box);
            switch (ecran)
            {
                case Ecran.Menu: EcranMenu(); break;
                case Ecran.Nommer: EcranNommer(); break;
                case Ecran.Liste: EcranListe(); break;
            }
            GUILayout.EndArea();
        }

        // Les moments, cherchés à l'ouverture du menu seulement (OnGUI tourne plusieurs fois par image).
        List<MomentTutoriel> momentsOuverture;

        void EcranMenu()
        {
            var moments = momentsOuverture ??= Moments();
            GUILayout.Label(Langue.T("Tutoriel"));
            GUILayout.Label(Langue.T($"Moment en cours : {NomDuMoment(moments, IndexEnCours(moments))}"));
            ChoixLangue.Dessiner();
            GUILayout.Space(8f);
            if (GUILayout.Button(Langue.T("Sauvegarder"), GUILayout.Height(32f)))
            {
                nomSaisi = "";
                message = "";
                Lister();
                aEcraserTuto = null;
                ecran = Ecran.Nommer;
            }
            if (GUILayout.Button(Langue.T("Charger une sauvegarde"), GUILayout.Height(32f)))
            {
                Lister();
                message = "";
                defilement = Vector2.zero;
                ecran = Ecran.Liste;
            }
            GUILayout.Space(8f);
            if (message.Length > 0) GUILayout.Label(Langue.T(message));
            if (GUILayout.Button(Langue.T("Reprendre le jeu  [F10]"))) Fermer();
        }

        void EcranNommer()
        {
            GUILayout.Label(Langue.T("Nom de la sauvegarde (vide : le nom du moment)"));
            GUI.SetNextControlName("nom");
            nomSaisi = GUILayout.TextField(nomSaisi, 40);
            GUILayout.Space(8f);
            if (GUILayout.Button(Langue.T("Enregistrer comme nouvelle sauvegarde"), GUILayout.Height(32f)))
            {
                Sauvegarder(nomSaisi);
                ecran = Ecran.Menu;
            }
            // Écraser une sauvegarde existante : un second clic confirme.
            if (sauvegardes.Count > 0)
            {
                GUILayout.Space(8f);
                GUILayout.Label(Langue.T("Ou remplacer une sauvegarde :"));
                defilement = GUILayout.BeginScrollView(defilement, GUILayout.MaxHeight(160f));
                string choisie = null;
                foreach (var (chemin, sauve) in sauvegardes)
                {
                    string texte = aEcraserTuto == chemin ? $"Cliquer encore pour écraser « {sauve.nom} »" : $"{sauve.nom}   ({sauve.date}  ·  {sauve.moment})";
                    if (GUILayout.Button(Langue.T(texte), GUILayout.Height(30f))) choisie = chemin;
                }
                GUILayout.EndScrollView();
                if (choisie != null)
                {
                    if (aEcraserTuto != choisie) aEcraserTuto = choisie;
                    else
                    {
                        string ancienNom = null;
                        foreach (var (chemin, sauve) in sauvegardes) if (chemin == choisie) ancienNom = sauve.nom;
                        Sauvegarder(nomSaisi, choisie, ancienNom);
                        aEcraserTuto = null;
                        ecran = Ecran.Menu;
                    }
                }
            }
            if (GUILayout.Button(Langue.T("Retour"))) ecran = Ecran.Menu;
        }

        // La sauvegarde dont le bouton attend un second clic pour être écrasée.
        string aEcraserTuto;

        void EcranListe()
        {
            GUILayout.Label(Langue.T("Choisis une sauvegarde"));
            defilement = GUILayout.BeginScrollView(defilement);
            if (sauvegardes.Count == 0) GUILayout.Label(Langue.T("Aucune sauvegarde."));
            string aSupprimer = null, aCharger = null;
            foreach (var (chemin, sauve) in sauvegardes)
            {
                GUILayout.BeginHorizontal();
                GUILayout.Label($"{sauve.nom}\n{sauve.date}  ·  {sauve.moment}  ·  {sauve.argent} €");
                if (GUILayout.Button(Langue.T("Charger"), GUILayout.Width(80f), GUILayout.Height(36f))) aCharger = chemin;
                if (GUILayout.Button(Langue.T("Supprimer"), GUILayout.Width(80f), GUILayout.Height(36f))) aSupprimer = chemin;
                GUILayout.EndHorizontal();
            }
            GUILayout.EndScrollView();
            if (GUILayout.Button(Langue.T("Retour"))) ecran = Ecran.Menu;
            if (aSupprimer != null)
            {
                try { File.Delete(aSupprimer); } catch (Exception erreur) { message = erreur.Message; }
                Lister();
            }
            if (aCharger != null) Charger(aCharger);
        }
    }
}
