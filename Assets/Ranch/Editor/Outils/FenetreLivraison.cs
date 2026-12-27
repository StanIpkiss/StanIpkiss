using UnityEditor;
using UnityEngine;

namespace Ranch.Editeur
{
    // LA LIVRAISON À PROTÉGER, EN DIRECT (2026-12-27) : ce que font les Hill, les dégâts de la remorque, les boutons pour voir un moment précis, et les réglages.
    // Pour Benjamin et Claude, jamais pour le joueur.
    public class FenetreLivraison : EditorWindow
    {
        Vector2 defil;
        Editor editeur;

        [OutilRanch("Ranch/Essais/La livraison à protéger, en direct")]
        public static void Ouvrir() => GetWindow<FenetreLivraison>("Livraison à protéger");

        void OnInspectorUpdate() { if (Application.isPlaying) Repaint(); }
        void OnDisable() { if (editeur) DestroyImmediate(editeur); }

        void OnGUI()
        {
            defil = EditorGUILayout.BeginScrollView(defil);
            var l = Application.isPlaying ? LivraisonProtegee.Actuelle : null;
            EditorGUILayout.Space(4f);
            if (!l)
            {
                if (GUILayout.Button("TOUT LANCER : SANS ARME", GUILayout.Height(40f))) EditorApplication.delayCall += ConstructeurScene.ToutLancerLivraisonSansRien;
                if (GUILayout.Button("TOUT LANCER : AVEC UNE ARME", GUILayout.Height(40f))) EditorApplication.delayCall += ConstructeurScene.ToutLancerLivraisonArme;
                if (GUILayout.Button("TOUT LANCER : AVEC UNE ARME ET UN HOMME DE MAIN", GUILayout.Height(40f))) EditorApplication.delayCall += ConstructeurScene.ToutLancerLivraisonHomme;
                if (GUILayout.Button("TOUT LANCER : AVEC UNE ARME ET UNE VOITURE D'ESCORTE", GUILayout.Height(40f))) EditorApplication.delayCall += ConstructeurScene.ToutLancerLivraisonEscorte;
                EditorGUILayout.LabelField("Tu es au volant, 4 bêtes dans la remorque : amène-les à l'abattoir. Avec une arme : descends ([E]), elle est déjà dans ta main ; clic droit viser, clic gauche tirer, [R] recharger.", EditorStyles.wordWrappedMiniLabel);
            }
            else EnDirect(l);

            EditorGUILayout.Space(10f);
            EditorGUILayout.LabelField("LES RÉGLAGES (gardés, même changés en Play)", EditorStyles.boldLabel);
            var reglages = l ? l.Reglages : AssetDatabase.LoadAssetAtPath<ReglagesLivraison>("Assets/Ranch/ReglagesLivraison.asset");
            if (reglages)
            {
                Editor.CreateCachedEditor(reglages, null, ref editeur);
                editeur.OnInspectorGUI();
            }
            else EditorGUILayout.LabelField("Ils apparaissent après le premier « TOUT LANCER ».", EditorStyles.wordWrappedMiniLabel);
            EditorGUILayout.EndScrollView();
        }

