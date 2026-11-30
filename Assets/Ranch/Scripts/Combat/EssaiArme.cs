using System.Collections;
using System.IO;
using UnityEngine;

namespace Ranch
{
    // L'ESSAI DE L'ARME DE POING (scène Essais/Arme, « TOUT LANCER : l'arme de poing », 2026-11-30 ; Docs/Armes.md) :
    //  - au lancement, le pistolet est donné au joueur dans la case 1, en main ;
    //  - l'état en direct dans l'onglet « Arme » de la fenêtre de debug [F8] : les balles, la visée, les tirs (touchés, à la tête, morts),
    //    la vie de chaque habitant ; des boutons (relever tout le monde, chargeur plein) ;
    //  - le journal Logs/Tests/arme.txt (éditeur) : chaque tir avec ce qu'il touche, la distance, la tête ou le corps, la vie avant et après,
    //    l'écart du tir ; sur les cibles, la distance du trou au centre (la précision).
    public class EssaiArme : MonoBehaviour
    {
        [Tooltip("Les cibles (panneaux) à 10, 20 et 40 m : leur centre est le point visé.")]
        [SerializeField] Transform[] cibles;

        float debut;
        string derniere = "l'essai commence";
        StreamWriter journal;
        Mains mains;
        int tirs, touches, tetes, morts;

        IEnumerator Start()
        {
            debut = Time.time;
            mains = FindAnyObjectByType<Mains>();
            Pistolet.Evenement += Noter;
            Pistolet.Impact += Touche;
#if UNITY_EDITOR
            try
            {
                Directory.CreateDirectory("Logs/Tests");
                journal = new StreamWriter("Logs/Tests/arme.txt", false) { AutoFlush = true };
                journal.WriteLine($"Arme de poing — {System.DateTime.Now:yyyy-MM-dd HH:mm:ss}");
            }
            catch (System.Exception e) { Debug.LogWarning($"Ranch : essai de l'arme : journal impossible ({e.Message})."); }
#endif
            yield return null;   // (l'inventaire se prépare d'abord)
            DonnerPistolet();
        }

        void OnDestroy()
        {
            Pistolet.Evenement -= Noter;
            Pistolet.Impact -= Touche;
            journal?.Dispose();
            journal = null;
        }

        // Le pistolet dans la case 1, en main (ce qui y était va dans une autre case).
        void DonnerPistolet()
        {
            if (!mains || !mains.Inventaire) { Noter("PAS DE JOUEUR : pas de pistolet donné"); return; }
            var inventaire = mains.Inventaire;
            for (int i = 0; i < inventaire.Cases.Count; i++)
                if (inventaire.Cases[i] is Pistolet) { if (inventaire.CaseEnMain != i) inventaire.Choisir(i); Noter($"le pistolet est déjà dans la case {i + 1}"); return; }
            var pistolet = inventaire.NouveauPistolet();
            if (!pistolet) { Noter("PAS DE PISTOLET : lance « Créer le prefab du pistolet »"); return; }
            var ancien = inventaire.Remplacer(0, pistolet);
            if (ancien != null && !inventaire.Ajouter(ancien, false)) ancien.Ranger();
            inventaire.Choisir(0);
            Noter($"pistolet donné (case 1, en main), {pistolet.Balles}/{pistolet.Chargeur} balles");
        }

        void Noter(string quoi)
        {
            derniere = quoi;
            if (quoi.StartsWith("tir (")) tirs++;
            if (quoi.Contains(" touché ")) touches++;
            if (quoi.Contains("À LA TÊTE")) tetes++;
            if (quoi.Contains(": MORT")) morts++;
            string ligne = $"[{Time.time - debut:0.0} s] {quoi}";
            Debug.Log($"Ranch : essai de l'arme : {ligne}");
            journal?.WriteLine(ligne);
        }

        // Une balle dans une cible : à combien du centre (cm) ?
        void Touche(Vector3 point, Transform touche)
        {
            if (cibles == null) return;
            foreach (var c in cibles)
            {
                if (!c || !(touche == c || touche.IsChildOf(c))) continue;
                float ecart = Vector3.ProjectOnPlane(point - c.position, c.forward).magnitude;
                float distance = mains ? Vector3.Distance(mains.CameraJoueur.position, c.position) : 0f;
                Noter($"   → {c.name} : à {ecart * 100f:0} cm du centre (tireur à {distance:0.0} m)");
                return;
            }
        }

        // ───── L'onglet « Arme » de la fenêtre de debug [F8] ─────
        static EssaiArme actuel;
        void OnEnable() => actuel = this;
        void OnDisable() { if (actuel == this) actuel = null; }

        public static void DessinerOnglet()
        {
            if (!actuel) { GUILayout.Label("Aucun essai de l'arme dans cette scène (« TOUT LANCER : l'arme de poing »)."); return; }
            actuel.Dessiner();
        }

        void Dessiner()
        {
            Pistolet arme = null;
            if (mains && mains.Inventaire) arme = mains.Inventaire.EnMain as Pistolet;
            GUILayout.Label(arme
                ? $"Pistolet en main : {arme.Balles}/{arme.Chargeur} balles{(arme.Recharge ? $"   ·   recharge {arme.PartRecharge * 100f:0} %" : "")}{(arme.Vise ? "   ·   VISE" : "")}"
                : "Pas de pistolet en main (sa touche de case le sort)");
            GUILayout.Label($"Tirs {tirs}   ·   PNJ touchés {touches}   ·   à la tête {tetes}   ·   morts {morts}");
            GUILayout.Label($"Dernier : {derniere}");
            GUILayout.Space(4f);
            foreach (var c in FindObjectsByType<CombattantPnj>(FindObjectsSortMode.None))
            {
                var vie = Vie.De(c);
                GUILayout.Label($"{c.name} : vie {(vie ? vie.Valeur : 0f):0}/{(vie ? vie.Maximum : 0f):0}{(vie && vie.Mort ? "   MORT" : vie && vie.EstKO ? "   K.O." : "")}");
            }
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Relever tout le monde"))
            {
                foreach (var c in FindObjectsByType<CombattantPnj>(FindObjectsSortMode.None)) c.Remettre();
                Noter("essai : tout le monde est relevé, vie pleine");
            }
            if (GUILayout.Button("Chargeur plein") && arme) { arme.RestaurerBalles(arme.Chargeur); Noter("essai : chargeur plein"); }
            if (GUILayout.Button("Redonner le pistolet")) DonnerPistolet();
            GUILayout.EndHorizontal();
        }
    }
}
