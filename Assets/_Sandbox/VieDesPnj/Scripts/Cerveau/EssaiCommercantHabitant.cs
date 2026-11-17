using System.Collections;
using UnityEngine;

namespace Ranch
{
    // L'ESSAI « le commerçant ferme et rentre dormir » (2026-11-17, Benjamin : « le commerçant et le promeneur ne doivent plus
    // disparaître »). Lancé par « TOUT LANCER : le commerçant ferme et rentre dormir » (fenêtre des outils, Tester ; fenêtre « Debug PNJ
    // et circulation ») : hors Play, le Play démarre et le jeu lance l'essai (CleUneFois) ; en Play, tout de suite. Rien n'est enregistré.
    //  - attend que la partie soit chargée (la sauvegarde règle l'heure une image après le chargement) ;
    //  - le commerçant devenu habitant (RoutineCommercant + CerveauPnj) ; l'heure mise 10 min avant sa fermeture (Temps.Restaurer : un
    //    réglage d'heure, pas une nuit) ; fatigué et rassasié pour l'essai (il ira se coucher après sa journée) ;
    //  - John amené devant le comptoir, face à lui ; la caméra du jeu le suit (CameraSuiviPnj) ;
    //  - l'étape en clair (ce qu'il fait, où, l'heure) dans la console à chaque changement et dans la fenêtre « Debug PNJ » ; une ligne
    //    chiffrée par seconde dans Logs/Tests/commercant_habitant.txt (distances à sa boutique et à son lit, vitesse, ce qui se voit de
    //    lui : s'il disparaît, c'est écrit en ERREUR).
    public class EssaiCommercantHabitant : MonoBehaviour
    {
        public const string CleUneFois = "Ranch.Pnj.EssaiCommercantHabitant";
        const float MinutesAvantFermeture = 10f;
        const string CheminJournal = "Logs/Tests/commercant_habitant.txt";

        public static EssaiCommercantHabitant EnCours { get; private set; }

#if UNITY_EDITOR
        // La demande ne vaut que DemandeValable secondes (2026-11-17, relecture : avant, une case vraie ; si le Play ne démarrait pas
        // — erreur de compilation, Play annulé —, elle restait posée et l'essai partait au Play suivant, même des jours après). Elle est
        // effacée au premier Play, quel qu'il soit.
        const double DemandeValable = 120.0;

        // Hors Play : l'essai démarrera avec le prochain Play (s'il vient dans les 2 minutes).
        public static void DemanderAuProchainPlay() =>
            UnityEditor.EditorPrefs.SetString(CleUneFois, System.DateTime.UtcNow.Ticks.ToString());

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void AuDemarrage()
        {
            if (!UnityEditor.EditorPrefs.HasKey(CleUneFois)) return;
            string demande = UnityEditor.EditorPrefs.GetString(CleUneFois, "");
            UnityEditor.EditorPrefs.DeleteKey(CleUneFois);
            if (!long.TryParse(demande, out long ticks)) return;   // (l'ancienne case vraie/faux : ignorée)
            double age = (System.DateTime.UtcNow - new System.DateTime(ticks, System.DateTimeKind.Utc)).TotalSeconds;
            if (age < 0.0 || age > DemandeValable)
            {
                Debug.Log($"Essai commerçant : demande d'il y a {age:0} s, trop ancienne (Play qui n'avait pas démarré) : ignorée.");
                return;
            }
            Lancer();
        }
#endif

        // Lance l'essai (en Play) ; relancer remplace l'essai en cours.
        public static void Lancer()
        {
            if (EnCours) Destroy(EnCours.gameObject);
            EnCours = new GameObject("Essai : le commerçant ferme et rentre dormir").AddComponent<EssaiCommercantHabitant>();
        }

        // ── ce que lit la fenêtre de debug ──
        public string Etape { get; private set; } = "prépare l'essai";
        public CerveauPnj Cerveau => cerveau;
        public string Detail { get; private set; } = "";
        public bool Disparu => disparu;
        public bool Reussi => reussi;

        CerveauPnj cerveau;
        RoutineCommercant routine;
        CorpsPnj corps;
        Temps temps;
        Transform lit, boutique;
        bool pret, disparu, reussi;
        float debut, prochaineLigne;
        Renderer[] rendus;
        Collider[] colliders;
#if UNITY_EDITOR
        System.IO.StreamWriter journal;
#endif

