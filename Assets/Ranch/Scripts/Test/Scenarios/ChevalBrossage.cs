#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Ranch.Tests
{
    // Le mini-jeu du brossage (Brosse, LavageCheval en mode brosse, PelageModele) sur le cheval animé, feutré partout :
    //  - CADRAGE de chaque partie (encolure, dos vu d'en haut, flanc, croupe) : part des mèches de la zone (du côté brossé) dans le champ, taille
    //    et centre de la zone à l'écran (5 %-95 % des racines), écart entre le point frotté et la vraie peau sur une grille de la partie ;
    //  - EFFACEMENT (sur le flanc) : un passage de brosse le long du flanc ; les mèches couchées sont toutes sous le passage, aucune mèche oubliée
    //    sous la brosse, l'animation finit, des brins s'envolent ;
    //  - SON : la brosse frotte quand elle bouge (clic tenu), se tait immobile ou sans clic.
    // Joué dans BacASable (le joueur est nécessaire), dans l'arène d'essai, avec un cheval neuf (pas celui de la partie).
    public class ChevalBrossage : Scenario
    {
        public override string Description => "brossage : cadrage de chaque partie, brosse sur la peau, mèches couchées sous la brosse seulement, brins, son";
        public override float DureeMax => 90f;

        const BindingFlags Prive = BindingFlags.Instance | BindingFlags.NonPublic;
        static readonly System.Type L = typeof(LavageCheval), M = typeof(MiniJeu);
        static T Lire<T>(object o, System.Type t, string champ) => (T)t.GetField(champ, Prive).GetValue(o);
        static void Ecrire(object o, System.Type t, string champ, object valeur) => t.GetField(champ, Prive).SetValue(o, valeur);

        static void Clic(bool enfonce) =>
            InputSystem.QueueStateEvent(Mouse.current, new MouseState().WithButton(MouseButton.Left, enfonce));

        public override IEnumerator Jouer(Banc banc)
        {
            yield return banc.ChargerScene("Assets/Ranch/Scenes/BacASable.unity");
            var o = Banc.Arene;
            banc.Sol(300f, o);
            var joueur = Joueur.Actuel;
            banc.Verifier(joueur, "la scène a un joueur");
            if (!joueur) yield break;
            var mains = joueur.GetComponent<Mains>();
            var inventaire = joueur.GetComponent<InventaireJoueur>();
            var camJ = joueur.GetComponentInChildren<Camera>();
            var cc = joueur.GetComponent<CharacterController>();
            cc.enabled = false;
            joueur.transform.SetPositionAndRotation(o + new Vector3(-2.2f, 0f, 0f), Quaternion.Euler(0f, 90f, 0f));
            cc.enabled = true;

            // Un cheval neuf, débourré (le composant de débourrage dépend de la partie : retiré), propre, feutré partout.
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
            // PelageModele : sur le prefab si la migration est passée, sinon c'est la brosse qui le pose au lancement (on teste ce chemin-là tel quel).
            banc.Note($"PelageModele sur le prefab : {(objet.GetComponentInChildren<PelageModele>() ? "oui" : "non (la brosse doit le poser)")}");
            yield return banc.Attendre(0.5f);
            banc.Verifier(!pelage.TropSale, "le cheval neuf est assez propre pour être brossé");

            // La brosse en main.
            var brosse = banc.Poser("Brosse", o + new Vector3(-1.6f, 0.05f, 0.5f)).GetComponent<Brosse>();
            brosse.Interagir(mains);
            yield return null;
            int caseBrosse = -1;
            for (int i = 0; i < inventaire.Cases.Count; i++) if (ReferenceEquals(inventaire.Cases[i], brosse)) caseBrosse = i;
            if (caseBrosse >= 0 && inventaire.CaseEnMain != caseBrosse) inventaire.Choisir(caseBrosse);
            yield return banc.Attendre(0.6f);
            banc.Verifier(inventaire.EnMain is Brosse, "la brosse est en main");
            if (!(inventaire.EnMain is Brosse)) yield break;

            var vue = banc.Camera("vue_joueur", Vector3.zero, Vector3.forward, camJ.fieldOfView);
            vue.nearClipPlane = camJ.nearClipPlane;
            vue.cullingMask = camJ.cullingMask;
            void Photo(string nom)
            {
                vue.fieldOfView = camJ.fieldOfView;
                vue.transform.SetPositionAndRotation(camJ.transform.position, camJ.transform.rotation);
                banc.Capturer(nom, 400, 225);
            }

            brosse.Brosser(cheval, mains);
            var jeu = (LavageCheval)typeof(Brosse).GetField("brossage", Prive).GetValue(brosse);
            banc.Verifier(jeu && mains.MiniJeuEnCours, "le brossage a commencé");
            if (!jeu) yield break;
            var modele = objet.GetComponentInChildren<PelageModele>();
            banc.Verifier(modele && modele.MechesLisibles, "le brossage a le pelage du modèle (PelageModele, maillage lisible)");
            banc.Verifier(Lire<bool>(jeu, L, "vueJoueur"), "le brossage est en vue du joueur (pas l'ancien cadrage du cheval en cubes)");
            if (!modele) yield break;
            banc.Mesurer("brosse_longueur", brosse.Longueur);
            banc.Verifier(Mathf.Abs(brosse.Longueur - brosse.LongueurMiniJeu) < 0.01f, $"la brosse fait {brosse.Longueur * 100f:F0} cm (voulu {brosse.LongueurMiniJeu * 100f:F0} cm)");
            var repere = (Transform)M.GetProperty("Repere", Prive).GetValue(jeu);
            int[] parties = Lire<int[]>(jeu, L, "parties");
            banc.Note($"parties : {string.Join(", ", parties)} (10 encolure, 11 dos, 12 flanc, 13 croupe) ; mèches par zone (les deux côtés) : " +
                      string.Join(", ", Enumerable.Range(0, Pelage.Zones).Select(z => $"{Pelage.Noms[z]} {modele.MechesDeZone(z).Count}")));
            banc.Verifier(parties.Length == 8, $"tout le cheval : 4 parties de chaque côté ({parties.Length} : {string.Join(", ", parties)})");
            float angleJoueur = Lire<float>(jeu, L, "angle");
            int coteJoueur = angleJoueur < 90f ? -1 : 1;
            // L'autre côté au départ : ses mèches qu'on voit, par zone (elles ne doivent pas bouger pendant qu'on brosse le côté du joueur).
            int[] AutreCoteDebout() => Enumerable.Range(0, Pelage.Zones).Select(z => modele.MechesDeZone(z)
                .Count(m => m.visible && !m.couchee && objet.transform.InverseTransformPoint(m.racine).x * -coteJoueur > 0.05f)).ToArray();   // à 5 cm de la ligne du milieu : celles du poitrail y passent d'un côté à l'autre en respirant
            yield return null;   // PelageModele (posé par la brosse s'il manquait) a lu l'état du poil
            var autreAuDepart = AutreCoteDebout();

            for (int n = 0; n < parties.Length; n++)
            {
                // Le passage au premier côté de l'autre côté : la caméra fait le tour par l'arrière sans entrer dans le cheval ; rien n'a bougé de ce côté.
                if (n == parties.Length / 2)
                {
                    var avant = AutreCoteDebout();
                    banc.Note($"autre côté, mèches visibles debout par zone : au départ {string.Join("/", autreAuDepart)}, après le côté du joueur {string.Join("/", avant)}");
                    banc.Verifier(avant.SequenceEqual(autreAuDepart), "brosser le côté du joueur ne touche pas à l'autre côté");
                    int dedans = 0, images = 0;
                    float plusLoin = 0f;
                    while (!(Lire<int>(jeu, L, "courante") == n && Lire<object>(jeu, L, "etat").ToString() == "Nettoyage") && images < 600)
                    {
                        Vector3 l = objet.transform.InverseTransformPoint(camJ.transform.position);
                        if (Mathf.Abs(l.x) < 0.45f && l.z > -1.6f && l.z < 1.4f && l.y < 1.9f) dedans++;
                        plusLoin = Mathf.Max(plusLoin, new Vector2(l.x, l.z).magnitude);
                        images++;
                        if (images == 20) Photo("changement_de_cote");
                        yield return null;
                    }
                    banc.Verifier(dedans == 0, $"en changeant de côté, la caméra passe par l'arrière sans entrer dans le cheval ({dedans}/{images} images dedans, jusqu'à {plusLoin:F1} m de son centre)");
                }
                yield return banc.AttendreJusqua(() => Lire<int>(jeu, L, "courante") == n && Lire<object>(jeu, L, "etat").ToString() == "Nettoyage", 6f, $"partie {n + 1} prête");
                yield return banc.Attendre(0.7f);   // la caméra a fini de glisser
                int zone = parties[n] % 10;
                bool autre = parties[n] >= 20;
                string nom = new[] { "encolure", "dos", "flanc", "croupe" }[zone] + (autre ? "_autre_cote" : "");
                int cote = zone == Pelage.Dos ? 0 : coteJoueur * (autre ? -1 : 1);

                // La zone à l'écran : ses racines (du côté brossé) projetées dans la vue du joueur.
                var racines = modele.MechesDeZone(zone).Select(m => m.racine)
                    .Where(p => cote == 0 || Mathf.Sign(objet.transform.InverseTransformPoint(p).x) == cote).ToList();
                var ecran = racines.Select(p => camJ.WorldToViewportPoint(p)).ToList();
                float dansChamp = ecran.Count(v => v.z > 0f && v.x >= 0f && v.x <= 1f && v.y >= 0f && v.y <= 1f) / (float)Mathf.Max(1, ecran.Count);
                var xs = ecran.Select(v => v.x).OrderBy(v => v).ToList();
                var ys = ecran.Select(v => v.y).OrderBy(v => v).ToList();
                float Rang(List<float> l, float p) => l.Count == 0 ? 0f : l[Mathf.Clamp(Mathf.RoundToInt(p * (l.Count - 1)), 0, l.Count - 1)];
                float x0 = Rang(xs, 0.05f), x1 = Rang(xs, 0.95f), y0 = Rang(ys, 0.05f), y1 = Rang(ys, 0.95f);
                banc.Mesurer($"{nom}_dans_champ", dansChamp);
                banc.Mesurer($"{nom}_largeur_ecran", x1 - x0);
                banc.Mesurer($"{nom}_hauteur_ecran", y1 - y0);
                banc.Mesurer($"{nom}_decentrage", new Vector2((x0 + x1) * 0.5f - 0.5f, (y0 + y1) * 0.5f - 0.5f).magnitude);
                banc.Note($"{nom} : {racines.Count} mèches du côté brossé, {dansChamp * 100f:F0} % dans le champ ; zone à l'écran x {x0:F2}-{x1:F2}, y {y0:F2}-{y1:F2} ; " +
                          $"caméra à {(camJ.transform.position - racines.Aggregate(Vector3.zero, (a, b) => a + b) / Mathf.Max(1, racines.Count)).magnitude:F2} m du centre des mèches, " +
                          $"regard {camJ.transform.forward:F2}, champ {camJ.fieldOfView:F0}°");

                // Les cases de la partie hors du cheval (faites d'avance : on ne brosse pas le vide), et la brosse au repos : sur la peau ?
                var limD = Lire<Vector2>(jeu, M, "limitesDistance");
                var limH = Lire<Vector2>(jeu, M, "limitesHauteur");
                banc.Mesurer($"{nom}_meches_vues", modele.MechesDeLaPartie);
                banc.Verifier(modele.MechesDeLaPartie > 10, $"{nom} : on voit des mèches à brosser ({modele.MechesDeLaPartie})");
                Vector3 oeil = camJ.transform.position;
                banc.Verifier(jeu.BrosseSurLaPeau, $"{nom} : au début de la partie, la brosse est sur la peau");
                banc.Mesurer($"{nom}_oeil_hauteur", oeil.y - objet.transform.position.y);
                banc.Mesurer($"{nom}_oeil_au_point_vise", Vector3.Distance(oeil, repere.position));
                banc.Verifier(Vector3.Distance(oeil, repere.position) < 1.3f, $"{nom} : la caméra est près du cheval ({Vector3.Distance(oeil, repere.position):F2} m du point visé)");
                banc.Note($"{nom} : {modele.MechesDeLaPartie} mèches vues de l'œil ; œil à {oeil.y - objet.transform.position.y:F2} m du sol, à {Vector3.Distance(oeil, repere.position):F2} m du point visé ; " +
                          $"partie {limD.x:F2}-{limD.y:F2} × {limH.x:F2}-{limH.y:F2} m (plan face à la caméra)");
                Photo($"{n + 1}_{nom}");

                if (zone == Pelage.Flancs && !autre) yield return Passage(banc, jeu, modele, brosse, objet.transform, cote, Photo);

                // La partie finie d'un coup, puis la suivante (la durée d'un vrai brossage : ChevalBrossageDuree).
                L.GetMethod("PartieFinie", Prive).Invoke(jeu, new object[] { parties[n] });
                yield return banc.Attendre(0.2f);
            }
            yield return banc.AttendreJusqua(() => !mains.MiniJeuEnCours, 6f, "le brossage se termine");
            banc.Verifier(pelage.TouteBrossee, "le cheval est brossé partout");
        }

        // Un passage de brosse le long du milieu du flanc (1,6 s), clic tenu, puis immobile, puis sans clic.
        IEnumerator Passage(Banc banc, LavageCheval jeu, PelageModele modele, Brosse brosse, Transform cheval, int cote, System.Action<string> photo)
        {
            var limD = Lire<Vector2>(jeu, M, "limitesDistance");
            var limH = Lire<Vector2>(jeu, M, "limitesHauteur");
            float h = (limH.x + limH.y) * 0.5f;
            var visiblesAvant = modele.MechesDeZone(Pelage.Flancs).Count(m => m.visible);
            var chemin = new List<Vector3>();
            var brins = modele.GetComponentsInChildren<ParticleSystem>(true).FirstOrDefault(p => p.name == "Poussière du brossage");
            float volumeMax = 0f;
            int brinsMax = 0;
            // Une caméra tout près du milieu du passage (on y juge les mèches couchées et les brins), le temps du passage.
            var repere = (Transform)M.GetProperty("Repere", Prive).GetValue(jeu);
            Vector3 milieu = repere.TransformPoint(0f, h, (limD.x + limD.y) * 0.5f);
            if (modele.Contact(repere.TransformPoint(-1.5f, h, (limD.x + limD.y) * 0.5f), repere.right, 4f, out var peauMilieu, out var normaleMilieu)) milieu = peauMilieu;
            else normaleMilieu = -repere.right;
            var proche = banc.Camera("proche", milieu + normaleMilieu * 0.9f + Vector3.up * 0.25f, milieu, 45f);

            // Trois coups de brosse le long du flanc : aller, retour, aller (le son change de variante à chaque demi-tour).
            brosse.VariantesJouees.Clear();
            float hauteurMin = float.MaxValue, hauteurMax = 0f;
            Clic(true);
            float debut = banc.Temps, duree = 2.4f;
            while (banc.Temps < debut + duree)
            {
                float t = (banc.Temps - debut) / duree;
                Ecrire(jeu, M, "distance", Mathf.Lerp(limD.x + 0.05f, limD.y - 0.05f, Mathf.PingPong(t * 3f, 1f)));
                Ecrire(jeu, M, "hauteur", h);
                yield return null;
                if (jeu.EnFrottement) chemin.Add(jeu.PointFrotte);
                volumeMax = Mathf.Max(volumeMax, brosse.VolumeActuel);
                foreach (var s in brosse.GetComponents<AudioSource>())
                    if (s.isPlaying && s.volume > 0.01f) { hauteurMin = Mathf.Min(hauteurMin, s.pitch); hauteurMax = Mathf.Max(hauteurMax, s.pitch); }
                brins = brins ? brins : modele.GetComponentsInChildren<ParticleSystem>(true).FirstOrDefault(p => p.name == "Poussière du brossage");
                if (brins) brinsMax = Mathf.Max(brinsMax, brins.particleCount);
                if (Mathf.Abs(t - 0.5f) < 0.02f) photo("flanc_pendant");
            }
            // Poussée hors du cheval (en bas et au-delà du bout de la partie), clic tenu : la brosse reste sur la peau, au bord.
            int horsPeau = 0, poussees = 0;
            for (float fin = banc.Temps + 0.4f; banc.Temps < fin;)
            {
                Ecrire(jeu, M, "distance", limD.y + 0.6f);
                Ecrire(jeu, M, "hauteur", limH.x - 0.6f);
                yield return null;
                poussees++;
                if (!jeu.EnFrottement) horsPeau++;
                else chemin.Add(jeu.PointFrotte);
            }
            banc.Verifier(horsPeau == 0, $"poussée hors du cheval, la brosse reste sur la peau ({horsPeau}/{poussees} images hors de la peau)");
            // Immobile, clic toujours tenu : la brosse se tait.
            yield return banc.Attendre(0.6f);
            float volumeImmobile = brosse.VolumeActuel;
            Clic(false);
            yield return banc.Attendre(0.4f);
            float volumeSansClic = brosse.VolumeActuel;
            var variantes = brosse.VariantesJouees.ToList();
            int repetees = variantes.Zip(variantes.Skip(1), (a, b) => a == b).Count(x => x);
            banc.Note($"variantes jouées : {string.Join(" → ", variantes)} ({brosse.GetComponents<AudioSource>().Length} voix) ; hauteur jouée de {hauteurMin:F2} à {hauteurMax:F2}");
            banc.Mesurer("passage_hauteur_son_max", hauteurMax);
            banc.Verifier(variantes.Count >= 3 && variantes.Distinct().Count() >= 2 && repetees == 0,
                          $"le son change de variante à chaque coup de brosse ({variantes.Count} sons pour 3 coups, {variantes.Distinct().Count()} différents, {repetees} répétés d'affilée)");
            photo("flanc_apres");
            Object.Destroy(proche.gameObject);

            float rayon = brosse.RayonPoils;
            var meches = modele.MechesDeZone(Pelage.Flancs).Where(m => Mathf.Sign(cheval.InverseTransformPoint(m.racine).x) == cote).ToList();
            // La règle du jeu : est brossé ce qui est sous la brosse À L'ÉCRAN (à `rayon` du regard de l'œil vers le point frotté, à moins de 2 × `rayon`
            // en profondeur). Distance d'une racine au passage, dans ce sens-là.
            Vector3 oeil = Joueur.Actuel.GetComponentInChildren<Camera>().transform.position;
            float DistanceAuChemin(Vector3 p)
            {
                float d = float.MaxValue;
                foreach (var a in chemin)
                {
                    Vector3 regard = (a - oeil).normalized, ecart = p - a;
                    float profondeur = Vector3.Dot(ecart, regard);
                    if (Mathf.Abs(profondeur) > 2f * rayon) continue;
                    d = Mathf.Min(d, (ecart - regard * profondeur).magnitude);
                }
                return d;
            }
            int couchees = meches.Count(m => m.couchee);
            float pireCouchee = meches.Where(m => m.couchee).Select(m => DistanceAuChemin(m.racine)).DefaultIfEmpty(0f).Max();
            int oubliees = meches.Count(m => !m.couchee && DistanceAuChemin(m.racine) < rayon - 0.02f);
            int sousLePassage = meches.Count(m => DistanceAuChemin(m.racine) < rayon - 0.02f);
            banc.Mesurer("passage_points_frottes", chemin.Count);
            banc.Mesurer("passage_meches_couchees", couchees);
            banc.Mesurer("passage_pire_couchee_au_chemin", pireCouchee);
            banc.Mesurer("passage_oubliees_sous_brosse", oubliees);
            banc.Mesurer("passage_volume_max", volumeMax);
            banc.Mesurer("passage_volume_immobile", volumeImmobile);
            banc.Mesurer("passage_volume_sans_clic", volumeSansClic);
            banc.Mesurer("passage_brins_max", brinsMax);
            banc.Note($"passage : {chemin.Count} points frottés, {couchees} mèches couchées sur {meches.Count} du côté brossé ({sousLePassage} sous le passage), " +
                      $"la plus loin à {pireCouchee * 100f:F0} cm du chemin (rayon {rayon * 100f:F0} cm), {oubliees} oubliées sous la brosse ; mèches visibles avant {visiblesAvant} ; " +
                      $"{modele.MechesEnCours} encore en train de se coucher ; bouffées de poussière en l'air au plus {brinsMax} ; volume {volumeMax:F2} en frottant, {volumeImmobile:F2} immobile, {volumeSansClic:F2} sans clic");
            banc.Verifier(chemin.Count > 10, $"la brosse frotte la peau pendant le passage ({chemin.Count} points)");
            banc.Verifier(couchees > 0 && pireCouchee <= rayon + 0.01f, $"les mèches couchées sont sous le passage ({couchees}, la plus loin à {pireCouchee * 100f:F0} cm)");
            banc.Verifier(oubliees == 0, $"aucune mèche oubliée sous la brosse ({oubliees} sur {sousLePassage})");
            // Les autres pelages (allégé) : sans LODGroup, ils sont dessinés par-dessus le complet ; leurs mèches doivent partir au même endroit, tout de suite.
            var autres = modele.MechesDesAutresPelages(Pelage.Flancs).Where(m => Mathf.Sign(cheval.InverseTransformPoint(m.racine).x) == cote).ToList();
            var lodRendu = cheval.GetComponentsInChildren<SkinnedMeshRenderer>().FirstOrDefault(r => r.name == "Pelage_LOD1");
            int autresSous = autres.Count(m => DistanceAuChemin(m.racine) < rayon - 0.02f), autresOubliees = autres.Count(m => !m.couchee && DistanceAuChemin(m.racine) < rayon - 0.02f);
            banc.Note($"pelage allégé : {autres.Count} mèches du côté brossé, {autresSous} sous le passage, {autresOubliees} restées debout ; dessiné : {(lodRendu && lodRendu.isVisible ? "oui" : "non")} ; LODGroup : {(cheval.GetComponentInChildren<LODGroup>() ? "oui" : "non")}");
            banc.Verifier(autres.Count == 0 || (autresSous > 0 && autresOubliees == 0), $"pelage allégé : aucune mèche debout sous la brosse ({autresOubliees} sur {autresSous})");
            banc.Verifier(couchees < meches.Count, "les mèches loin du passage restent debout");
            banc.Verifier(modele.MechesEnCours == 0, "les mèches touchées ont fini de se coucher");
            banc.Verifier(brinsMax > 0, $"un peu de poussière monte ({brinsMax} bouffées en l'air au plus)");
            banc.Mesurer("passage_sommets_corps_brosses", modele.SommetsCorpsBrosses);
            banc.Verifier(modele.AlphaCorpsOrigine.x > 0.99f, $"les couleurs du corps du FBX ont un alpha de 1 (de {modele.AlphaCorpsOrigine.x:F2} à {modele.AlphaCorpsOrigine.y:F2}) : les nuances non brossées s'affichent");
            banc.Verifier(modele.SommetsCorpsBrosses > 0, $"le corps reprend sa robe sous la brosse ({modele.SommetsCorpsBrosses} sommets)");
            banc.Verifier(volumeMax > 0.15f && volumeImmobile < 0.05f && volumeSansClic < 0.02f,
                          $"la brosse frotte en bougeant ({volumeMax:F2}), se tait immobile ({volumeImmobile:F2}) et sans clic ({volumeSansClic:F2})");
        }
    }
}
#endif
