#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Ranch.Tests
{
    // Combien de temps dure le brossage d'un cheval feutré partout, avec un geste de joueur : des allers-retours en rangées sur toute la partie (une rangée tous
    // les `ecartRangees` m, à `vitesse` m/s), clic tenu, jusqu'à ce que la partie se termine. Temps par partie et total ; une image de la vue du joueur au milieu
    // de chaque partie (voit-on ce qu'on brosse ?).
    public class ChevalBrossageDuree : Scenario
    {
        public override string Description => "durée du brossage avec des allers-retours de joueur, partie par partie ; vue du joueur en brossant";
        public override float DureeMax => 200f;

        const float Vitesse = 1f, EcartRangees = 0.18f, MaxParPartie = 40f;
        const BindingFlags Prive = BindingFlags.Instance | BindingFlags.NonPublic;
        static readonly System.Type L = typeof(LavageCheval), M = typeof(MiniJeu);
        static T Lire<T>(object o, System.Type t, string champ) => (T)t.GetField(champ, Prive).GetValue(o);
        static void Ecrire(object o, System.Type t, string champ, object valeur) => t.GetField(champ, Prive).SetValue(o, valeur);
        static void Clic(bool enfonce) => InputSystem.QueueStateEvent(Mouse.current, new MouseState().WithButton(MouseButton.Left, enfonce));

        public override IEnumerator Jouer(Banc banc)
        {
            yield return banc.ChargerScene("Assets/Ranch/Scenes/BacASable.unity");
            var o = Banc.Arene;
            banc.Sol(300f, o);
            var joueur = Joueur.Actuel;
            if (!joueur) { banc.Verifier(false, "la scène a un joueur"); yield break; }
            var mains = joueur.GetComponent<Mains>();
            var inventaire = joueur.GetComponent<InventaireJoueur>();
            var camJ = joueur.GetComponentInChildren<Camera>();
            var cc = joueur.GetComponent<CharacterController>();
            cc.enabled = false;
            joueur.transform.SetPositionAndRotation(o + new Vector3(-2.2f, 0f, 0f), Quaternion.Euler(0f, 90f, 0f));
            cc.enabled = true;
            banc.Note($"yeux du joueur à {camJ.transform.position.y - joueur.transform.position.y:F2} m du sol");

            var objet = banc.Poser("Cheval", o + new Vector3(0f, 0.05f, 0f));
            var cheval = objet.GetComponent<Cheval>();
            // Un cheval sauvage (le cheval du rond) ne se monte pas : rendu ordinaire le temps de l'essai.
            var sauvage = objet.GetComponent<BeteSauvage>();
            if (sauvage && sauvage.Sauvage)
            {
                var ss = new UnityEditor.SerializedObject(sauvage);
                ss.FindProperty("sauvage").boolValue = false;
                ss.ApplyModifiedPropertiesWithoutUndo();
            }
            var pelage = objet.GetComponent<Pelage>();
            typeof(Pelage).GetField("emmelement", Prive).SetValue(pelage, new[] { 1f, 1f, 1f, 1f });
            yield return banc.Attendre(0.5f);

            var brosse = banc.Poser("Brosse", o + new Vector3(-1.6f, 0.05f, 0.5f)).GetComponent<Brosse>();
            brosse.Interagir(mains);
            yield return null;
            for (int i = 0; i < inventaire.Cases.Count; i++)
                if (ReferenceEquals(inventaire.Cases[i], brosse) && inventaire.CaseEnMain != i) inventaire.Choisir(i);
            yield return banc.Attendre(0.6f);
            if (!(inventaire.EnMain is Brosse)) { banc.Verifier(false, "la brosse est en main"); yield break; }

            var vue = banc.Camera("vue_joueur", Vector3.zero, Vector3.forward, camJ.fieldOfView);
            vue.nearClipPlane = camJ.nearClipPlane;
            vue.cullingMask = camJ.cullingMask;

            brosse.Brosser(cheval, mains);
            var jeu = (LavageCheval)typeof(Brosse).GetField("brossage", Prive).GetValue(brosse);
            int[] parties = Lire<int[]>(jeu, L, "parties");
            float total = 0f;
            for (int n = 0; n < parties.Length; n++)
            {
                yield return banc.AttendreJusqua(() => Lire<int>(jeu, L, "courante") == n && Lire<object>(jeu, L, "etat").ToString() == "Nettoyage", 8f, $"partie {n + 1} prête");
                string nom = new[] { "encolure", "dos", "flanc", "croupe" }[parties[n] % 10] + (parties[n] >= 20 ? "_autre_cote" : "");
                var limD = Lire<Vector2>(jeu, M, "limitesDistance");
                var limH = Lire<Vector2>(jeu, M, "limitesHauteur");
                banc.Note($"{nom} : œil à {camJ.transform.position.y - o.y:F2} m du sol, regard {camJ.transform.forward:F2}");
                float debut = banc.Temps;
                bool fini = false, photo = false;
                // Le cou bouge-t-il pendant qu'on brosse (animations de repos) ? Et le cheval ?
                var cou = objet.GetComponentsInChildren<Transform>().FirstOrDefault(t => t.name == "neck_2");
                Vector3 couDepart = cou ? objet.transform.InverseTransformPoint(cou.position) : Vector3.zero, chevalDepart = objet.transform.position;
                float couBouge = 0f, chevalBouge = 0f, chevalTourne = 0f;
                Quaternion capDepart = objet.transform.rotation;
                Clic(true);
                // Des rangées de haut en bas, aller puis retour, puis on recommence.
                int rangees = Mathf.Max(1, Mathf.CeilToInt((limH.y - limH.x) / EcartRangees) + 1);
                float longueur = limD.y - limD.x;
                while (!fini && banc.Temps - debut < MaxParPartie)
                {
                    float t = (banc.Temps - debut) * Vitesse / Mathf.Max(0.05f, longueur);
                    int rangee = (int)t % rangees;
                    float u = t - Mathf.Floor(t);
                    if (((int)t & 1) == 1) u = 1f - u;
                    Ecrire(jeu, M, "distance", Mathf.Lerp(limD.x, limD.y, u));
                    Ecrire(jeu, M, "hauteur", Mathf.Lerp(limH.y, limH.x, rangees == 1 ? 0.5f : rangee / (float)(rangees - 1)));
                    yield return null;
                    if (cou) couBouge = Mathf.Max(couBouge, (objet.transform.InverseTransformPoint(cou.position) - couDepart).magnitude);
                    chevalBouge = Mathf.Max(chevalBouge, (objet.transform.position - chevalDepart).magnitude);
                    chevalTourne = Mathf.Max(chevalTourne, Quaternion.Angle(capDepart, objet.transform.rotation));
                    if (!photo && banc.Temps - debut > 2f)
                    {
                        photo = true;
                        vue.fieldOfView = camJ.fieldOfView;
                        vue.transform.SetPositionAndRotation(camJ.transform.position, camJ.transform.rotation);
                        banc.Capturer($"{n + 1}_{nom}_en_brossant", 480, 270);
                    }
                    fini = Lire<int>(jeu, L, "courante") != n || Lire<object>(jeu, L, "etat").ToString() != "Nettoyage" || !mains.MiniJeuEnCours;
                }
                Clic(false);
                float duree = banc.Temps - debut;
                total += duree;
                banc.Mesurer($"duree_{nom}", duree);
                banc.Note($"{nom} : pendant le brossage, le cou a bougé de {couBouge * 100f:F0} cm (dans le repère du cheval), le cheval de {chevalBouge * 100f:F0} cm et {chevalTourne:F0}° ; " +
                          $"état de l'Animator : {objet.GetComponentInChildren<Animator>()?.GetCurrentAnimatorClipInfo(0).FirstOrDefault().clip?.name}");
                // « Brossé ! » : il ne doit plus rien rester à voir de ce côté de la zone (mèches debout qu'on voit, dans tous les pelages ; corps non brossé),
                // une fois l'animation passée (0,5 s).
                if (fini)
                {
                    yield return banc.Attendre(0.5f);
                    var m = objet.GetComponentInChildren<PelageModele>();
                    int zone = parties[n] % 10;
                    float cote = Mathf.Sign(objet.transform.InverseTransformPoint(camJ.transform.position).x);
                    bool DeCeCote(Vector3 p) => objet.transform.InverseTransformPoint(p).x * cote > 0.03f;
                    int debout = m.MechesDeZone(zone).Count(x => x.visible && !x.couchee && DeCeCote(x.racine));
                    int deboutAllege = m.MechesDesAutresPelages(zone).Count(x => x.visible && !x.couchee && DeCeCote(x.racine));
                    int corps = m.CorpsNonBrosse(zone).Count(DeCeCote);
                    banc.Mesurer($"reste_{nom}", debout + deboutAllege);
                    banc.Note($"{nom} : après « brossé ! », de ce côté : {debout} mèches debout visibles (pelage complet), {deboutAllege} (allégé), {corps} sommets du corps non brossés");
                    banc.Verifier(debout + deboutAllege == 0 && corps == 0, $"{nom} : plus rien à brosser de ce côté quand la partie se termine ({debout} + {deboutAllege} mèches, {corps} sommets)");
                }
                banc.Note($"{nom} : {duree:F1} s ({rangees} rangées de {longueur:F2} m, partie {limD.x:F2}-{limD.y:F2} × {limH.x:F2}-{limH.y:F2}){(fini ? "" : " — PAS FINIE")}");
                banc.Verifier(fini, $"{nom} : finie en brossant ({duree:F1} s)");
                if (!fini)
                {
                    // Ce qui reste debout : où c'est à l'écran, et ce que touche le regard de l'œil vers chaque racine.
                    var modele = objet.GetComponentInChildren<PelageModele>();
                    var restantes = modele.RacinesRestantes();
                    var repere = (Transform)M.GetProperty("Repere", Prive).GetValue(jeu);
                    Vector3 oeil = camJ.transform.position;
                    banc.Note($"{nom} : avancement {modele.Avancement:P0} de {modele.MechesDeLaPartie} mèches ; {restantes.Count} debout");
                    foreach (var r in restantes.Take(12))
                    {
                        Vector3 l = repere.InverseTransformPoint(r);
                        float recul = repere.InverseTransformPoint(oeil).x;
                        float echelle = -recul / Mathf.Max(0.05f, l.x - recul);
                        bool touche = modele.Contact(oeil, r - oeil, 5f, out var peau, out _);
                        banc.Note($"  debout : plan ({l.z * echelle:F2} ; {l.y * echelle:F2}), profondeur {l.x:F2}, écran {camJ.WorldToViewportPoint(r):F2}, regard touche {(touche ? $"{Vector3.Distance(peau, r) * 100f:F0} cm d'elle" : "rien")}, " +
                                  $"cheval local {objet.transform.InverseTransformPoint(r):F2}");
                    }
                    yield break;
                }
            }
            banc.Mesurer("duree_totale", total);
            banc.Note($"brossage complet : {total:F1} s");
        }
    }
}
#endif
