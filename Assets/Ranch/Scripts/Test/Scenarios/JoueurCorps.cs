#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

namespace Ranch.Tests
{
    // Le corps du joueur (CorpsJoueur + nœud « CorpsAnime » du prefab Joueur) : il suit la marche, le recul, le pas de côté, le sprint,
    // l'accroupi et le saut ; ses pieds posés glissent-ils ; où est la caméra par rapport à la tête ; que voit-on en baissant les yeux.
    // Il faut que la migration « Joueur : mettre le corps animé dans le prefab Joueur » soit passée (dans le miroir :
    // -Avant Ranch.Editeur.ConstructeurScene.MettreCorpsDansLeJoueur).
    public class JoueurCorps : Scenario
    {
        public override string Description => "le corps du joueur suit ses déplacements et se voit en baissant les yeux";
        public override float DureeMax => 70f;

        static readonly FieldInfo Inclinaison = typeof(Joueur).GetField("inclinaisonCamera", BindingFlags.NonPublic | BindingFlags.Instance);

        public override IEnumerator Jouer(Banc banc)
        {
            yield return banc.ChargerScene("Assets/Ranch/Scenes/BacASable.unity");
            var o = Banc.Arene;
            banc.Sol(300f, o);
            var joueur = Joueur.Actuel;
            banc.Verifier(joueur, "la scène a un joueur");
            if (!joueur) yield break;
            var corps = joueur.GetComponent<CorpsJoueur>();
            banc.Verifier(corps && corps.Animateur, "le joueur a son corps (CorpsJoueur et son Animator)");
            if (!corps || !corps.Animateur) yield break;
            var animator = corps.Animateur;
            var controleur = joueur.GetComponent<CharacterController>();
            var camJ = joueur.GetComponentInChildren<Camera>();
            Deplacer(joueur.gameObject, o, 0f);
            corps.AlignerCorps();   // le corps gardait le cap du joueur de la partie (jusqu'à 49° d'écart, sous le seuil du virage)

            // Dans l'éditeur de Benjamin : s'accroupir (Ctrl) en se déplaçant (ZQSD) ne doit déclencher aucun raccourci de l'éditeur
            // (Ctrl+Z vidait le contrôleur, Ctrl+Q proposait de quitter Unity, Ctrl+S d'enregistrer la scène).
            if (!Application.isBatchMode)
            {
                var raccourcis = UnityEditor.ShortcutManagement.ShortcutManager.instance;
                var actifs = raccourcis.GetAvailableShortcutIds()
                    .Where(id => raccourcis.GetShortcutBinding(id).keyCombinationSequence.Any(k =>
                        (k.modifiers & (UnityEditor.ShortcutManagement.ShortcutModifiers.Action | UnityEditor.ShortcutManagement.ShortcutModifiers.Control)) != 0 &&
                        (k.keyCode == KeyCode.Z || k.keyCode == KeyCode.Q || k.keyCode == KeyCode.S || k.keyCode == KeyCode.D ||
                         k.keyCode == KeyCode.W || k.keyCode == KeyCode.A)))
                    .ToArray();
                banc.Verifier(raccourcis.activeProfileId == "Ranch - en jeu" && actifs.Length == 0,
                              $"en jeu, aucun raccourci Ctrl+ZQSD/WA de l'éditeur (profil « {raccourcis.activeProfileId} » ; encore actifs : {string.Join(", ", actifs)})");
            }

            // Ce qui est fixe : tailles, plan de coupe, tête cachée pour soi.
            banc.Note($"CharacterController : hauteur {controleur.height:F2} m, rayon {controleur.radius:F2} ; caméra à {joueur.HauteurYeux:F2} m ; " +
                      $"plan de coupe proche {camJ.nearClipPlane:F3} m ; champ {camJ.fieldOfView:F0}° ; échelle du corps {animator.transform.lossyScale.y:F2}");
            var tete = animator.GetBoneTransform(HumanBodyBones.Head);
            int calque = LayerMask.NameToLayer(CorpsJoueur.CalqueTete);
            var renduTete = animator.GetComponentsInChildren<SkinnedMeshRenderer>().Where(r => r.gameObject.layer == calque).Select(r => r.name).ToArray();
            banc.Verifier(calque >= 0 && renduTete.Length == 4 && (camJ.cullingMask & (1 << calque)) == 0 &&
                          renduTete.All(n => animator.transform.Find(n) == null || true),
                          $"la tête (calque {CorpsJoueur.CalqueTete} = {calque}) est cachée pour la seule caméra du joueur ({string.Join(", ", renduTete)})");
            var peaux = animator.GetComponentsInChildren<SkinnedMeshRenderer>();
            banc.Verifier(peaux.Where(r => r.gameObject.layer == calque).All(r => r.shadowCastingMode != ShadowCastingMode.ShadowsOnly),
                          "la tête est rendue normalement pour les autres caméras (pas « ombre seulement »)");
            var ombres = peaux.Where(r => r.shadowCastingMode == ShadowCastingMode.ShadowsOnly && (camJ.cullingMask & (1 << r.gameObject.layer)) != 0).ToArray();
            banc.Verifier(ombres.Length == 4, $"l'ombre de la tête reste dans la vue du joueur ({ombres.Length} copies « ombre seulement » : {string.Join(", ", ombres.Select(r => r.name))})");

            var vue = banc.Camera("vue_joueur", Vector3.zero, Vector3.forward, camJ.fieldOfView);
            vue.nearClipPlane = camJ.nearClipPlane;
            vue.cullingMask = camJ.cullingMask;   // ce que voit vraiment le joueur : sans sa tête

            // L'ombre du joueur, vue par lui-même : dos puis face au soleil. Petites images.
            var soleil = Object.FindObjectsByType<Light>(FindObjectsSortMode.None).FirstOrDefault(l => l.type == LightType.Directional);
            float dos = soleil ? Quaternion.LookRotation(Vector3.ProjectOnPlane(soleil.transform.forward, Vector3.up)).eulerAngles.y : 0f;
            foreach (var (nom, cap) in new[] { ("ombre_dos_au_soleil", dos), ("ombre_face_au_soleil", dos + 180f) })
            {
                Deplacer(joueur.gameObject, o, cap);
                Inclinaison.SetValue(joueur, 40f);
                yield return banc.Attendre(0.5f);
                vue.transform.SetPositionAndRotation(camJ.transform.position, camJ.transform.rotation);
                banc.Capturer(nom, 400, 225);
            }
            Deplacer(joueur.gameObject, o, 0f);
            banc.CameraSuit("cote", joueur.transform, new Vector3(3.2f, 1.3f, 0.6f), 0.9f, 40f);
            var pieds = new[] { animator.GetBoneTransform(HumanBodyBones.LeftToes), animator.GetBoneTransform(HumanBodyBones.RightToes) };

            IEnumerator Phase(string nom, string etatAttendu, float regard, params Key[] touches)
            {
                foreach (var k in touches) banc.Touche(k, true);
                Inclinaison.SetValue(joueur, regard);
                yield return banc.Attendre(1.0f);   // l'élan et l'animation se posent
                float fin = banc.Temps + 2.0f;
                bool image = false;
                // Glissement : vitesse horizontale (m/s, dans le monde) des orteils quand ils sont posés (à moins de 3 cm de leur point le plus bas
                // de la phase : le sol vu par le modèle).
                var traces = new System.Collections.Generic.List<(int pied, Vector3 p, float dt)>();
                while (banc.Temps < fin)
                {
                    for (int i = 0; i < pieds.Length; i++) traces.Add((i, pieds[i].position, Time.deltaTime));
                    banc.Mesurer($"hauteur_joueur_{nom}", joueur.transform.position.y - o.y);
                    Inclinaison.SetValue(joueur, regard);
                    var v = joueur.transform.InverseTransformDirection(controleur.velocity);
                    banc.Mesurer($"vitesse_{nom}", new Vector2(v.x, v.z).magnitude);
                    banc.Mesurer($"lecture_{nom}", corps.Lecture);
                    var ecart = joueur.transform.InverseTransformPoint(camJ.transform.position) - joueur.transform.InverseTransformPoint(tete.position);
                    banc.Mesurer($"camera_devant_tete_{nom}", ecart.z);
                    banc.Mesurer($"camera_au_dessus_tete_{nom}", ecart.y);
                    if (!image && banc.Temps > fin - 1.0f)
                    {
                        vue.transform.SetPositionAndRotation(camJ.transform.position, camJ.transform.rotation);
                        banc.Capturer(nom);
                        image = true;
                    }
                    yield return null;
                }
                bool bonEtat = animator.GetCurrentAnimatorStateInfo(0).IsName(etatAttendu);
                banc.Verifier(bonEtat, $"{nom} : état « {etatAttendu} » de l'Animator");
                float bas = traces.Min(t => t.p.y);
                banc.Mesurer($"orteils_plus_bas_{nom}", bas - o.y);
                var glisse = new System.Collections.Generic.List<float>();
                for (int k = pieds.Length; k < traces.Count; k++)
                {
                    var (i, p, dt) = traces[k];
                    var q = traces[k - pieds.Length].p;
                    if (p.y < bas + 0.03f && q.y < bas + 0.03f && dt > 0f) glisse.Add(new Vector2(p.x - q.x, p.z - q.z).magnitude / dt);
                }
                glisse.Sort();
                if (glisse.Count > 0) banc.Mesurer($"glissement_pied_{nom}", glisse[glisse.Count / 2]);
                banc.Note($"{nom} : pied au sol {glisse.Count} fois ; glissement médian {(glisse.Count > 0 ? glisse[glisse.Count / 2] : float.NaN):F2} m/s");
                banc.LacherLesTouches();
                yield return banc.Attendre(0.6f);
            }

            yield return Phase("repos_regard_bas", "Deplacement", 60f);

            // Le regard (la souris) tourne à l'arrêt : 30° -> le corps ne bouge pas ; 90° -> un pas de rotation, le corps finit face au regard.
            Inclinaison.SetValue(joueur, 0f);
            float ecartAvant = corps.EcartCorpsRegard;   // sous le seuil, un petit écart peut rester de la phase d'avant : c'est normal
            joueur.transform.Rotate(0f, 30f, 0f);
            yield return banc.Attendre(1.0f);
            banc.Mesurer("ecart_corps_regard_30", corps.EcartCorpsRegard);
            float ajoute = corps.EcartCorpsRegard - ecartAvant;
            banc.Verifier(Mathf.Abs(ajoute - 30f) < 2f && !corps.EnVirage,
                          $"regard tourné de 30° à l'arrêt : le corps reste (écart {ecartAvant:F1}° avant, {corps.EcartCorpsRegard:F1}° après)");
            joueur.transform.Rotate(0f, 60f, 0f);
            bool virageVu = false, imageVirage = false;
            float debut = banc.Temps, aligne = float.NaN;
            while (banc.Temps < debut + 3f)
            {
                if (animator.GetCurrentAnimatorStateInfo(0).IsName("Turn_R") || animator.GetNextAnimatorStateInfo(0).IsName("Turn_R")) virageVu = true;
                banc.Mesurer("ecart_corps_regard_virage", corps.EcartCorpsRegard);
                if (!imageVirage && banc.Temps > debut + 0.4f) { banc.Capturer("virage", 400, 225); imageVirage = true; }
                if (float.IsNaN(aligne) && !corps.EnVirage && Mathf.Abs(corps.EcartCorpsRegard) < 10f) aligne = banc.Temps - debut;
                yield return null;
            }
            banc.Verifier(virageVu, "regard tourné de 90° : le pas de rotation (Turn_R) est joué");
            banc.Verifier(Mathf.Abs(corps.EcartCorpsRegard) < 10f, $"après le virage, le corps fait face au regard (écart {corps.EcartCorpsRegard:F0}°, aligné en {aligne:F2} s)");
            banc.Verifier(animator.GetCurrentAnimatorStateInfo(0).IsName("Deplacement"), "après le virage, retour à l'état Deplacement");
            yield return Phase("marche", "Deplacement", 45f, Key.W);
            yield return Phase("recul", "Deplacement", 45f, Key.S);
            yield return Phase("pas_de_cote", "Deplacement", 45f, Key.D);
            yield return Phase("sprint", "Deplacement", 30f, Key.W, Key.LeftShift);
            yield return Phase("accroupi", "Accroupi", 50f, Key.LeftCtrl);
            yield return Phase("accroupi_marche", "Accroupi", 50f, Key.LeftCtrl, Key.W);
            yield return Phase("accroupi_cote", "Accroupi", 30f, Key.LeftCtrl, Key.D);

            // Le saut : il doit passer par l'état Saut puis revenir au déplacement.
            Inclinaison.SetValue(joueur, 0f);
            yield return banc.Appuyer(Key.Space, 0.1f);
            bool sautVu = false;
            float finSaut = banc.Temps + 1.5f;
            bool imageSaut = false;
            while (banc.Temps < finSaut)
            {
                if (animator.GetCurrentAnimatorStateInfo(0).IsName("Saut")) sautVu = true;
                if (!imageSaut && sautVu && banc.Temps > finSaut - 1.2f) { banc.Capturer("saut"); imageSaut = true; }
                yield return null;
            }
            banc.Verifier(sautVu, "saut : l'état « Saut » est joué");
            banc.Verifier(animator.GetCurrentAnimatorStateInfo(0).IsName("Deplacement"), "saut : retour au déplacement une fois au sol");
        }

        static void Deplacer(GameObject objet, Vector3 position, float lacet)
        {
            var controleur = objet.GetComponent<CharacterController>();
            bool etait = controleur && controleur.enabled;
            if (etait) controleur.enabled = false;
            objet.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, lacet, 0f));
            if (etait) controleur.enabled = true;
        }
    }
}
#endif