        IEnumerator Start()
        {
            Ouvrir();
            Dire("attend que la partie soit chargée (1,5 s)");
            yield return new WaitForSecondsRealtime(1.5f);

            foreach (var r in FindObjectsByType<RoutineCommercant>(FindObjectsSortMode.InstanceID))
                if (r.GetComponent<CerveauPnj>()) { routine = r; cerveau = r.GetComponent<CerveauPnj>(); break; }
            if (!cerveau)
            {
                Echec(FindAnyObjectByType<RoutineCommercant>()
                    ? "le commerçant n'a pas de cerveau : lancer d'abord, hors Play, « Commerçant et promeneur : en faire des habitants » (fenêtre des outils, PNJ), puis Ctrl+S"
                    : "pas de commerçant (RoutineCommercant) dans cette scène");
                yield break;
            }
            if (!cerveau.Travail || !cerveau.Maison)
            {
                Echec($"{cerveau.name} n'a pas {(!cerveau.Travail ? "de lieu de travail" : "de maison")} : relancer « Commerçant et promeneur : en faire des habitants »");
                yield break;
            }
            temps = FindAnyObjectByType<Temps>();
            if (!temps) { Echec("pas d'horloge (Temps) dans la scène"); yield break; }
            corps = cerveau.GetComponent<CorpsPnj>();
            rendus = cerveau.GetComponentsInChildren<Renderer>(true);
            colliders = cerveau.GetComponentsInChildren<Collider>(true);
            lit = cerveau.Maison.PlaceDe("Dormir");
            boutique = routine.PlaceComptoir;

            // l'heure : 10 min avant la fermeture de la porte (un réglage d'heure : il reste où il est, sa journée suit)
            float heure = Mathf.Max(0f, routine.HeureFermeture - MinutesAvantFermeture / 60f);
            temps.Restaurer(temps.Jour, heure);
            // fatigué et rassasié : après sa journée, il ira se coucher (et pas manger au diner ou flâner)
            cerveau.ImposerBesoins(85f, 10f, 85f);

            // John devant le comptoir, face au commerçant ; la caméra du jeu suit le commerçant
            var joueur = FindAnyObjectByType<Joueur>();
            if (joueur && boutique) AmenerJoueur(joueur, boutique.position + boutique.forward * 2.1f, boutique.position);
            CameraSuiviPnj.Suivre(cerveau.transform);

            float finTravail = cerveau.Travail.Actions.Count > 0 ? cerveau.Travail.Actions[0].FinCreneau(heure) % 24f : routine.HeureFin;
            Ecrire($"ESSAI LANCÉ : {cerveau.name}, heure mise à {Temps.FormatHeure(heure)} ; il doit fermer à {Temps.FormatHeure(routine.HeureFermeture)}, "
                   + $"finir sa journée à {Temps.FormatHeure(finTravail)}, rentrer à pied chez lui ({cerveau.Maison.name}, son lit à "
                   + $"{(lit && boutique ? Plat(lit.position - boutique.position).ToString("0") : "?")} m de son comptoir) et s'y coucher. Besoins posés : faim 85, repos 10, compagnie 85.");
            Debug.Log($"Essai commerçant : lancé ({Temps.FormatHeure(heure)}, fermeture à {Temps.FormatHeure(routine.HeureFermeture)}, fin de journée à "
                      + $"{Temps.FormatHeure(finTravail)}). John est devant le comptoir, la caméra suit {cerveau.name}. Journal : {CheminJournal}.", cerveau);
            debut = Time.time;
            pret = true;
        }

