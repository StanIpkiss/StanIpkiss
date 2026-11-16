using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Ranch.Editeur
{
    // « Ranch > Débogage > Élevage » : en Play, une fenêtre pour essayer le débourrage et les compétences sur un cheval (celui qu'on monte, sinon celui sélectionné
    // dans la scène, sinon le plus proche d'un rond). Rien n'est sauvegardé (c'est le Play).
    public class DebogageElevage : EditorWindow
    {
        Cheval cheval;

        [OutilRanch("Ranch/Débogage/Élevage (tester une compétence)")]
        static void Ouvrir() => GetWindow<DebogageElevage>("Élevage (débogage)");

        void OnSelectionChange()
        {
            var choisi = Selection.activeGameObject ? Selection.activeGameObject.GetComponentInParent<Cheval>() : null;
            if (choisi) { cheval = choisi; Repaint(); }
        }

        void Update()
        {
            if (Application.isPlaying) Repaint();
        }

        void OnGUI()
        {
            if (!Application.isPlaying)
            {
                EditorGUILayout.HelpBox("Lance le Play : la fenêtre sert en jeu.", MessageType.Info);
                return;
            }
            var rond = RondDebourrage.Tous.FirstOrDefault();
            // Le cheval qu'on monte passe d'abord : c'est lui qu'on est en train d'essayer.
            var monte = Cheval.Tous.FirstOrDefault(c => c.EnSelle);
            if (monte) cheval = monte;
            if (!cheval && rond)
                cheval = Cheval.Tous.Where(c => !c.Sauvage && !c.EnSelle).OrderBy(c => Vector3.Distance(c.transform.position, rond.Centre)).FirstOrDefault();
            var nouveau = (Cheval)EditorGUILayout.ObjectField("Cheval", cheval, typeof(Cheval), true);
            if (nouveau != cheval) cheval = nouveau;
            if (!cheval) { EditorGUILayout.HelpBox("Sélectionne un cheval (pas sauvage) dans la scène.", MessageType.Warning); return; }
            var edu = cheval.Education;

            // L'approche (Benjamin, 2026-11-04) : n'importe quel cheval devient sauvage, et sa zone se voit au sol.
            var bete = cheval.GetComponent<BeteSauvage>();
            if (bete)
            {
                EditorGUI.BeginChangeCheck();
                bool sauvage = EditorGUILayout.Toggle("Sauvage (approche)", bete.Sauvage);
                if (EditorGUI.EndChangeCheck()) bete.PoserSauvage(sauvage);
                bete.Approche.zoneVisible = EditorGUILayout.Toggle("Voir sa zone", bete.Approche.zoneVisible);
                if (bete.Sauvage)
                    EditorGUILayout.LabelField($"Calme : {bete.Approche.Calme * 100f:0} % (il faut {bete.Approche.DureeCalme:0} s de caresse) ; {(bete.Approche.Confiant ? "confiant" : "méfiant")}");
            }

            // Le lavage : son niveau de saleté, pour l'essayer (0 : propre, 100 : couvert).
            if (cheval.Salissure)
            {
                EditorGUI.BeginChangeCheck();
                float salete = EditorGUILayout.Slider("Niveau de saleté", cheval.Salissure.Salete * 100f, 0f, 100f);
                if (EditorGUI.EndChangeCheck()) cheval.Salissure.Salir(salete / 100f);
            }

            // Le rodéo : le monter (sans selle) lance le mini-jeu.
            cheval.ADebourrer = EditorGUILayout.Toggle("À débourrer (rodéo)", cheval.ADebourrer);

            // L'éducation (Benjamin, 2026-11-04) : l'arrêt glissé, acquis d'une case, ou à un niveau choisi pour voir la glisse en cours d'apprentissage.
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Compétition", EditorStyles.boldLabel);
            EditorGUI.BeginChangeCheck();
            float saut = EditorGUILayout.Slider("Niveau de saut", edu.Niveau(CompetenceCompetition.Saut), 0f, 100f);
            if (EditorGUI.EndChangeCheck()) edu.PoserNiveau(CompetenceCompetition.Saut, saut);
            float glisse = edu.Niveau(CompetenceCompetition.ArretGlisse);
            EditorGUI.BeginChangeCheck();
            bool glisseAcquise = EditorGUILayout.Toggle("Arrêt glissé acquis", edu.Acquise(CompetenceCompetition.ArretGlisse));
            if (EditorGUI.EndChangeCheck()) edu.PoserNiveau(CompetenceCompetition.ArretGlisse, glisseAcquise ? 100f : 0f);
            EditorGUI.BeginChangeCheck();
            glisse = EditorGUILayout.Slider("Niveau arrêt glissé", glisse, 0f, 100f);
            if (EditorGUI.EndChangeCheck()) edu.PoserNiveau(CompetenceCompetition.ArretGlisse, glisse);
            if (GUILayout.Button("Tester l'arrêt glissé (monté, au début de la piste)")) TesterArretGlisse();
            if (GUILayout.Button("Tester le saut (monté, face à l'obstacle)")) TesterSaut();
            EditorGUI.BeginChangeCheck();
            float sprint = EditorGUILayout.Slider("Niveau de sprint", edu.Niveau(CompetenceCompetition.Sprint), 0f, 100f);
            if (EditorGUI.EndChangeCheck()) edu.PoserNiveau(CompetenceCompetition.Sprint, sprint);
            if (GUILayout.Button("Tester le sprint (monté, sur la ligne)")) TesterSprint();

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Particulier", EditorStyles.boldLabel);
            EditorGUI.BeginChangeCheck();
            float desensibilisation = EditorGUILayout.Slider("Niveau de désensibilisation", edu.NiveauDesensibilisation, 0f, 100f);
            if (EditorGUI.EndChangeCheck()) edu.PoserDesensibilisation(desensibilisation);
            if (GUILayout.Button("Tester la désensibilisation (monté, dans la carrière)")) TesterDesensibilisation();
            EditorGUI.BeginChangeCheck();
            float corde = EditorGUILayout.Slider("Niveau de Tenir la corde", edu.NiveauCorde, 0f, 100f);
            if (EditorGUI.EndChangeCheck()) edu.PoserCorde(corde);
            if (GUILayout.Button("Tester Tenir la corde (monté, à côté des zones)")) TesterCorde();
            EditorGUI.BeginChangeCheck();
            float troupeau = EditorGUILayout.Slider("Niveau de Diriger le troupeau", edu.NiveauTroupeau, 0f, 100f);
            if (EditorGUI.EndChangeCheck()) edu.PoserTroupeau(troupeau);
            if (GUILayout.Button("Tester Diriger le troupeau (monté, derrière les ballons)")) TesterTroupeau();
        }

        // Diriger le troupeau : le cheval reposé, derrière les ballons et tourné vers l'enclos, le joueur dessus, la séance relancée à neuf.
        void TesterTroupeau()
        {
            var mains = FindAnyObjectByType<Mains>();
            var carriere = Carriere.Tous.FirstOrDefault();
            if (!mains || !cheval || !carriere)
            {
                Debug.LogWarning("Ranch : tester Diriger le troupeau : il manque le joueur, le cheval ou une carrière.");
                return;
            }
            Preparer();
            if (cheval.Education.EnSeance) cheval.Education.AnnulerSeance();
            PlacerEtMonter(mains, carriere.transform.TransformPoint(DepartTroupeau), carriere.transform.forward);
            if (!cheval.Education.DemarrerTroupeau(out string refus)) Debug.LogWarning("Ranch : tester Diriger le troupeau : " + refus);
        }

        // Dans la carrière, derrière les ballons.
        static readonly Vector3 DepartTroupeau = new Vector3(0f, 0f, -8.8f);

        // Tenir la corde : le cheval reposé, à côté des zones peintes et tourné vers celle de la séance, le joueur dessus, la séance relancée à neuf.
        void TesterCorde()
        {
            var mains = FindAnyObjectByType<Mains>();
            var carriere = Carriere.Tous.FirstOrDefault();
            if (!mains || !cheval || !carriere)
            {
                Debug.LogWarning("Ranch : tester Tenir la corde : il manque le joueur, le cheval ou une carrière.");
                return;
            }
            Preparer();
            if (cheval.Education.EnSeance) cheval.Education.AnnulerSeance();
            if (!cheval.Education.DemarrerCorde(mains, out string refus))
            {
                Debug.LogWarning("Ranch : tester Tenir la corde : " + refus);
                return;
            }
            // Hors des zones : c'est au joueur d'aller dans la bonne. Elle n'est connue qu'une fois la séance lancée (elle dépend du niveau).
            Vector3 depart = carriere.transform.TransformPoint(DepartCorde);
            Vector3 versZone = cheval.SeanceCorde.ZoneActuelle - depart;
            PlacerEtMonter(mains, depart, Vector3.ProjectOnPlane(versZone, Vector3.up).normalized);
        }

        // Sur le côté de la carrière, en dehors des zones peintes.
        static readonly Vector3 DepartCorde = new Vector3(6f, 0f, -8f);

        // Prêt à essayer : ni sauvage, ni à débourrer, reposé, endurance pleine.
        void Preparer()
        {
            var bete = cheval.GetComponent<BeteSauvage>();
            if (bete && bete.Sauvage) bete.PoserSauvage(false);
            cheval.ADebourrer = false;
            cheval.Education.Reposer();
            if (cheval.Stats) cheval.Stats.Remplir();
        }

        // Le cheval à cet endroit, tourné dans ce sens, arrêté, le joueur dessus.
        void PlacerEtMonter(Mains mains, Vector3 depart, Vector3 sens)
        {
            var regard = Quaternion.LookRotation(sens);
            var corps = cheval.GetComponent<CharacterController>();
            if (corps) corps.enabled = false;
            cheval.transform.SetPositionAndRotation(new Vector3(depart.x, cheval.transform.position.y, depart.z), regard);
            if (corps) corps.enabled = true;
            cheval.Immobiliser();
            var joueur = mains.Joueur;
            if (cheval.EnSelle) joueur.transform.rotation = regard;
            else
            {
                var controleur = joueur.GetComponent<CharacterController>();
                if (controleur) controleur.enabled = false;
                joueur.transform.position = cheval.transform.position + cheval.transform.right * 1.2f + Vector3.up * 0.1f;
                if (controleur) controleur.enabled = true;
                cheval.Interagir(mains);
            }
        }

        // L'arrêt glissé : le cheval reposé, au début de la piste et tourné le long d'elle, le joueur dessus, la séance lancée.
        void TesterArretGlisse()
        {
            var mains = FindAnyObjectByType<Mains>();
            var piste = ExerciceArretGlisse.Toutes.FirstOrDefault();
            if (!mains || !cheval || !piste)
            {
                Debug.LogWarning("Ranch : tester l'arrêt glissé : il manque le joueur, le cheval ou la piste.");
                return;
            }
            Preparer();
            PlacerEtMonter(mains, piste.transform.position, piste.transform.forward);
            if (cheval.Education.EnSeancePour(CompetenceCompetition.ArretGlisse)) return;
            if (cheval.Education.EnSeance) cheval.Education.AnnulerSeance();
            if (!cheval.Education.DemarrerSeance(CompetenceCompetition.ArretGlisse, out string refus)) Debug.LogWarning("Ranch : tester l'arrêt glissé : " + refus);
        }

        // La désensibilisation : le cheval reposé, dans la carrière et tourné vers le premier objet, le joueur dessus, la séance relancée à neuf.
        void TesterDesensibilisation()
        {
            var mains = FindAnyObjectByType<Mains>();
            var carriere = Carriere.Tous.FirstOrDefault();
            if (!mains || !cheval || !carriere)
            {
                Debug.LogWarning("Ranch : tester la désensibilisation : il manque le joueur, le cheval ou une carrière.");
                return;
            }
            Preparer();
            if (cheval.Education.EnSeance) cheval.Education.AnnulerSeance();
            Vector3 depart = carriere.transform.TransformPoint(DepartDesensibilisation);
            Vector3 versObjet = carriere.transform.TransformPoint(cheval.Desensibilisation.places[0]) - depart;
            PlacerEtMonter(mains, depart, Vector3.ProjectOnPlane(versObjet, Vector3.up).normalized);
            if (!cheval.Education.DemarrerDesensibilisation(out string refus)) Debug.LogWarning("Ranch : tester la désensibilisation : " + refus);
        }

        // Dans la carrière, loin du premier objet (en local), au bord de sa zone.
        static readonly Vector3 DepartDesensibilisation = new Vector3(3f, 0f, -8f);

        // Le saut : le cheval reposé, posé à 15 m de l'obstacle et tourné vers lui, le joueur dessus, la séance lancée (ou continuée). Se reclique pour revenir au départ.
        void TesterSaut()
        {
            var mains = FindAnyObjectByType<Mains>();
            ObstacleSaut obstacle = null;
            foreach (var o in ObstacleSaut.Tous)
                if (o && (!obstacle || o.HauteurBarre > obstacle.HauteurBarre)) obstacle = o;
            if (!mains || !cheval || !obstacle)
            {
                Debug.LogWarning("Ranch : tester le saut : il manque le joueur, le cheval ou un obstacle.");
                return;
            }
            Preparer();

            // En face de la barre, du côté du centre de la carrière.
            Vector3 pied = obstacle.PiedDeLaBarre;
            var carriere = Carriere.Tous.FirstOrDefault();
            Vector3 sens = carriere ? Vector3.Project(carriere.Centre - pied, carriere.transform.right).normalized : obstacle.transform.right;
            if (sens == Vector3.zero) sens = carriere ? -carriere.transform.right : obstacle.transform.right;
            PlacerEtMonter(mains, pied + sens * 15f, -sens);
            if (!cheval.Education.EnSeancePour(CompetenceCompetition.Saut))
            {
                if (cheval.Education.EnSeance) cheval.Education.AnnulerSeance();
                if (!cheval.Education.DemarrerSeance(CompetenceCompetition.Saut, out string refus)) Debug.LogWarning("Ranch : tester le saut : " + refus);
            }
        }

        // Le sprint : le cheval reposé, le joueur dessus, la séance lancée, sur la ligne de départ.
        void TesterSprint()
        {
            var mains = FindAnyObjectByType<Mains>();
            if (!mains || !cheval || Carriere.Tous.Count == 0)
            {
                Debug.LogWarning("Ranch : tester le sprint : il manque le joueur, le cheval ou une carrière.");
                return;
            }
            Preparer();
            if (cheval.Education.EnSeance) cheval.Education.AnnulerSeance();
            if (!cheval.Education.DemarrerSeance(CompetenceCompetition.Sprint, out string refus))
            {
                Debug.LogWarning("Ranch : tester le sprint : " + refus);
                return;
            }
            PlacerEtMonter(mains, cheval.Sprint.Depart, Carriere.Tous[0].transform.right);
        }
    }
}
