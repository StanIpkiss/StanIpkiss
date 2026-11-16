using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // L'ESSAI « un PNJ prend sa voiture » (2026-11-16, Benjamin : « fais un test avec un PNJ qui monte dans le pick-up, s'arrête sur un
    // parking, va dans une boutique ; un bouton de debug pour que je voie » ; l'ancien essai, qui roulait de place en place au hasard,
    // « tournait en rond » : retiré). Éditeur seulement :
    //  - un pick-up 4x4 (le prefab du jeu) garé sur la place de parking la plus proche du joueur ;
    //  - un PNJ (PnjModulaire, tenue au hasard) sur le trottoir à côté, avec ConducteurPnj : il va à la portière, monte, conduit jusqu'à la
    //    place libre la plus proche d'une boutique éloignée (le GENERAL STORE de préférence), se gare, descend, entre dans la boutique ;
    //  - chaque étape est écrite dans la console (« Circulation (PNJ en voiture) : … ») et se lit dans la fenêtre du réseau routier.
    // Lancé par le bouton de « Ranch > PNJ > Circulation : voir le réseau routier », par « Ranch > Circulation : PNJ en voiture (en Play) »,
    // ou à chaque Play si « Ranch > Circulation : essai PNJ en voiture à chaque Play » est coché. Rien n'est enregistré dans la scène.
    public static class EssaiConduite
    {
        public const string CleAuto = "Ranch.Circulation.EssaiAChaquePlay";
        // « Tout lancer » hors Play : le bouton lance le Play, et le jeu lance l'essai une fois au démarrage
        public const string CleUneFois = "Ranch.Circulation.EssaiUneFois";
        // lequel lancer au démarrage : « voiture » (un PNJ prend sa voiture), « circulation », « carrefour »
        public const string CleMode = "Ranch.Circulation.EssaiMode";
        const string CheminPickUp = "Assets/Ranch/Prefabs/Vehicules/PickUp4x4.prefab";
        const string CheminPnj = "Assets/_Sandbox/VieDesPnj/Prefabs/PnjModulaire.prefab";
        const string BoutiquePreferee = "GENERAL STORE";

#if UNITY_EDITOR
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void AuDemarrage()
        {
            bool uneFois = UnityEditor.EditorPrefs.GetBool(CleUneFois, false);
            UnityEditor.EditorPrefs.SetBool(CleUneFois, false);
            string mode = UnityEditor.EditorPrefs.GetString(CleMode, "voiture");
            UnityEditor.EditorPrefs.SetString(CleMode, "voiture");
            if (uneFois && mode == "circulation") { LancerCirculation(8); return; }
            if (uneFois && mode == "carrefour") { LancerCarrefour(); return; }
            if (uneFois && mode == "habitant") { LancerHabitant(); return; }
            if (!uneFois && !UnityEditor.EditorPrefs.GetBool(CleAuto, false)) return;
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            if (scene != "CartePrincipale") { Debug.Log($"Circulation (essai) : coché, mais la scène est « {scene} » (seulement CartePrincipale)."); return; }
            Lancer();
        }

        public static ConducteurPnj Lancer()
        {
            var reseau = ReseauRoutier.Charge;
            if (!reseau || reseau.places.Count == 0) { Echec("pas de réseau routier (« Ranch > PNJ > Circulation : générer le réseau routier »)"); return null; }
            var prefabVoiture = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(CheminPickUp);
            var prefabPnj = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(CheminPnj);
            if (!prefabVoiture || !prefabPnj) { Echec($"prefab introuvable ({(prefabVoiture ? CheminPnj : CheminPickUp)})"); return null; }
            // un seul essai à la fois : l'ancien pick-up et l'ancien PNJ s'en vont
            Nettoyer();
            var joueur = Object.FindAnyObjectByType<Joueur>();
            Vector3 depuis = joueur ? joueur.transform.position : Vector3.zero;

            // la place de départ : la place (rue ou parking) la plus proche du joueur
            ReseauRoutier.Place depart = null;
            float meilleur = float.MaxValue;
            foreach (var p in reseau.places)
            {
                if (p.genre == ReseauRoutier.GenrePlace.Allee) continue;
                float d = Plat(p.position - depuis);
                if (d < meilleur) { meilleur = d; depart = p; }
            }
            if (depart == null) { Echec("aucune place de parking"); return null; }

            // la boutique : une pièce aménagée, à plus de 80 m (le GENERAL STORE s'il convient), et la place libre la plus proche de sa porte
            var boutiques = new List<Transform>();
            foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
                if (t.Find("PieceRdc/PorteDehors") && t.Find("PieceRdc/PlaceCommercant")) boutiques.Add(t);
            Transform boutique = null;
            ReseauRoutier.Place arrivee = null;
            float score = float.MaxValue;
            foreach (var b in boutiques)
            {
                var porte = b.Find("PieceRdc/PorteDehors").position;
                var p = PlaceLaPlusProche(reseau, porte, depart);
                if (p == null) continue;
                float loin = Plat(p.position - depart.position);
                if (loin < 80f) continue;
                float s = Plat(p.position - porte) + (b.name == BoutiquePreferee ? -1000f : 0f) + loin * 0.05f;
                if (s < score) { score = s; boutique = b; arrivee = p; }
            }
            if (!boutique) { Echec($"aucune boutique à plus de 80 m avec une place de parking ({boutiques.Count} boutiques aménagées)"); return null; }

            // le pick-up garé, le PNJ sur le trottoir à côté (à droite de la voiture garée : le trottoir), un peu en arrière
            var voiture = Object.Instantiate(prefabVoiture, depart.position + Vector3.up * 0.05f, depart.Rotation);
            voiture.name = "Pick-up de l'essai";
            var vehicule = voiture.GetComponent<VehiculeAMoteur>();
            if (!vehicule) { Echec("le prefab PickUp4x4 n'a pas de VehiculeAMoteur"); Object.Destroy(voiture); return null; }
            Vector3 pied = QuartierResidentiel.AuSol(depart.position + voiture.transform.right * 3.6f - voiture.transform.forward * 5f, depart.position.y);
            var pnj = Object.Instantiate(prefabPnj, pied, Quaternion.LookRotation(voiture.transform.forward));
            pnj.name = "PNJ de l'essai (conducteur)";
            var conducteur = pnj.AddComponent<ConducteurPnj>();
            conducteur.vehicule = vehicule;
            conducteur.place = arrivee;
            conducteur.boutique = boutique;
            // John juste derrière le PNJ, sur le trottoir, face à la voiture : il voit tout depuis le début (2026-11-16, Benjamin : « il n'y
            // a rien qui se passe » : la voiture était garée à 65 m de lui)
            // (John n'est plus déplacé : 2026-11-16, Benjamin : « le joueur spawn au même endroit même s'il est posé avant le Play, à cause
            // du debug » ; la caméra suit, « Voir » l'amène s'il le veut)
            CameraSuiviPnj.Suivre(conducteur);
            Debug.Log($"Circulation (PNJ en voiture) : essai lancé : pick-up garé à {meilleur:0} m de là où était le joueur (la caméra le suit) ; il ira à « {boutique.name} » "
                      + $"(place « {arrivee.genre} » à {Plat(arrivee.position - depart.position):0} m à vol d'oiseau, à {Plat(arrivee.position - boutique.Find("PieceRdc/PorteDehors").position):0} m de la porte).", pnj);
            return conducteur;
        }

        // John posé là (au sol), face à « regarde ».
        public static void AmenerJoueur(Joueur joueur, Vector3 ou, Vector3 regarde)
        {
            Vector3 ici = QuartierResidentiel.AuSol(ou, ou.y);
            var cc = joueur.GetComponent<CharacterController>();
            if (cc) cc.enabled = false;
            var face = Vector3.ProjectOnPlane(regarde - ici, Vector3.up);
            joueur.transform.SetPositionAndRotation(ici + Vector3.up * 0.05f, face.sqrMagnitude > 1e-4f ? Quaternion.LookRotation(face) : joueur.transform.rotation);
            if (cc) cc.enabled = true;
        }

        // « Voir » : John à côté du PNJ conducteur, face à lui ; s'il est au volant, derrière la voiture (8 m, sur le côté).
        public static void Voir(ConducteurPnj c)
        {
            var joueur = Object.FindAnyObjectByType<Joueur>();
            if (!joueur || !c) return;
            bool enVoiture = c.vehicule && (c.EtapeEnCours == ConducteurPnj.Etape.Monte || c.EtapeEnCours == ConducteurPnj.Etape.Roule || c.EtapeEnCours == ConducteurPnj.Etape.Descend);
            if (enVoiture)
            {
                var v = c.vehicule.transform;
                AmenerJoueur(joueur, v.position - v.forward * 8f + v.right * 3f, v.position);
            }
            else
            {
                var t = c.transform;
                AmenerJoueur(joueur, t.position - t.forward * 3f + t.right * 1.5f, t.position);
            }
        }

        // ───── La CIRCULATION et le CARREFOUR (2026-11-16, Benjamin : « une vraie circulation avec priorité à droite ; ajoute d'autres
        // automobilistes ; fais des tests ») ─────

        // Retire tous les essais en cours (voitures et PNJ conducteurs).
        public static void Nettoyer()
        {
            foreach (var ancien in Object.FindObjectsByType<ConducteurPnj>(FindObjectsSortMode.None))
            {
                if (ancien.GetComponent<CerveauPnj>()) continue;   // un habitant (sa voiture est la sienne) : on n'y touche pas
                if (ancien.vehicule) Object.Destroy(ancien.vehicule.gameObject);
                Object.Destroy(ancien.gameObject);
            }
        }

        // L'essai « un habitant prend sa voiture » : le premier habitant qui a une voiture part au Stockman Diner en voiture ; John est
        // amené à côté de lui, la caméra le suit.
        public static void LancerHabitant()
        {
            Nettoyer();
            foreach (var c in Object.FindObjectsByType<CerveauPnj>(FindObjectsSortMode.InstanceID))
            {
                if (!c.Voiture) continue;
                if (!c.AllerEnVoiture("Diner")) { Echec($"{c.name} ne peut pas aller au diner en voiture (pas de place de parking libre à moins de 150 m, ou pas de réseau ?)"); return; }
                var joueur = Object.FindAnyObjectByType<Joueur>();
                // (John n'est pas déplacé : la caméra suit)
                CameraSuiviPnj.Suivre(c.transform);
                Debug.Log($"Circulation : {c.name} part au Stockman Diner en voiture (sa voiture est à {Plat(c.Voiture.transform.position - c.transform.position):0} m). La caméra le suit.", c);
                return;
            }
            Echec("aucun habitant n'a de voiture (« Préparer › Donner une voiture à chaque habitant »)");
        }

        // Un pick-up avec son PNJ déjà au volant, sur la voie du tronçon « t », dans ce sens, à l'abscisse « s » ; « destination » : sa
        // première destination (null : au hasard) ; il roule ensuite sans fin. Null : la place est prise (une voiture, un mur).
        static ConducteurPnj PoserAutomobiliste(ReseauRoutier reseau, int t, bool versB, float s, ReseauRoutier.Place destination, string nom)
        {
            var prefabVoiture = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(CheminPickUp);
            var prefabPnj = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(CheminPnj);
            if (!prefabVoiture || !prefabPnj) return null;
            Vector3 position = reseau.SurVoie(t, versB, s);
            reseau.SurAxe(t, s, out var dir);
            if (!versB) dir = -dir;
            var rotation = Quaternion.LookRotation(dir);
            foreach (var c in Physics.OverlapBox(position + Vector3.up * 1.1f, new Vector3(1.2f, 0.8f, 3f), rotation, ~0, QueryTriggerInteraction.Ignore))
                if (!(c is TerrainCollider) && !c.GetComponent<SolMarchable>()) return null;
            var voiture = Object.Instantiate(prefabVoiture, position + Vector3.up * 0.05f, rotation);
            voiture.name = $"Voiture de {nom}";
            var pnj = Object.Instantiate(prefabPnj, position, rotation);
            pnj.name = nom;
            var conducteur = pnj.AddComponent<ConducteurPnj>();
            conducteur.vehicule = voiture.GetComponent<VehiculeAMoteur>();
            conducteur.enBoucle = true;
            conducteur.place = destination;
            return conducteur;
        }

        // La CIRCULATION : « nombre » automobilistes sur les voies, entre 40 et 250 m du joueur, à plus de 15 m les uns des autres.
        public static void LancerCirculation(int nombre)
        {
            var reseau = ReseauRoutier.Charge;
            if (!reseau || reseau.troncons.Count == 0) { Echec("pas de réseau routier"); return; }
            Nettoyer();
            var joueur = Object.FindAnyObjectByType<Joueur>();
            Vector3 centre = joueur ? joueur.transform.position : Vector3.zero;
            var poses = new List<Vector3>();
            ConducteurPnj premier = null;
            for (int essai = 0; essai < 400 && poses.Count < nombre; essai++)
            {
                int t = Random.Range(0, reseau.troncons.Count);
                var tr = reseau.troncons[t];
                if (tr.longueur < 30f) continue;
                bool versB = Random.value < 0.5f;
                float s = Random.Range(12f, tr.longueur - 12f);
                Vector3 p = reseau.SurVoie(t, versB, s);
                float d = Plat(p - centre);
                if (d < 40f || d > 250f) continue;
                bool trop = false;
                foreach (var q in poses) if (Plat(q - p) < 15f) { trop = true; break; }
                if (trop) continue;
                var c = PoserAutomobiliste(reseau, t, versB, s, null, $"Automobiliste {poses.Count + 1}");
                if (!c) continue;
                poses.Add(p);
                if (!premier) premier = c;
            }
            if (premier) CameraSuiviPnj.Suivre(premier);
            Debug.Log($"Circulation : {poses.Count} automobilistes posés autour du joueur (40 à 250 m) ; ils roulent sans fin. La caméra suit le premier ; la fenêtre « Debug PNJ et circulation » les montre tous.");
        }

        // Le CARREFOUR : sur le carrefour (3 routes ou plus, avec ses bandes d'arrêt) le plus proche du joueur, une voiture sur chaque
        // branche, à 25 m de sa bande, qui va tout droit (sinon tourne) : elles arrivent en même temps ; caméra au-dessus.
        public static void LancerCarrefour()
        {
            var reseau = ReseauRoutier.Charge;
            if (!reseau || reseau.troncons.Count == 0) { Echec("pas de réseau routier"); return; }
            Nettoyer();
            var joueur = Object.FindAnyObjectByType<Joueur>();
            Vector3 depuis = joueur ? joueur.transform.position : Vector3.zero;
            int noeud = -1;
            float meilleur = float.MaxValue;
            for (int n = 0; n < reseau.noeuds.Count; n++)
            {
                var nd = reseau.noeuds[n];
                if (nd.troncons.Count < 3) continue;
                bool bandes = true;
                foreach (int k in nd.troncons) { var t = reseau.troncons[k]; if (!(t.a == n ? t.stopA : t.stopB) || t.longueur < 45f) bandes = false; }
                if (!bandes) continue;
                float d = Plat(nd.position - depuis);
                if (d < meilleur) { meilleur = d; noeud = n; }
            }
            if (noeud < 0) { Echec("aucun carrefour avec ses bandes d'arrêt et des branches de plus de 45 m (générer le réseau routier ?)"); return; }
            var centre = reseau.noeuds[noeud].position;
            int i = 0;
            foreach (int k in reseau.noeuds[noeud].troncons)
            {
                var t = reseau.troncons[k];
                bool versNoeud = t.b == noeud;   // en roulant vers le nœud : a → b si le nœud est b
                float s = versNoeud ? t.longueur - t.retraitB - 25f : t.retraitA + 25f;
                Vector3 arrivee = Vector3.ProjectOnPlane(centre - reseau.SurAxe(k, s, out _), Vector3.up).normalized;
                // la sortie la plus en face (tout droit), sinon la première autre branche
                int sortie = -1;
                float face = -2f;
                foreach (int k2 in reseau.noeuds[noeud].troncons)
                {
                    if (k2 == k) continue;
                    var t2 = reseau.troncons[k2];
                    float s2 = t2.a == noeud ? t2.retraitA + 5f : t2.longueur - t2.retraitB - 5f;
                    Vector3 part = Vector3.ProjectOnPlane(reseau.SurAxe(k2, s2, out _) - centre, Vector3.up).normalized;
                    float f = Vector3.Dot(part, arrivee);
                    if (f > face) { face = f; sortie = k2; }
                }
                var ts = reseau.troncons[sortie];
                bool sortVersB = ts.a == noeud;
                float sd = sortVersB ? Mathf.Min(ts.retraitA + 30f, ts.longueur - 5f) : Mathf.Max(ts.longueur - ts.retraitB - 30f, 5f);
                Vector3 pd = reseau.SurVoie(sortie, sortVersB, sd);
                reseau.SurAxe(sortie, sd, out var dd);
                if (!sortVersB) dd = -dd;
                var destination = new ReseauRoutier.Place
                {
                    genre = ReseauRoutier.GenrePlace.Rue, position = pd, cap = Quaternion.LookRotation(dd).eulerAngles.y, acces = pd, troncon = sortie, versB = sortVersB,
                };
                PoserAutomobiliste(reseau, k, versNoeud, s, destination, $"Branche {++i}");
            }
            CameraSuiviPnj.Regarder(centre, centre + new Vector3(14f, 26f, -14f));
            Debug.Log($"Circulation : essai du carrefour (nœud {noeud}, {i} branches, à {meilleur:0} m du joueur) : une voiture par branche, à 25 m de sa bande ; caméra au-dessus. Qui laisse passer qui : la fenêtre « Debug PNJ et circulation » et la console.");
        }

        static ReseauRoutier.Place PlaceLaPlusProche(ReseauRoutier reseau, Vector3 point, ReseauRoutier.Place sauf)
        {
            ReseauRoutier.Place meilleure = null;
            float d = float.MaxValue;
            foreach (var p in reseau.places)
            {
                if (p == sauf || p.genre == ReseauRoutier.GenrePlace.Allee) continue;
                float e = Plat(p.position - point);
                if (e < d) { d = e; meilleure = p; }
            }
            return meilleure;
        }

        static void Echec(string pourquoi) => Debug.LogWarning($"Circulation (PNJ en voiture) : essai impossible : {pourquoi}.");
#endif

        static float Plat(Vector3 v) => Vector3.ProjectOnPlane(v, Vector3.up).magnitude;
    }
}