        static void EnDirect(LivraisonProtegee l)
        {
            // (Benjamin : « j'aimerais pouvoir tester avec une arme et sans arme ») en premier ; en vert : ce que tu joues là
            EditorGUILayout.LabelField(l.NombreEscorte > 0 ? $"TU JOUES AVEC UNE ARME ET UNE ESCORTE ({l.NombreEscorte} voiture{(l.NombreEscorte > 1 ? "s" : "")})" : l.AvecHomme ? "TU JOUES AVEC UNE ARME ET UN HOMME DE MAIN" : l.AvecArme ? "TU JOUES AVEC UNE ARME" : "TU JOUES SANS ARME", EditorStyles.boldLabel);
            using (new EditorGUILayout.HorizontalScope())
            {
                Choix(l, "RECOMMENCER SANS ARME", false, false, 0);
                Choix(l, "RECOMMENCER AVEC UNE ARME", true, false, 0);
            }
            Choix(l, "RECOMMENCER AVEC UNE ARME ET UN HOMME DE MAIN", true, true, 0);
            using (new EditorGUILayout.HorizontalScope())
            {
                Choix(l, "ESCORTE : UNE VOITURE", true, false, 1);
                Choix(l, "ESCORTE : DEUX VOITURES", true, false, 2);
            }
            EditorGUILayout.Space(6f);
            EditorGUILayout.HelpBox(l.Etat, MessageType.None);
            foreach (var g in l.Groupes) if (g) EditorGUILayout.LabelField($"{g.name} : {g.Etat}", EditorStyles.wordWrappedLabel);
            var d = l.Degats;
            if (d)
            {
                EditorGUILayout.Space(4f);
                EditorGUI.ProgressBar(GUILayoutUtility.GetRect(10f, 20f), d.Etat / 100f, $"Remorque à {d.Etat:0} %");
            }
            Plan(l);
            if (l.DernierResultat.Length > 0) EditorGUILayout.LabelField("La dernière : " + l.DernierResultat, EditorStyles.wordWrappedLabel);

            if (l.AvecHomme)
            {
                var vie = l.Allie ? Vie.De(l.Allie) : null;
                EditorGUILayout.LabelField(!vie ? "Ton homme de main : absent" : l.Allie.AuSol ? "Ton homme de main : mort" : $"Ton homme de main : vie {vie.Valeur:0} sur {vie.Maximum:0}", EditorStyles.boldLabel);
                using (new EditorGUI.DisabledScope(!l.Prete || !vie || l.Allie.AuSol))
                using (new EditorGUILayout.HorizontalScope())
                {
                    if (GUILayout.Button("MON HOMME PREND UNE BALLE", GUILayout.Height(36f))) l.EssaiHommeTouche(l.Reglages.degatsDeLeursBalles);
                    if (GUILayout.Button("MON HOMME EST GRAVEMENT BLESSÉ", GUILayout.Height(36f))) l.EssaiHommeTouche(Mathf.Max(1f, vie.Valeur - 25f));
                    if (GUILayout.Button("MON HOMME MEURT", GUILayout.Height(36f))) l.EssaiHommeTouche(1000f);
                }
            }
            using (new EditorGUI.DisabledScope(!l.Prete))
            {
                if (GUILayout.Button("LES HILL ARRIVENT DERRIÈRE MOI (coups, barrage, portière)", GUILayout.Height(30f))) l.EssaiHillArrivent();
                if (GUILayout.Button("DEUX HILL SUR LA ROUTE DEVANT MOI (les renverser, pousser leur pick-up)", GUILayout.Height(30f))) l.EssaiHillDevant();
                if (GUILayout.Button("ME METTRE K.O. (la poubelle, le message)", GUILayout.Height(30f))) l.EssaiKO();
                if (GUILayout.Button("ALLER JUSTE AVANT L'ABATTOIR", GUILayout.Height(30f))) l.EssaiAbattoir();
            }
        }

        static void Choix(LivraisonProtegee l, string nom, bool arme, bool homme, int escorte)
        {
            var avant = GUI.backgroundColor;
            if (l.AvecArme == arme && l.AvecHomme == homme && l.NombreEscorte == escorte) GUI.backgroundColor = new Color(0.55f, 0.85f, 0.55f);
            if (GUILayout.Button(nom, GUILayout.Height(40f))) { ConstructeurScene.Choisir(arme, homme, escorte); l.Recommencer(); }
            GUI.backgroundColor = avant;
        }

        // Le plan vu d'en haut : les routes, le ranch (vert), l'abattoir (jaune), les Hill (rouge : en chasse), John (bleu), ses hommes (bleu foncé) ; en gris, où les Hill étaient la
        // fois d'avant. Pour juger où ils se postent.
        static void Plan(LivraisonProtegee l)
        {
            if (!l.Carte || !l.Joueur) return;
            Vector3 min = l.Carte.Ranch, max = min;
            foreach (var (a, b) in l.Carte.Troncons()) { min = Vector3.Min(min, Vector3.Min(a, b)); max = Vector3.Max(max, Vector3.Max(a, b)); }
            float large = Mathf.Max(1f, max.x - min.x), haut = Mathf.Max(1f, max.z - min.z);
            var place = GUILayoutUtility.GetRect(10f, 210f);
            EditorGUI.DrawRect(place, new Color(0.17f, 0.22f, 0.15f));
            float echelle = Mathf.Min((place.width - 24f) / large, (place.height - 24f) / haut);
            Vector3 Ici(Vector3 p) => new Vector3(place.center.x + (p.x - (min.x + max.x) / 2f) * echelle, place.center.y - (p.z - (min.z + max.z) / 2f) * echelle);
            void Point(Vector3 p, Color c, float t) { var q = Ici(p); EditorGUI.DrawRect(new Rect(q.x - t / 2f, q.y - t / 2f, t, t), c); }
            Handles.color = new Color(0.62f, 0.62f, 0.6f);
            foreach (var (a, b) in l.Carte.Troncons()) Handles.DrawAAPolyLine(5f, Ici(a), Ici(b));
            Point(l.Carte.Ranch, new Color(0.3f, 0.85f, 0.35f), 12f);
            Point(l.Carte.Abattoir, new Color(1f, 0.82f, 0.2f), 12f);
            foreach (var p in l.Carte.PlacesDAvant()) Point(p, new Color(0.45f, 0.47f, 0.45f), 10f);
            foreach (var g in l.Groupes) if (g) Point(g.PickUp.transform.position, g.EnChasse ? new Color(1f, 0.15f, 0.1f) : new Color(0.95f, 0.5f, 0.35f), 11f);
            foreach (var e in l.Escorte) if (e) Point(e.PickUp.transform.position, new Color(0.15f, 0.4f, 0.8f), 11f);
            Point(l.Joueur.transform.position, new Color(0.35f, 0.7f, 1f), 9f);
        }
    }
}
