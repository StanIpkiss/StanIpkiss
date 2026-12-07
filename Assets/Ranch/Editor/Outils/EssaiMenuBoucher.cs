using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace Ranch.Editeur
{
    // « Ranch > Essais > Menu du boucher (3 bêtes d'essai) » (2026-11-10, Benjamin : « pour le test de l'UI on peut pas simuler ? »).
    // En Play, dans une scène qui a un boucher : trois bêtes posées devant lui, réglées d'après SES paliers (ReglagesRanch.paliersBoucher) :
    //  1. une vache qui atteint le plus haut palier (Excellent),  2. un taureau qui atteint le premier (Supérieur),  3. une vache refusée ;
    // puis son menu s'ouvre sur elles (‹ 1/3 ›). Les bêtes qui restent sont retirées à la fermeture du menu ; « Vendre » vend pour de
    // vrai (l'argent monte). Rien n'est touché hors Play.
    public static class EssaiMenuBoucher
    {
        internal const string PrefabVache = "Assets/Ranch/Prefabs/Animaux/Vache.prefab", PrefabTaureau = "Assets/Ranch/Prefabs/Animaux/Taureau.prefab";

        [OutilRanch("Ranch/Essais/Menu du boucher (3 bêtes d'essai)")]
        static void Lancer()
        {
            if (!EditorApplication.isPlaying) { Debug.LogError("Essai du boucher : lancer le Play d'abord."); return; }
            var boucher = Object.FindAnyObjectByType<Boucher>();
            var mains = Object.FindAnyObjectByType<Mains>();
            if (!boucher || !mains) { Debug.LogError("Essai du boucher : pas de boucher (ou pas de joueur) dans la scène."); return; }
            var paliers = boucher.LesPaliers;
            if (paliers.Length == 0) { Debug.LogError("Essai du boucher : il n'a aucun palier (ReglagesRanch > paliersBoucher)."); return; }
            var vache = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabVache);
            var taureau = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabTaureau);
            if (!vache || !taureau) { Debug.LogError($"Essai du boucher : {PrefabVache} ou {PrefabTaureau} introuvable."); return; }

            var haut = paliers[paliers.Length - 1];
            var bas = paliers[0];
            var r = boucher.Reglages;
            float qualiteExcellente = r ? r.qualiteElevageExcellent + 4f : 95f, qualiteBonne = r ? (r.qualiteElevageBon + r.qualiteElevageExcellent) / 2f : 80f;
            var reglages = new (GameObject prefab, float sante, float poids, float mois, float qualite)[]
            {
                (vache, Mathf.Min(100f, haut.santeMin + 5f), haut.poidsMin + 30f, (haut.ageMois.x + haut.ageMois.y) / 2f, qualiteExcellente),
                (taureau, Mathf.Min(100f, bas.santeMin + 4f), bas.poidsMin + 20f, (bas.ageMois.x + bas.ageMois.y) / 2f, qualiteBonne),
                (vache, Mathf.Max(0f, bas.santeMin - 25f), bas.poidsMin - 120f, Mathf.Max(1f, bas.ageMois.x - 8f), r ? r.qualiteElevageMoyen - 10f : 40f),
            };

            // devant lui, côte à côte
            var t = boucher.transform;
            var betes = new List<Bovin>();
            for (int i = 0; i < reglages.Length; i++)
            {
                Vector3 place = t.position + t.forward * 4f + t.right * (i - 1) * 3f;
                var go = Object.Instantiate(reglages[i].prefab, place, Quaternion.LookRotation(-t.right));
                go.name = $"Bête d'essai {i + 1}";
                var b = go.GetComponent<Bovin>();
                if (b) betes.Add(b);
            }
            // une image plus tard (après leur Start, qui pose leurs valeurs de départ) : leurs chiffres, puis le menu
            int attente = 2;
            void Suite()
            {
                if (--attente > 0) return;
                EditorApplication.update -= Suite;
                if (!boucher || !mains) return;
                for (int i = 0; i < betes.Count; i++)
                {
                    var b = betes[i];
                    if (!b) continue;
                    var (_, sante, poids, mois, qualite) = reglages[i];
                    Poser(b, typeof(Bovin), "sante", sante);
                    Poser(b, typeof(Bovin), "poids", poids);
                    Poser(b, typeof(Bovin), "ageMinutes", mois * (r ? r.secondesParMois : 60f) / 60f);
                    // la qualité d'élevage : la moyenne des jauges sur sa vie (Animal.Qualite) = celle voulue, rien mangé
                    // (une longue vie déjà suivie : la qualité ne glisse pas pendant l'essai)
                    Poser(b, typeof(Animal), "cumulJauges", qualite * 100000f);
                    Poser(b, typeof(Animal), "minutesSuivies", 100000f);
                    Poser(b, typeof(Animal), "cumulNoteNourriture", 0f);
                    Poser(b, typeof(Animal), "unitesMangees", 0f);
                }
                MenuBoucher.OuvrirEssai(boucher, mains, betes);
                Debug.Log("Essai du boucher : 3 bêtes d'essai (Excellent, Supérieur, refusée) ; elles partent à la fermeture du menu.");
            }
            EditorApplication.update += Suite;
        }

        // « Ranch > Essais > Deux bêtes à vendre près du joueur » (2026-11-10, Benjamin : « deux bêtes pour que je les mette dans l'enclos ») :
        // en Play, devant le joueur, une vache qui atteint le plus haut palier du boucher et un taureau qui atteint le premier. La vache
        // est laissée sur place (comme lâchée hors d'un pâturage : elle ne part pas vers un pâturage de la carte) ; le taureau est au licol
        // du joueur. Il n'y a plus qu'à les mener dans l'enclos de vente et à parler au boucher.
        [OutilRanch("Ranch/Essais/Deux bêtes à vendre près du joueur")]
        static void DeuxBetes()
        {
            if (!EditorApplication.isPlaying) { Debug.LogError("Bêtes d'essai : lancer le Play d'abord."); return; }
            var mains = Object.FindAnyObjectByType<Mains>();
            var boucher = Object.FindAnyObjectByType<Boucher>();
            var vache = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabVache);
            var taureau = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabTaureau);
            if (!mains || !vache || !taureau) { Debug.LogError("Bêtes d'essai : pas de joueur, ou prefabs Vache / Taureau introuvables."); return; }
            if (mains.BeteMenee) { Debug.LogError("Bêtes d'essai : lâche d'abord la bête que tu tiens au licol."); return; }

            // leurs chiffres : d'après les paliers du boucher s'il y en a un, sinon des bêtes en pleine forme
            var paliers = boucher ? boucher.LesPaliers : new Boucher.Palier[0];
            var r = boucher ? boucher.Reglages : null;
            float qualiteExcellente = r ? r.qualiteElevageExcellent + 4f : 95f, qualiteBonne = r ? (r.qualiteElevageBon + r.qualiteElevageExcellent) / 2f : 80f;
            (float sante, float poids, float mois, float qualite) Reglage(Boucher.Palier p, float qualite) =>
                p != null ? (Mathf.Min(100f, p.santeMin + 5f), p.poidsMin + 30f, (p.ageMois.x + p.ageMois.y) / 2f, qualite) : (95f, 580f, 21f, qualite);
            var reglageVache = Reglage(paliers.Length > 0 ? paliers[paliers.Length - 1] : null, qualiteExcellente);
            var reglageTaureau = Reglage(paliers.Length > 0 ? paliers[0] : null, qualiteBonne);

            var joueur = mains.transform;
            var corpsJoueur = Object.FindAnyObjectByType<Joueur>();
            Vector3 pied = corpsJoueur ? corpsJoueur.transform.position : joueur.position;
            Vector3 avant = Vector3.ProjectOnPlane(joueur.forward, Vector3.up).normalized;
            if (avant.sqrMagnitude < 0.01f) avant = Vector3.forward;
            if (!PlaceLibre(pied, avant, null, out Vector3 placeVache) || !PlaceLibre(pied, avant, placeVache, out Vector3 placeTaureau))
            {
                Debug.LogError("Bêtes d'essai : pas de place dégagée à l'air libre autour de toi (12 m) : sors dans la rue et relance.");
                return;
            }
            var laissee = Object.Instantiate(vache, placeVache, Quaternion.LookRotation(-avant)).GetComponent<Bovin>();
            laissee.PreparerAchat(Bovin.Sexe.Vache, false, mains);   // au licol un instant : on la laisse ici juste après son Start
            laissee.name = "Vache à vendre (essai)";

            int attente = 2;
            Bovin menee = null;
            void Suite()
            {
                if (--attente > 0) return;
                if (!laissee || !mains) { EditorApplication.update -= Suite; return; }
                if (!menee)
                {
                    Regler(laissee, reglageVache, r);
                    laissee.Lacher();                 // hors d'un pâturage : « laissée ici »
                    menee = Object.Instantiate(taureau, placeTaureau, Quaternion.LookRotation(-avant)).GetComponent<Bovin>();
                    menee.PreparerAchat(Bovin.Sexe.Taureau, false, mains);   // au licol du joueur
                    menee.name = "Taureau à vendre (essai)";
                    attente = 2;
                    return;
                }
                EditorApplication.update -= Suite;
                Regler(menee, reglageTaureau, r);
                Debug.Log($"Bêtes d'essai : {laissee.Nom} (vache, laissée devant toi) et {menee.Nom} (taureau, à ton licol). Mène-les dans l'enclos de vente.");
            }
            EditorApplication.update += Suite;
        }

        // Un endroit pour une bête près du joueur (de 4 à 12 m, d'abord devant lui) : À L'AIR LIBRE (rien au-dessus : ni toit, ni étage ; le
        // premier sol touché depuis le ciel est à hauteur de ses pieds), dégagé (une boîte de vache ne touche rien), visible depuis lui (pas
        // derrière un mur), et à 4 m au moins de l'autre bête.
        static bool PlaceLibre(Vector3 pied, Vector3 avant, Vector3? autre, out Vector3 place)
        {
            var demiTaille = new Vector3(0.6f, 0.75f, 1.3f);
            foreach (float distance in new[] { 4f, 6f, 8f, 10f, 12f })
                for (int i = 0; i < 16; i++)
                {
                    // devant d'abord, puis de plus en plus sur les côtés, puis derrière
                    float angle = (i % 2 == 0 ? 1f : -1f) * ((i + 1) / 2) * 22.5f;
                    Vector3 dir = Quaternion.Euler(0f, angle, 0f) * avant;
                    Vector3 p = pied + dir * distance;
                    if (!Physics.Raycast(new Vector3(p.x, pied.y + 40f, p.z), Vector3.down, out RaycastHit sol, 80f, ~0, QueryTriggerInteraction.Ignore)) continue;
                    if (Mathf.Abs(sol.point.y - pied.y) > 1.5f) continue;            // un toit, un étage, un trou
                    p = sol.point;
                    if (autre.HasValue && (p - autre.Value).sqrMagnitude < 16f) continue;
                    var rotation = Quaternion.LookRotation(-avant);
                    if (Physics.CheckBox(p + Vector3.up * (demiTaille.y + 0.15f), demiTaille, rotation, ~0, QueryTriggerInteraction.Ignore)) continue;
                    Vector3 oeil = pied + Vector3.up * 1.2f, cible = p + Vector3.up * 1.2f;
                    if (Physics.Linecast(oeil, cible, out RaycastHit mur, ~0, QueryTriggerInteraction.Ignore) && !mur.collider.GetComponentInParent<Joueur>()) continue;
                    place = p + Vector3.up * 0.05f;
                    return true;
                }
            place = default;
            return false;
        }

        internal static void Regler(Bovin b, (float sante, float poids, float mois, float qualite) v, ReglagesRanch r)
        {
            Poser(b, typeof(Bovin), "sante", v.sante);
            Poser(b, typeof(Bovin), "poids", v.poids);
            Poser(b, typeof(Bovin), "ageMinutes", v.mois * (r ? r.secondesParMois : 60f) / 60f);
            Poser(b, typeof(Animal), "cumulJauges", v.qualite * 100000f);
            Poser(b, typeof(Animal), "minutesSuivies", 100000f);
            Poser(b, typeof(Animal), "cumulNoteNourriture", 0f);
            Poser(b, typeof(Animal), "unitesMangees", 0f);
        }

        static void Poser(object cible, System.Type type, string champ, float valeur)
        {
            var f = type.GetField(champ, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            if (f != null) f.SetValue(cible, valeur);
            else Debug.LogWarning($"Essai du boucher : champ « {champ} » introuvable sur {type.Name}.");
        }
    }
}
