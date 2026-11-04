using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Ranch.Editeur
{
    // « Ranch > Débogage > Élevage » (Benjamin, 2026-10-30 : « un menu pour pouvoir tester la compétence que je veux ») : en Play, une fenêtre pour essayer une
    // compétence d'élevage tout de suite. On choisit le cheval (celui sélectionné dans la scène, sinon le plus proche d'un rond) et ses niveaux (Obéissance,
    // Saut, Mener), puis « Tester Mener » ou « Tester Obéissance » : le cheval est posé au milieu du rond, le licol lui est mis, la longe est clipsée et mise
    // dans la main du joueur (posé à côté de lui), son attente est annulée, et la séance démarre. Rien n'est sauvegardé (c'est le Play).
    public class DebogageElevage : EditorWindow
    {
        Cheval cheval;
        string message = "";

        [MenuItem("Ranch/Débogage/Élevage (tester une compétence)")]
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

            // Le rodéo : le monter (sans selle) lance le mini-jeu.
            cheval.ADebourrer = EditorGUILayout.Toggle("À débourrer (rodéo)", cheval.ADebourrer);

            // Ce qu'il a acquis (Benjamin, 2026-10-30 : « je veux choisir entre Mener, Obéissance, Saut ; je coche ce qu'il a acquis ») : coché = acquis (100 %),
            // décoché = rien (0 %). La case suit le niveau du moment (une séance peut le faire monter).
            EditorGUILayout.Space();
            EditorGUILayout.LabelField($"Acquis ({(edu.Eleve ? "élevé" : "pas élevé")})", EditorStyles.boldLabel);
            Acquis("Mener", CompetenceDeBase.Mener, edu);
            Acquis("Obéissance", CompetenceDeBase.Obeissance, edu);
            Acquis("Saut", CompetenceDeBase.Saut, edu);
            // L'amélioration du saut (onglet Amélioration) : 0 à 100 % (25 % par séance réussie).
            EditorGUI.BeginChangeCheck();
            float amelioration = EditorGUILayout.Slider($"Amélioration saut ({cheval.BarreA(edu.Niveau(Amelioration.Saut)):0.00} m / max {cheval.HauteurBarreMax:0.00})",
                edu.Niveau(Amelioration.Saut), 0f, 100f);
            if (EditorGUI.EndChangeCheck()) edu.PoserNiveau(Amelioration.Saut, amelioration);

            // L'éducation (Benjamin, 2026-11-04) : l'arrêt glissé, acquis d'une case, ou à un niveau choisi pour voir la glisse en cours d'apprentissage.
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Compétition", EditorStyles.boldLabel);
            float glisse = edu.Niveau(CompetenceCompetition.ArretGlisse);
            EditorGUI.BeginChangeCheck();
            bool glisseAcquise = EditorGUILayout.Toggle("Arrêt glissé acquis", edu.Acquise(CompetenceCompetition.ArretGlisse));
            if (EditorGUI.EndChangeCheck()) edu.PoserNiveau(CompetenceCompetition.ArretGlisse, glisseAcquise ? 100f : 0f);
            EditorGUI.BeginChangeCheck();
            glisse = EditorGUILayout.Slider("Niveau arrêt glissé", glisse, 0f, 100f);
            if (EditorGUI.EndChangeCheck()) edu.PoserNiveau(CompetenceCompetition.ArretGlisse, glisse);

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Tester", EditorStyles.boldLabel);
            var seance = SeanceElevage.Courante;
            if (seance)
            {
                EditorGUILayout.LabelField($"Séance en cours : {EducationCheval.Nom(seance.Competence)} sur {(seance.Cheval ? seance.Cheval.name : "?")} " +
                                           $"(manche {seance.Manche + 1}, {(seance.EnAttente ? "prête" : seance.EnRelance ? "à recommencer" : "en cours")})");
                if (GUILayout.Button("Arrêter la séance")) seance.Abandonner();
            }
            else
            {
                using (new EditorGUI.DisabledScope(!rond))
                {
                    if (GUILayout.Button("Tester Mener (travail en main)")) message = Tester(CompetenceDeBase.Mener);
                    if (GUILayout.Button("Tester Obéissance (accepter la selle)")) message = Tester(CompetenceDeBase.Obeissance);
                }
                if (!rond) EditorGUILayout.HelpBox("Pas de rond de débourrage dans cette scène.", MessageType.Warning);
                // La carrière : son composant (posé par la migration « séance de saut ») ; s'il manque, posé ici pour ce Play, sur l'objet qui porte les obstacles.
                var carriere = Carriere.Tous.FirstOrDefault();
                var obstacle = ObstacleSaut.Tous.OrderByDescending(o => o.HauteurBarre).FirstOrDefault();
                using (new EditorGUI.DisabledScope(!carriere && !obstacle))
                    for (int k = 0; k < 2; k++)
                        if (GUILayout.Button(k == 0 ? "Tester Saut (carrière)" : "Tester Amélioration saut (carrière)"))
                        {
                            if (!carriere && obstacle && obstacle.transform.parent) carriere = obstacle.transform.parent.gameObject.AddComponent<Carriere>();
                            message = carriere ? TesterSaut(carriere, k == 1) : "Pas de carrière.";
                        }
                if (!carriere && !obstacle) EditorGUILayout.HelpBox("Pas de carrière dans cette scène.", MessageType.Warning);
            }
            if (GUILayout.Button("Annuler les temps d'attente"))
            {
                foreach (CompetenceDeBase c in System.Enum.GetValues(typeof(CompetenceDeBase))) edu.AnnulerAttente(c);
                message = "Attentes annulées.";
            }
            if (!string.IsNullOrEmpty(message)) EditorGUILayout.HelpBox(message, MessageType.None);
        }

        // Le curseur montre le niveau du moment (une séance le fait monter) et ne l'écrit que si on le bouge : avant (2026-10-30), il réécrivait sa valeur à
        // chaque image et annulait le gain d'une séance pendant que la fenêtre était ouverte.
        // Une case : cochée si la compétence est acquise (100 %) ; la cocher l'acquiert, la décocher la remet à 0. Entre les deux, son % à côté.
        static void Acquis(string nom, CompetenceDeBase c, EducationCheval edu)
        {
            float niveau = edu.Niveau(c);
            EditorGUI.BeginChangeCheck();
            bool coche = EditorGUILayout.Toggle(niveau >= 100f || niveau <= 0f ? nom : $"{nom} ({niveau:0} %)", niveau >= 100f);
            if (EditorGUI.EndChangeCheck()) edu.PoserNiveau(c, coche ? 100f : 0f);
        }

        // Le Saut : le cheval sellé, posé dans la carrière à 15 m du vertical et tourné vers lui ; le joueur monte ; la séance est préparée et démarre dès qu'il est
        // en selle (SeanceSaut).
        string TesterSaut(Carriere carriere, bool amelioration)
        {
            var mains = FindAnyObjectByType<Mains>();
            if (!mains || !cheval) return "Il manque le joueur ou le cheval.";
            if (cheval.Sauvage) return "Ce cheval est sauvage : choisis-en un autre.";
            var obstacle = carriere.Obstacle;
            if (!obstacle) return "La carrière n'a pas d'obstacle.";
            if (cheval.EnSelle) cheval.Descendre();
            cheval.Education.AnnulerAttente(CompetenceDeBase.Saut);
            cheval.Education.AnnulerAttente(Amelioration.Saut);
            if (amelioration ? cheval.Education.Niveau(CompetenceDeBase.Saut) < 100f : !SeanceSaut.PrerequisSaut(cheval))
                return amelioration ? "Il faut d'abord le Saut acquis (coche-le)." : "Il faut d'abord Mener et Obéissance acquis (coche-les).";
            if (!cheval.EstSelle)
            {
                if (!(mains.Inventaire.Nouveau(TypeObjet.Selle) is Selle selle)) return "Pas de prefab de selle (Prefabs/Objets/Selle).";
                cheval.PoserSelle(selle);
            }
            // En face de la barre, de l'autre côté de la carrière par rapport au centre.
            Vector3 pied = obstacle.PiedDeLaBarre;
            Vector3 versCentre = carriere.Centre - pied;
            versCentre.y = 0f;
            Vector3 sens = Vector3.Project(versCentre, carriere.transform.right).normalized;
            if (sens == Vector3.zero) sens = -carriere.transform.right;
            var corps = cheval.GetComponent<CharacterController>();
            if (corps) corps.enabled = false;
            Vector3 depart = pied + sens * 15f;
            cheval.transform.SetPositionAndRotation(new Vector3(depart.x, cheval.transform.position.y, depart.z), Quaternion.LookRotation(-sens));
            if (corps) corps.enabled = true;
            var joueur = mains.Joueur;
            var ctrl = joueur.GetComponent<CharacterController>();
            if (ctrl) ctrl.enabled = false;
            joueur.transform.position = cheval.transform.position + cheval.transform.right * 1.2f + Vector3.up * 0.1f;
            if (ctrl) ctrl.enabled = true;
            SeanceSaut s = amelioration ? SeanceAmeliorationSaut.Preparer(cheval, mains) : SeanceSaut.Preparer(cheval, mains);
            if (!s) return "La séance n'a pas été préparée (au max, il se repose, ou une séance est déjà là).";
            cheval.Interagir(mains);
            return $"Saut : {cheval.name} sellé, monté, face au vertical ; la séance démarre en selle.";
        }

        // Tout prêt dans le rond, puis la séance de cette compétence.
        string Tester(CompetenceDeBase c)
        {
            var rond = RondDebourrage.Tous.FirstOrDefault();
            var mains = FindAnyObjectByType<Mains>();
            if (!rond || !mains || !cheval) return "Il manque le rond, le joueur ou le cheval.";
            if (cheval.Sauvage) return "Ce cheval est sauvage : choisis-en un autre.";
            if (cheval.EnSelle) return "Quelqu'un est sur ce cheval.";
            if (cheval.EstSelle) cheval.EnleverSelle();
            cheval.Education.AnnulerAttente(c);

            // Le cheval au milieu du rond, le joueur à côté de sa tête.
            var corps = cheval.GetComponent<CharacterController>();
            if (corps) corps.enabled = false;
            Vector3 centre = rond.Centre;
            cheval.transform.SetPositionAndRotation(new Vector3(centre.x, cheval.transform.position.y, centre.z), Quaternion.LookRotation(Vector3.forward));
            if (corps) corps.enabled = true;
            var joueur = mains.Joueur;
            var ctrl = joueur.GetComponent<CharacterController>();
            if (ctrl) ctrl.enabled = false;
            Vector3 place = cheval.transform.position + cheval.transform.right * 1.3f + cheval.transform.forward * 0.6f;
            place.y = joueur.transform.position.y + (cheval.transform.position.y - joueur.transform.position.y);
            joueur.transform.SetPositionAndRotation(place + Vector3.up * 0.05f, Quaternion.LookRotation(-cheval.transform.right));
            if (ctrl) ctrl.enabled = true;

            // Le licol, puis la longe en main (une longe déjà sur lui : reprise ou gardée).
            var equipement = cheval.GetComponent<EquipementCheval>() ?? cheval.gameObject.AddComponent<EquipementCheval>();
            if (!(equipement.Attache("Attache_Licol_G") || equipement.Attache("Attache_Licol_D")))
            {
                if (!(mains.Inventaire.Nouveau(TypeObjet.Licol) is Licol licol) || !licol.PieceSurLeCheval) return "Pas de prefab de licol (Prefabs/Objets/Licol).";
                equipement.Equiper(licol.PieceSurLeCheval);
                Object.Destroy(licol.gameObject);
            }
            var anneau = equipement.Attache("Attache_Licol_G") ?? equipement.Attache("Attache_Licol_D");
            if (!anneau) return "Le licol n'a pas d'anneau pour la longe.";
            if (cheval.Longe && cheval.Longe.Lachee) cheval.Longe.Reprendre(mains);
            if (!cheval.Longe)
            {
                if (!(mains.Inventaire.Nouveau(TypeObjet.Longe) is Longe longe)) return "Pas de prefab de longe (Prefabs/Objets/Longe).";
                if (!mains.Inventaire.Prendre(longe)) { Object.Destroy(longe.gameObject); return "Inventaire plein : libère une case."; }
                longe.Attacher(cheval, anneau, mains);
            }

            // La séance (le banc la lance de la même façon : il faut le mener dans le rond, c'est fait).
            var s = c == CompetenceDeBase.Obeissance ? (SeanceElevage)SeanceSelle.Lancer(cheval, mains) : SeanceMener.Lancer(cheval, mains);
            return s ? $"{EducationCheval.Nom(c)} : séance lancée sur {cheval.name}." : $"La séance n'a pas démarré ({(c == CompetenceDeBase.Obeissance ? SeanceSelle.Refus(cheval, mains) : SeanceMener.Refus(cheval, mains))}).";
        }
    }
}
