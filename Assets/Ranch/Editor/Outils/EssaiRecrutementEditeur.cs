using UnityEditor;
using UnityEngine;

namespace Ranch.Editeur
{
    // L'inspecteur du panneau « Essai du recrutement » (EssaiRecrutement), en Play : l'état de chaque employé en clair (embauché, loyauté,
    // verrou, ce qu'il fait ou pourquoi il ne travaille pas, payé du jour) et des boutons (payer, prime, loyauté −10 / +10, embaucher), puis
    // passer au jour suivant, changer l'heure, donner de l'argent. Le journal : Logs/Tests/recrutement.txt.
    [CustomEditor(typeof(EssaiRecrutement))]
    public class EssaiRecrutementEditeur : UnityEditor.Editor
    {
        public override bool RequiresConstantRepaint() => Application.isPlaying;

        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            if (!Application.isPlaying)
            {
                EditorGUILayout.HelpBox("En Play : l'état de chaque employé et les boutons de l'essai.", MessageType.Info);
                return;
            }
            var essai = (EssaiRecrutement)target;
            var r = ReglagesRanch.Charges;
            var temps = Object.FindAnyObjectByType<Temps>();
            EditorGUILayout.Space();
            EditorGUILayout.LabelField(temps ? $"Jour {temps.Jour} ({Temps.NomDuJour(temps.Jour)}), {Temps.FormatHeure(temps.Heure)}" : "Pas d'horloge",
                EditorStyles.boldLabel);
            EditorGUILayout.LabelField($"Argent : {Argent.Solde} $");
            if (r)
                EditorGUILayout.LabelField($"Seuils : verrou {r.seuilVerrouLoyaute:0} · râle si ≤ {r.seuilRaleLoyaute:0} · démission possible si ≤ {r.seuilDemissionPossible:0} · prime tous les {r.joursEntrePrimes} j");
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Passer au jour suivant")) essai.PasserAuJourSuivant();
            if (GUILayout.Button("8 h")) essai.Heure(8f);
            if (GUILayout.Button("+500 $")) essai.DonnerArgent(500);
            EditorGUILayout.EndHorizontal();
            if (GUILayout.Button("Sauver les employés, relancer la scène et les reprendre", GUILayout.Height(26))) essai.SauverEtRelancer();

            foreach (var e in Employe.Tous)
            {
                if (!e) continue;
                EditorGUILayout.Space();
                EditorGUILayout.BeginVertical(EditorStyles.helpBox);
                EditorGUILayout.LabelField(e.Nom, EditorStyles.boldLabel);
                if (!e.Recrute)
                {
                    EditorGUILayout.LabelField($"Pas embauché (trait Loyauté {CaracterePnj.De(e.transform).loyaute})");
                    if (GUILayout.Button("Embaucher (sans le dialogue)")) e.Embaucher();
                    EditorGUILayout.EndVertical();
                    continue;
                }
                var rect = GUILayoutUtility.GetRect(18f, 18f, GUILayout.ExpandWidth(true));
                EditorGUI.ProgressBar(rect, e.Loyaute / 100f, $"Loyauté {e.Loyaute:0}{(e.LoyauteVerrouillee ? " (verrouillée)" : "")}{(e.Rale ? " — RÂLE AUJOURD'HUI" : "")}");
                EditorGUILayout.LabelField($"Payé aujourd'hui : {(e.PayeAujourdhui ? "oui" : "NON")} · tâches : {e.Taches.Count}/{e.TachesMax}");
                EditorGUILayout.LabelField(e.Empechement != null ? $"Ne travaille pas : {e.Empechement}" : $"Fait : {e.Activite}", EditorStyles.wordWrappedLabel);
                EditorGUILayout.BeginHorizontal();
                if (GUILayout.Button($"Payer ({e.Salaire} $)")) e.Payer();
                GUI.enabled = e.PeutRecevoirPrime;
                if (GUILayout.Button(e.PeutRecevoirPrime ? $"Prime ({(r ? r.primeEmploye : 0)} $)" : $"Prime (jour {e.JourProchainePrime})")) e.DonnerPrime();
                GUI.enabled = true;
                if (GUILayout.Button("Loyauté −10")) e.ChangerLoyaute(-10f, "essai −10");
                if (GUILayout.Button("Loyauté +10")) e.ChangerLoyaute(10f, "essai +10");
                EditorGUILayout.EndHorizontal();
                EditorGUILayout.EndVertical();
            }
        }
    }
}
