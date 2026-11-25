#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Ranch.Tests
{
    // Les objets tenus sont dans la main du joueur (CLAUDE.md) : le lasso en main, le poignet droit reste-t-il sur sa prise (PriseEnMain) à
    // l'arrêt, en marchant, en sprintant, accroupi, en regardant en bas ? Distance poignet-prise mesurée à chaque image, petites images.
    // TOUT (lasso, rotations, chaque objet, cigarette, poule) : seulement quand on touche à la partie commune des mains (CorpsJoueur, point de
    // tenue). Pour un objet : son scénario ciblé (JoueurLasso, JoueurCigarette, JoueurPoule, plus bas) — règle 2 de CLAUDE.md, rappelée par
    // Benjamin le 2026-10-26.
    public class JoueurObjets : Scenario
    {
        public override string Description => "tous les objets tenus : le poignet sur sa prise, la main ne bouche pas la vue";
        public override float DureeMax => 60f;
        protected virtual bool AvecLasso => true;
        protected virtual bool AvecTousLesObjets => true;
        protected virtual bool AvecCigarette => true;
        protected virtual bool AvecPoule => true;
        protected virtual TypeObjet[] ObjetsTestes => new[] { TypeObjet.Seau, TypeObjet.Bonbonne, TypeObjet.Panier, TypeObjet.SacGraines5, TypeObjet.Cigarette };
        // Regard pendant la photo de chaque objet (degrés vers le bas).
        protected virtual float RegardObjets => 20f;
        protected virtual bool MesurerMainFixe => false;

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
            if (corps) corps.DiagnostiquerMains = true;
            var inventaire = joueur.GetComponent<InventaireJoueur>();
            var camJ = joueur.GetComponentInChildren<Camera>();
            var cc = joueur.GetComponent<CharacterController>();
            cc.enabled = false;
            joueur.transform.SetPositionAndRotation(o, Quaternion.identity);
            cc.enabled = true;
            corps.AlignerCorps();

            var vue = banc.Camera("vue_joueur", Vector3.zero, Vector3.forward, camJ.fieldOfView);
            vue.nearClipPlane = camJ.nearClipPlane;
            vue.cullingMask = camJ.cullingMask;
            banc.CameraSuit("cote", joueur.transform, new Vector3(1.8f, 1.3f, 1.2f), 1.2f, 40f);

            if (AvecLasso)
            {
            // Le lasso en main, quel que soit l'état de la partie : celui de l'inventaire, sinon un neuf.
            int indice = -1;
            for (int i = 0; i < inventaire.Cases.Count; i++) if (inventaire.Cases[i] is Lasso) indice = i;
            if (indice < 0)
            {
                var neuf = inventaire.Nouveau(TypeObjet.Lasso);
                banc.Verifier(neuf != null && inventaire.APlace, "un lasso neuf et une case libre pour lui");
                if (neuf == null || !inventaire.APlace) yield break;
                inventaire.Prendre(neuf);
                for (int i = 0; i < inventaire.Cases.Count; i++) if (inventaire.Cases[i] is Lasso) indice = i;
            }
            if (inventaire.CaseEnMain == indice)
            {
                inventaire.Choisir(indice);   // rangé, puis ressorti : il s'accroche au point de tenue
                yield return null;
            }
            inventaire.Choisir(indice);
            yield return banc.Attendre(0.8f);
            banc.Verifier(inventaire.EnMain is Lasso, "le lasso est en main");
            banc.Verifier(corps.PriseTenue != null, $"le corps a trouvé la prise du lasso ({(corps.PriseTenue ? corps.PriseTenue.name : "aucune")})");
            if (!corps.PriseTenue) yield break;

            // La géométrie : où sont l'épaule et la prise dans le repère de la caméra, et la longueur du bras.
            var anim = corps.Animateur;
            Transform epaule = anim.GetBoneTransform(HumanBodyBones.RightUpperArm), coude = anim.GetBoneTransform(HumanBodyBones.RightLowerArm),
                      poignet = anim.GetBoneTransform(HumanBodyBones.RightHand);
            float longueurBras = (coude.position - epaule.position).magnitude + (poignet.position - coude.position).magnitude;
            Vector3 e = camJ.transform.InverseTransformPoint(epaule.position), p = camJ.transform.InverseTransformPoint(corps.PriseTenue.PoignetDroit);
            Vector3 objet = camJ.transform.InverseTransformPoint(corps.PriseTenue.transform.position);
            banc.Note($"repère caméra (x droite, y haut, z devant) : épaule {e:F2}, objet {objet:F2}, poignet voulu {p:F2} ; épaule-poignet voulu {(p - e).magnitude:F2} m, bras {longueurBras:F2} m");

            IEnumerator Phase(string nom, float regard, bool image, params Key[] touches)
            {
                foreach (var k in touches) banc.Touche(k, true);
                Inclinaison.SetValue(joueur, regard);
                yield return banc.Attendre(0.8f);
                float fin = banc.Temps + 1.5f;
                bool fait = !image;
                while (banc.Temps < fin)
                {
                    Inclinaison.SetValue(joueur, regard);
                    banc.Mesurer($"poignet_prise_{nom}", corps.ErreurPoignetDroit);
                    if (!fait && banc.Temps > fin - 0.8f)
                    {
                        vue.transform.SetPositionAndRotation(camJ.transform.position, camJ.transform.rotation);
                        banc.Capturer(nom, 400, 225);
                        fait = true;
                    }
                    yield return null;
                }
                banc.LacherLesTouches();
                banc.Note($"{nom} : {corps.DiagnosticMains}");
                banc.Note($"{nom} : repère caméra : épaule {camJ.transform.InverseTransformPoint(epaule.position):F2}, objet {camJ.transform.InverseTransformPoint(corps.PriseTenue.transform.position):F2}, " +
                          $"poignet voulu {camJ.transform.InverseTransformPoint(corps.PriseTenue.PoignetDroit):F2}");
                float pire = banc.Maximum($"poignet_prise_{nom}");
                banc.Verifier(pire < 0.03f, $"{nom} : le poignet reste sur la prise (au pire à {pire * 100f:F1} cm)");
                yield return banc.Attendre(0.4f);
            }

            yield return Phase("repos", 0f, true);
            yield return Phase("marche", 0f, false, Key.W);
            yield return Phase("sprint", 0f, false, Key.W, Key.LeftShift);
            yield return Phase("accroupi", 0f, false, Key.LeftCtrl);
            yield return Phase("regard_bas", 55f, true);
            yield return Phase("regard_tres_bas", 78f, true);

            // La souris tourne le regard à l'arrêt, lasso en main : 40° (le corps reste, sous le seuil du virage), puis 90° (pas de rotation).
            // Le coude doit rester à sa place par rapport à la caméra (bras qui ne se tord pas) : écart mesuré à la pose de départ.
            Inclinaison.SetValue(joueur, 0f);
            yield return banc.Attendre(0.6f);
            Vector3 coudeDepart = camJ.transform.InverseTransformPoint(coude.position);
            banc.Note($"avant rotation : point de tenue {joueur.GetComponent<Mains>().PointDeTenue.localPosition:F2}, coude (caméra) {coudeDepart:F2}, écart corps-regard {corps.EcartCorpsRegard:F0}°");
            foreach (var (nom, angle) in new[] { ("rotation_40", 40f), ("rotation_90", 90f) })
            {
                // Comme un coup de souris rapide : 360°/s, pas d'un seul coup.
                float tourne = 0f;
                float fin = banc.Temps + 1.5f + angle / 360f;
                bool image = false;
                while (tourne < angle)
                {
                    float pas = Mathf.Min(angle - tourne, 360f * Time.deltaTime);
                    joueur.transform.Rotate(0f, pas, 0f);
                    tourne += pas;
                    banc.Mesurer($"poignet_prise_{nom}", corps.ErreurPoignetDroit);
                    banc.Mesurer($"coude_deplace_{nom}", (camJ.transform.InverseTransformPoint(coude.position) - coudeDepart).magnitude);
                    yield return null;
                }
                while (banc.Temps < fin)
                {
                    banc.Mesurer($"point_de_tenue_{nom}", joueur.GetComponent<Mains>().PointDeTenue.localPosition.magnitude);
                    banc.Mesurer($"poignet_prise_{nom}", corps.ErreurPoignetDroit);
                    banc.Mesurer($"coude_deplace_{nom}", (camJ.transform.InverseTransformPoint(coude.position) - coudeDepart).magnitude);
                    if (!image && banc.Temps > fin - 1.2f)
                    {
                        vue.transform.SetPositionAndRotation(camJ.transform.position, camJ.transform.rotation);
                        banc.Capturer(nom, 400, 225);
                        image = true;
                    }
                    yield return null;
                }
                banc.Verifier(banc.Maximum($"poignet_prise_{nom}") < 0.03f, $"{nom} : le poignet reste sur la prise (au pire à {banc.Maximum($"poignet_prise_{nom}") * 100f:F1} cm)");
                banc.Verifier(banc.Maximum($"coude_deplace_{nom}") < 0.10f, $"{nom} : le bras ne se tord pas (coude déplacé de {banc.Maximum($"coude_deplace_{nom}") * 100f:F0} cm au pire, vu de la caméra)");
            }

            }   // fin du lasso

            // Tous les objets qu'on tient : chacun en main à son tour (un neuf, retiré ensuite : la partie n'est pas touchée), la main dessus.
            Inclinaison.SetValue(joueur, RegardObjets);
            if (AvecTousLesObjets)
            foreach (var type in ObjetsTestes)
            {
                if (!inventaire.APlace) { banc.Note($"{type} : pas de case libre, non testé"); continue; }
                var essai = inventaire.Nouveau(type);
                if (!(essai is Component)) { banc.Note($"{type} : pas un objet du monde, non testé"); continue; }
                inventaire.Prendre(essai);
                int ou = -1;
                for (int i = 0; i < inventaire.Cases.Count; i++) if (ReferenceEquals(inventaire.Cases[i], essai)) ou = i;
                if (inventaire.CaseEnMain != ou) inventaire.Choisir(ou);
                yield return banc.Attendre(0.8f);
                float pire = 0f;
                for (float t = banc.Temps + 0.6f; banc.Temps < t;)
                {
                    pire = Mathf.Max(pire, corps.ErreurPoignetDroit, corps.ErreurPoignetGauche);
                    yield return null;
                }
                vue.transform.SetPositionAndRotation(camJ.transform.position, camJ.transform.rotation);
                banc.Capturer($"objet_{type}", 320, 180);
                string comment = corps.PriseTenue ? "sa PriseEnMain" : corps.ObjetSansPrise ? $"prise automatique ({corps.ObjetSansPrise.name})" : "AUCUNE prise";
                banc.Verifier((corps.PriseTenue || corps.ObjetSansPrise) && pire < 0.03f, $"{type} en main : tenu par {comment}, poignet au pire à {pire * 100f:F1} cm");
                if (MesurerMainFixe)
                {
                    // La main ne tourne pas quand on lève ou baisse les yeux : son orientation (dans le repère du joueur) à 10°, 40° et 70°.
                    var mainD = corps.Animateur.GetBoneTransform(HumanBodyBones.RightHand);
                    var orientations = new System.Collections.Generic.List<Quaternion>();
                    foreach (float regard in new[] { 10f, 40f, 70f })
                    {
                        Inclinaison.SetValue(joueur, regard);
                        yield return banc.Attendre(0.5f);
                        orientations.Add(Quaternion.Inverse(joueur.transform.rotation) * mainD.rotation);
                    }
                    float tourne = 0f;
                    foreach (var a in orientations) foreach (var b in orientations) tourne = Mathf.Max(tourne, Quaternion.Angle(a, b));
                    banc.Verifier(tourne < 10f, $"{type} : la main reste fixe quand on lève ou baisse les yeux (elle tourne de {tourne:F0}° au plus entre 10° et 70°)");
                    Inclinaison.SetValue(joueur, RegardObjets);
                }
                inventaire.Retirer(essai);
                if (essai is Component c && c) Object.Destroy(c.gameObject);
                yield return banc.Attendre(0.3f);
            }

            // La cigarette (neuve) : au repos puis à la bouche (clic gauche maintenu), la main ne doit pas boucher la vue (« la main est
            // énorme ») : place du poignet à l'écran (0 = bas, 1 = haut) et distance à la caméra.
            if (AvecCigarette && inventaire.APlace)
            {
                if (inventaire.EnMain != null) inventaire.Choisir(inventaire.CaseEnMain);   // mains libres
                var cigarette = inventaire.Nouveau(TypeObjet.Cigarette);
                inventaire.Prendre(cigarette);
                Inclinaison.SetValue(joueur, 0f);
                yield return banc.Attendre(1.0f);
                var poignetD = corps.Animateur.GetBoneTransform(HumanBodyBones.RightHand);
                foreach (var (nom, bouche) in new[] { ("cigarette_repos", false), ("cigarette_bouche", true) })
                {
                    if (bouche) UnityEngine.InputSystem.InputSystem.QueueStateEvent(Mouse.current, new UnityEngine.InputSystem.LowLevel.MouseState().WithButton(UnityEngine.InputSystem.LowLevel.MouseButton.Left, true));
                    // Pendant le trajet (« la main et la cigarette disparaissent par moments ») : à chaque image, le point le plus proche de la
                    // caméra (main et cigarette) et si le corps est encore dessiné par la caméra du joueur (boîte du maillage dans le champ).
                    var peauxCorps = corps.Animateur.GetComponentsInChildren<SkinnedMeshRenderer>().Where(r => r.shadowCastingMode != UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly && r.name.Contains("Torso")).ToArray();
                    var plans = GeometryUtility.CalculateFrustumPlanes(camJ);
                    var cigRendu = ((Component)cigarette).GetComponentsInChildren<MeshRenderer>().FirstOrDefault(r => r.enabled);
                    float procheTrajet = float.MaxValue;
                    int imagesCachees = 0, images = 0;
                    for (float fin = banc.Temps + 1.8f; banc.Temps < fin;)   // la main arrivée (à 1,2 s, elle montait encore : mesure faussée)
                    {
                        yield return null;
                        images++;
                        foreach (var b in new[] { HumanBodyBones.RightHand, HumanBodyBones.RightIndexDistal, HumanBodyBones.RightThumbDistal })
                            procheTrajet = Mathf.Min(procheTrajet, camJ.transform.InverseTransformPoint(corps.Animateur.GetBoneTransform(b).position).z);
                        if (cigRendu) procheTrajet = Mathf.Min(procheTrajet, camJ.transform.InverseTransformPoint(cigRendu.bounds.center).z);
                        bool mainALEcran = camJ.WorldToViewportPoint(poignetD.position) is var vp && vp.z > 0f && vp.x > 0f && vp.x < 1f && vp.y > 0f && vp.y < 1f;
                        if (mainALEcran && peauxCorps.Length > 0 && !peauxCorps.Any(r => GeometryUtility.TestPlanesAABB(plans, r.bounds))) imagesCachees++;
                    }
                    banc.Note($"{nom} : pendant le trajet, point le plus proche de la caméra {procheTrajet * 100f:F1} cm ; corps hors champ (donc pas dessiné) alors que la main est à l'écran : {imagesCachees}/{images} images");
                    banc.Verifier(procheTrajet > camJ.nearClipPlane + 0.01f && imagesCachees == 0,
                                  $"{nom} : rien ne disparaît pendant le geste (point le plus proche {procheTrajet * 100f:F1} cm, corps non dessiné {imagesCachees}/{images} images)");
                    // Le plus haut point de la main à l'écran (poignet, bases et bouts des doigts) : il doit rester dans le bas de l'image.
                    var points = new[] { HumanBodyBones.RightHand, HumanBodyBones.RightIndexProximal, HumanBodyBones.RightIndexDistal,
                                         HumanBodyBones.RightMiddleProximal, HumanBodyBones.RightMiddleDistal, HumanBodyBones.RightThumbDistal }
                        .Select(corps.Animateur.GetBoneTransform).Where(t => t).ToArray();
                    float haut = points.Max(t => camJ.WorldToViewportPoint(t.position) is var v && v.z > 0f ? v.y : -1f);
                    banc.Note($"{nom} : " + string.Join(", ", points.Select(t => $"{t.name} {camJ.WorldToViewportPoint(t.position):F2} / {camJ.transform.InverseTransformPoint(t.position):F2}")));
                    float distance = (poignetD.position - camJ.transform.position).magnitude;
                    banc.Mesurer($"{nom}_main_haut_ecran", haut);
                    vue.transform.SetPositionAndRotation(camJ.transform.position, camJ.transform.rotation);
                    banc.Capturer(nom, 400, 225);
                    banc.Verifier(haut < 0.3f,
                                  $"{nom} : la main reste dans le bas de l'écran (son point le plus haut à {haut:F2} de la hauteur ; poignet à {distance:F2} m de la caméra, à {corps.ErreurPoignetDroit * 100f:F1} cm de sa prise)");
                    if (bouche)
                    {
                        // En fumant : la main ne traverse pas la caméra (aucun point plus près que le plan de coupe + 2 cm), et elle se voit.
                        float plusPres = points.Min(t => camJ.transform.InverseTransformPoint(t.position).z);
                        bool visible = points.Any(t => camJ.WorldToViewportPoint(t.position) is var v && v.z > camJ.nearClipPlane && v.x > 0f && v.x < 1f && v.y > 0f && v.y < 1f);
                        banc.Mesurer("cigarette_bouche_main_plus_pres", plusPres);
                        banc.Verifier(plusPres > camJ.nearClipPlane + 0.02f && visible,
                                      $"en fumant, la main ne traverse pas la caméra (point le plus proche à {plusPres * 100f:F1} cm, plan de coupe {camJ.nearClipPlane * 100f:F0} cm) et se voit ({visible})");
                        // La cigarette se voit, AU-DESSUS de la main (pas cachée par elle) : le haut de sa boîte à l'écran, et le plus haut des doigts.
                        var rendusCig = ((Component)cigarette).GetComponentsInChildren<MeshRenderer>().Where(r => r.enabled).ToArray();
                        var boiteCig = rendusCig[0].bounds;
                        foreach (var r in rendusCig) boiteCig.Encapsulate(r.bounds);
                        Vector3 cigHaut = camJ.WorldToViewportPoint(new Vector3(boiteCig.center.x, boiteCig.max.y, boiteCig.center.z));
                        Vector3 cigCentre = camJ.WorldToViewportPoint(boiteCig.center);
                        banc.Verifier(cigHaut.z > camJ.nearClipPlane && cigHaut.y > 0f && cigHaut.y < 1f && cigHaut.x > 0f && cigHaut.x < 1f && cigHaut.y > haut + 0.02f,
                                      $"en fumant, la cigarette se voit au-dessus de la main (haut de la cigarette à {cigHaut.y:F2} de la hauteur, centre à ({cigCentre.x:F2} ; {cigCentre.y:F2}), haut de la main à {haut:F2})");
                    }
                }
                UnityEngine.InputSystem.InputSystem.QueueStateEvent(Mouse.current, new UnityEngine.InputSystem.LowLevel.MouseState().WithButton(UnityEngine.InputSystem.LowLevel.MouseButton.Left, false));
                yield return banc.Attendre(0.5f);
                inventaire.Retirer(cigarette);
                if (cigarette is Component cig && cig) Object.Destroy(cig.gameObject);
            }

            // Une poule neuve (pas une de la partie) dans les bras : deux mains, et elle ne doit pas boucher la vue.
            if (!AvecPoule) yield break;
            if (inventaire.EnMain != null) inventaire.Choisir(inventaire.CaseEnMain);   // mains libres
            yield return banc.Attendre(0.3f);
            var pouleObjet = banc.Poser("Poule", o + new Vector3(0.5f, 0.05f, 1.2f));
            var poule = pouleObjet.GetComponent<Poule>();
            yield return banc.Attendre(0.5f);
            poule.Interagir(joueur.GetComponent<Mains>());
            Inclinaison.SetValue(joueur, 0f);
            yield return banc.Attendre(0.8f);
            float pirePoule = 0f;
            for (float t = banc.Temps + 0.6f; banc.Temps < t;)
            {
                pirePoule = Mathf.Max(pirePoule, corps.ErreurPoignetDroit, corps.ErreurPoignetGauche);
                yield return null;
            }
            vue.transform.SetPositionAndRotation(camJ.transform.position, camJ.transform.rotation);
            banc.Capturer("poule_regard_devant", 400, 225);
            Inclinaison.SetValue(joueur, 35f);
            yield return banc.Attendre(0.5f);
            vue.transform.SetPositionAndRotation(camJ.transform.position, camJ.transform.rotation);
            banc.Capturer("poule_regard_bas", 400, 225);
            var centre = camJ.transform.InverseTransformPoint(pouleObjet.transform.position);
            var mainsJ = joueur.GetComponent<Mains>();
            var rendusPoule = pouleObjet.GetComponentsInChildren<Renderer>().Where(r => r.enabled).ToArray();
            var boitePoule = rendusPoule[0].bounds;
            foreach (var r in rendusPoule) boitePoule.Encapsulate(r.bounds);
            banc.Note($"poule : point de tenue {mainsJ.PointDeTenue.localPosition:F2}, poule (pivot) {pouleObjet.transform.localPosition:F2} sous {pouleObjet.transform.parent.name}, " +
                      $"boîte (caméra) bas {camJ.transform.InverseTransformPoint(boitePoule.min):F2} haut {camJ.transform.InverseTransformPoint(boitePoule.max):F2}, " +
                      $"rendus {string.Join(", ", rendusPoule.Select(r => r.name))}");
            banc.Verifier(pirePoule < 0.03f, $"poule dans les bras : les deux poignets sur elle (au pire à {pirePoule * 100f:F1} cm), à {centre.z:F2} m devant et {-centre.y:F2} m sous les yeux");
            poule.Poser(joueur.transform);
        }
    }

    // Les scénarios ciblés : un objet à la fois.
    public class JoueurLasso : JoueurObjets
    {
        public override string Description => "le lasso en main : poignet sur la prise dans toutes les allures, bras qui ne se tord pas en tournant";
        protected override bool AvecTousLesObjets => false;
        protected override bool AvecCigarette => false;
        protected override bool AvecPoule => false;
    }

    public class JoueurSeau : JoueurObjets
    {
        public override string Description => "le seau et la bonbonne tenus par l'anse, pendus le long de la jambe : la main dessus";
        protected override bool AvecLasso => false;
        protected override bool AvecCigarette => false;
        protected override bool AvecPoule => false;
        protected override TypeObjet[] ObjetsTestes => new[] { TypeObjet.Seau, TypeObjet.Bonbonne };
        protected override float RegardObjets => 50f;   // on les voit en baissant les yeux
        protected override bool MesurerMainFixe => true;
    }

    public class JoueurCigarette : JoueurObjets
    {
        public override string Description => "la cigarette : au repos et en fumant, la main et la cigarette se voient, rien ne traverse la caméra";
        protected override bool AvecLasso => false;
        protected override bool AvecTousLesObjets => false;
        protected override bool AvecPoule => false;
    }

    public class JoueurPoule : JoueurObjets
    {
        public override string Description => "la poule dans les bras : deux mains sur elle, elle ne bouche pas la vue";
        protected override bool AvecLasso => false;
        protected override bool AvecTousLesObjets => false;
        protected override bool AvecCigarette => false;
    }
}
#endif