        void Update()
        {
            if (!pret) return;
            if (!cerveau) { Echec("le commerçant a été détruit"); pret = false; return; }
            float h = temps.Heure;

            // l'étape en clair : dans la boutique, ce que fait sa routine ; ailleurs, ce que fait son cerveau
            string etape = routine && routine.EnService ? $"au travail : {routine.Activite}" : cerveau.Activite;
            if (etape != Etape)
            {
                Etape = etape;
                Debug.Log($"Essai commerçant : {Temps.FormatHeure(h)} {cerveau.name} : {etape} ({cerveau.ActionEnCours} @ {cerveau.LieuEnCours}).", cerveau);
                Ecrire($"ÉTAPE : {etape}");
            }

            // ce qui se voit de lui (il ne doit JAMAIS disparaître)
            int vus = 0, touches = 0;
            foreach (var r in rendus) if (r && r.enabled && r.gameObject.activeInHierarchy) vus++;
            foreach (var c in colliders) if (c && c.enabled && c.gameObject.activeInHierarchy) touches++;
            if (vus == 0 && !disparu)
            {
                disparu = true;
                Debug.LogError($"Essai commerçant : {Temps.FormatHeure(h)} {cerveau.name} A DISPARU (aucun rendu visible) pendant « {etape} ».", cerveau);
                Ecrire("ERREUR : IL A DISPARU (aucun rendu visible)");
            }

            float aBoutique = boutique ? Plat(cerveau.transform.position - boutique.position) : -1f;
            float aLit = lit ? Plat(cerveau.transform.position - lit.position) : -1f;
            string fin = cerveau.FinAction >= 0f ? $" jusqu'à {Temps.FormatHeure(cerveau.FinAction % 24f)}" : "";
            Detail = $"{Temps.FormatHeure(h)} · {cerveau.ActionEnCours} @ {cerveau.LieuEnCours}{fin}\n"
                     + $"à {aBoutique:0} m de son comptoir, à {aLit:0} m de son lit · {(corps ? corps.Vitesse : 0f):0.0} m/s\n"
                     + $"visible : {vus}/{rendus.Length} rendus, {touches}/{colliders.Length} colliders{(disparu ? " · A DISPARU (voir le journal)" : "")}";

            if (!reussi && cerveau.ActionEnCours == "Dormir" && !cerveau.EnRoute)
            {
                reussi = true;
                string bilan = $"RÉUSSI : il dort chez lui à {aLit:0.0} m de son lit, {(disparu ? "MAIS IL A DISPARU en route (voir le journal)" : "jamais disparu")}.";
                Debug.Log($"Essai commerçant : {Temps.FormatHeure(h)} {bilan}", cerveau);
                Ecrire(bilan);
            }

            if (Time.time >= prochaineLigne)
            {
                prochaineLigne = Time.time + 1f;
                var p = cerveau.transform.position;
                Ecrire($"{cerveau.ActionEnCours} @ {cerveau.LieuEnCours}{fin} | {etape} | pos ({p.x:0.0}, {p.y:0.00}, {p.z:0.0}) | comptoir {aBoutique:0.0} m, lit {aLit:0.0} m"
                       + $" | {(corps ? corps.Vitesse : 0f):0.00} m/s | rendus {vus}/{rendus.Length}, colliders {touches}/{colliders.Length}"
                       + $" | faim {cerveau.Niveau(Besoin.Faim):0} repos {cerveau.Niveau(Besoin.Repos):0} comp {cerveau.Niveau(Besoin.Compagnie):0}");
            }
        }

        void Echec(string pourquoi)
        {
            Dire($"ESSAI IMPOSSIBLE : {pourquoi}");
            Debug.LogWarning($"Essai commerçant : essai impossible : {pourquoi}.");
        }

        void Dire(string etape)
        {
            Etape = etape;
            Ecrire($"ÉTAPE : {etape}");
        }

        // John posé là (au sol), face à « regarde ».
        static void AmenerJoueur(Joueur joueur, Vector3 ou, Vector3 regarde)
        {
            Vector3 ici = QuartierResidentiel.AuSol(ou, ou.y);
            var cc = joueur.GetComponent<CharacterController>();
            if (cc) cc.enabled = false;
            var face = Vector3.ProjectOnPlane(regarde - ici, Vector3.up);
            joueur.transform.SetPositionAndRotation(ici + Vector3.up * 0.05f, face.sqrMagnitude > 1e-4f ? Quaternion.LookRotation(face) : joueur.transform.rotation);
            if (cc) cc.enabled = true;
        }

        // ── le journal (éditeur seulement) ──
        void Ouvrir()
        {
#if UNITY_EDITOR
            try
            {
                System.IO.Directory.CreateDirectory("Logs/Tests");
                journal = new System.IO.StreamWriter(CheminJournal, false) { AutoFlush = true };
            }
            catch (System.Exception e) { Debug.LogWarning($"Essai commerçant : journal impossible ({e.Message})."); journal = null; }
#endif
        }

        void Ecrire(string ligne)
        {
#if UNITY_EDITOR
            journal?.WriteLine($"{Time.time - debut,7:0.0}s {(temps ? Temps.FormatHeure(temps.Heure) : "--:--")} {ligne}");
#endif
        }

        void OnDestroy()
        {
#if UNITY_EDITOR
            journal?.Dispose();
            journal = null;
#endif
            if (EnCours == this) EnCours = null;
        }

        static float Plat(Vector3 v) => Vector3.ProjectOnPlane(v, Vector3.up).magnitude;
    }
}
