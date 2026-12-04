using UnityEditor;
using UnityEngine;

namespace Ranch.Editeur
{
    // (2026-12-04, Benjamin : « tu peux l'ajouter dans mon PC ? ») Une grange compacte dans le stock du PC de ton terrain, comme si tu
    // l'avais achetée chez Reed (ZoneRanch.RecevoirGrange) : au PC, onglet Stock, catégorie Bâtiments, tu la poses. Sauvée à [F5] comme
    // une grange achetée. Lance le Play s'il ne tourne pas (la grange arrive 2 s après, une fois la partie relue : sinon le chargement
    // effacerait le stock) ; crée la grange compacte si elle n'existe pas encore.
    [InitializeOnLoad]
    static class DonnerGrangeAuPC
    {
        const string CleEnAttente = "Ranch.DonnerGrangeAuPC.EnAttente";
        const float AttenteApresPlay = 2f;
        static double donnerA = -1;

        static DonnerGrangeAuPC()
        {
            EditorApplication.playModeStateChanged += etat =>
            {
                if (etat == PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(CleEnAttente, false))
                {
                    SessionState.SetBool(CleEnAttente, false);
                    donnerA = EditorApplication.timeSinceStartup + AttenteApresPlay;
                    EditorApplication.update += Attendre;
                }
            };
        }

        [OutilRanch("Ranch/Ferme/Mettre une grange compacte dans mon PC (Play)")]
        public static void Lancer()
        {
            if (!Application.isPlaying)
            {
                var reglages = AssetDatabase.LoadAssetAtPath<ReglagesRanch>("Assets/Ranch/ReglagesRanch.asset");
                var modele = reglages ? reglages.modeleGrange : null;
                if (!modele || modele.transform.root.name != "GrangeCompacte") ConstructeurScene.CreerGrangeCompacte();
                SessionState.SetBool(CleEnAttente, true);
                Debug.Log("[Grange] Play lancé : la grange compacte arrive dans le stock de ton PC dans 2 s.");
                EditorApplication.isPlaying = true;
                return;
            }
            Donner();
        }

        static void Attendre()
        {
            if (!Application.isPlaying) { EditorApplication.update -= Attendre; return; }
            if (EditorApplication.timeSinceStartup < donnerA) return;
            EditorApplication.update -= Attendre;
            Donner();
        }

        static void Donner()
        {
            var zone = ZoneRanch.DuJoueur();
            if (!zone)
            {
                Debug.LogWarning("[Grange] Pas de terrain du joueur avec un PC dans cette scène : rien donné (ouvre la carte principale).");
                return;
            }
            zone.RecevoirGrange();
            var r = ReglagesRanch.Charges;
            string modele = r && r.modeleGrange ? r.modeleGrange.transform.root.name : "aucun modèle !";
            Debug.Log($"[Grange] une grange ajoutée au stock de « {zone.Nom} » ({zone.GrangesEnAttente} en attente ; modèle : {modele}). " +
                      "Au PC : onglet Stock, catégorie Bâtiments.");
        }
    }
}
