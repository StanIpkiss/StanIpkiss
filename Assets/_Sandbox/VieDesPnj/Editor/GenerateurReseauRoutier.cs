using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ranch.Editeur
{
    // Étape 1 des PNJ en voiture (2026-11-16) : le RÉSEAU ROUTIER lisible en jeu (ReseauRoutier), fait depuis le tracé qui pose les rubans
    // de route (ReseauKit : les routes coupées à chaque carrefour), et les PLACES DE PARKING :
    //  - Rue : le long des trottoirs des rues larges (Beckwood : chaussée de plus de 10 m), une place tous les 6,5 m, pas à moins de 14 m
    //    d'un carrefour, seulement là où rien ne gêne (un réverbère, un arbre…) ;
    //  - Parking : entre deux lignes peintes (« LigneParking » : école, église, arène), le nez vers le fond de la place ;
    //  - Allée : l'allée du garage de chaque maison (là où étaient les voitures de décor), le nez vers le garage.
    // « Ranch > PNJ > Circulation : générer le réseau routier » (CartePrincipale ouverte) : écrit Resources/ReseauRoutier.asset (refait à
    // chaque fois : ce sont des données calculées) ; rien dans la scène. À voir : « Ranch > PNJ > Circulation : voir le réseau routier ».
    public static partial class ConstructeurScene
    {
        const string CheminReseau = "Assets/_Sandbox/VieDesPnj/Resources/" + ReseauRoutier.NomRessource + ".asset";
        const float PasAxeReseau = 2f, EcartPlacesRue = 6.5f, MargeCarrefourPlaces = 14f, DemiChausseeRueLarge = 5f;
        static readonly Vector3 TaillePlaceVoiture = new Vector3(2.2f, 1.6f, 5.2f);

        [OutilRanch("Ranch/PNJ/Circulation : générer le réseau routier")]
        public static void GenererReseauRoutier()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogError("Circulation : sortir du mode Play d'abord."); return; }
            if (EditorSceneManager.GetActiveScene().name != "CartePrincipale") { Debug.LogError("Circulation : ouvrir la scène CartePrincipale d'abord."); return; }
            var terrain = Terrain.activeTerrain;
            if (!terrain) { Debug.LogError("Circulation : pas de terrain dans la scène."); return; }

            var k = new ContexteKit { terrain = terrain, te = PrefabTuileKit("RouteT", "Road_T") };
            k.coteT = Mathf.Sign(BoiteTuileKit(k.te).center.z);
            var voies = ReseauKit(k, out var noeudsKit);
            // les carrefours comme la pose des routes les voit (T, carrefour) : chaque branche sait où la route recommence, au bord de la
            // tuile, là où est peinte la BANDE D'ARRÊT (2026-11-16, Benjamin : « il doit s'arrêter au stop, la bande blanche au sol »)
            foreach (var n in noeudsKit) ClasserNoeudKit(k, n);
            // LE TRACÉ DE LA CHAUSSÉE PEINTE (2026-11-16, Benjamin : « il a du mal à suivre la route, notamment les virages ; pourquoi le
            // tracé est mal fait ? » : avant, les points de passage bruts reliés en lignes droites ; la route posée, elle, est ARRONDIE
            // et les routes qui se suivent à un coude ne font qu'une) : la même chaîne que la pose des routes (PoserRoutesKit) :
            // fusion des routes qui se suivent, hauteur des nœuds, puis le profil de chaque route (ProfilDeVoieKit : le tracé arrondi,
            // raccordé tout droit au bras de chaque tuile de carrefour). Le tronçon va du milieu du nœud a au milieu du nœud b : le bout
            // entre le milieu et le bord de la tuile est la ligne droite du bras.
            FusionnerVoiesKit(voies, noeudsKit);
            foreach (var n in noeudsKit) n.hauteur = HauteurNoeudKit(p => SolKit(k, p), n.position);
            var reseau = ScriptableObject.CreateInstance<ReseauRoutier>();
            var index = new Dictionary<NoeudKit, int>();
            foreach (var n in noeudsKit)
            {
                index[n] = reseau.noeuds.Count;
                reseau.noeuds.Add(new ReseauRoutier.Noeud { position = AuSolRoute(k, n.position) });
            }
            int arrondies = 0, brutes = 0;
            foreach (var voie in voies)
            {
                var chemin = new CheminKit();
                var profil = ProfilDeVoieKit(voie, p => SolKit(k, p));
                if (profil != null && profil.chemin.Total > 1f)
                {
                    chemin.Ajouter(voie.debut.position);
                    foreach (var p in profil.chemin.points) chemin.Ajouter(p);
                    chemin.Ajouter(voie.fin.position);
                    arrondies++;
                }
                else
                {
                    foreach (var p in voie.points) chemin.Ajouter(p);
                    brutes++;
                }
                if (chemin.Total < 1f) continue;
                var t = new ReseauRoutier.Troncon { a = index[voie.debut], b = index[voie.fin], demiChaussee = voie.ha, longueur = chemin.Total };
                // au bout d'un T ou d'un carrefour : la bande d'arrêt, au bord de la tuile ; ailleurs (coude, bout de route) : rien
                t.stopA = voie.debut.genre != null && voie.brasDebut.retrait > 0.5f;
                t.stopB = voie.fin.genre != null && voie.brasFin.retrait > 0.5f;
                t.retraitA = t.stopA ? voie.brasDebut.retrait : 1f;
                t.retraitB = t.stopB ? voie.brasFin.retrait : 1f;
                int pas = Mathf.Max(1, Mathf.CeilToInt(chemin.Total / PasAxeReseau));
                for (int i = 0; i <= pas; i++) t.axe.Add(AuSolRoute(k, chemin.Au(chemin.Total * i / pas)));
                int numero = reseau.troncons.Count;
                reseau.troncons.Add(t);
                reseau.noeuds[t.a].troncons.Add(numero);
                if (t.b != t.a) reseau.noeuds[t.b].troncons.Add(numero);
            }
            Debug.Log($"Circulation : tracé des routes : {arrondies} routes sur la courbe de la chaussée posée, {brutes} trop courtes (tracé brut).");

            // Pas de places le long des rues (2026-11-16, Benjamin : « tu ne peux pas te garer devant une boutique ; il faut trouver une place
            // comme ici » — un vrai parking peint) : seulement les parkings et les allées.
            int rue = 0, parking = PlacesDeParking(reseau), allees = PlacesDAllees(reseau);

            Directory.CreateDirectory(Path.GetDirectoryName(CheminReseau));
            var ancien = AssetDatabase.LoadAssetAtPath<ReseauRoutier>(CheminReseau);
            if (ancien)
            {
                // ses réglages (largeur de voie, trottoir, coûts à pied) sont gardés : seules les données calculées sont refaites
                reseau.changementVoie = ancien.changementVoie;
                reseau.elargirVirageDroite = ancien.elargirVirageDroite;
                reseau.largeurTrottoir = ancien.largeurTrottoir;
                reseau.coutChaussee = ancien.coutChaussee;
                reseau.coutAilleurs = ancien.coutAilleurs;
                EditorUtility.CopySerialized(reseau, ancien);
                ancien.Invalider();
                EditorUtility.SetDirty(ancien);
                Object.DestroyImmediate(reseau);
            }
            else AssetDatabase.CreateAsset(reseau, CheminReseau);
            AssetDatabase.SaveAssets();
            var fait = AssetDatabase.LoadAssetAtPath<ReseauRoutier>(CheminReseau);
            int stops = 0;
            foreach (var t in fait.troncons) stops += (t.stopA ? 1 : 0) + (t.stopB ? 1 : 0);
            Debug.Log($"Circulation : réseau routier écrit ({CheminReseau}) : {fait.noeuds.Count} nœuds, {fait.troncons.Count} tronçons, {stops} bandes d'arrêt ; "
                      + $"places de parking : {rue} le long des trottoirs, {parking} sur les parkings, {allees} dans les allées. "
                      + "À voir : « Ranch > PNJ > Circulation : voir le réseau routier ».");
            SceneView.RepaintAll();
        }

        // Le dessus de la chaussée : la route elle-même si elle a ses collisions, sinon le terrain + 6 cm (comme la pose des rubans).
        static Vector3 AuSolRoute(ContexteKit k, Vector2 p)
        {
            // (2026-11-16, capture de Benjamin : des voies qui partaient droit vers le ciel : RaycastAll ne rend pas les impacts dans
            // l'ordre, le premier « sol » trouvé pouvait être n'importe lequel) : la route la plus proche du terrain, à moins de 8 m de lui
            // (2026-11-16 bis, « le debug des routes est dans le ciel » : la hauteur venait du terrain ACTIF d'Unity seulement ; avec
            // plusieurs terrains, elle était fausse ailleurs) : un rayon de très haut voit tous les sols ; le terrain touché (n'importe
            // lequel) sert de repère, la route la plus proche de lui (à moins de 8 m) est prise, sinon le terrain + 6 cm
            var impacts = Physics.RaycastAll(new Vector3(p.x, 3000f, p.y), Vector3.down, 6000f, ~0, QueryTriggerInteraction.Ignore);
            float? terrain = null;
            foreach (var impact in impacts)
                if (impact.collider is TerrainCollider && (terrain == null || impact.point.y > terrain.Value)) terrain = impact.point.y;
            float repere = terrain ?? SolKit(k, p);
            Vector3 meilleur = new Vector3(p.x, repere + SurfaceSurSolKit, p.y);
            float ecart = 8f;
            foreach (var impact in impacts)
            {
                if (!impact.collider.GetComponent<SolMarchable>()) continue;
                float e = Mathf.Abs(impact.point.y - repere);
                if (e < ecart) { ecart = e; meilleur = impact.point; }
            }
            return meilleur;
        }

        // Une voiture tient-elle là (rien de solide, à part le sol) ?
        static bool PlaceLibreVoiture(Vector3 position, Quaternion rotation)
        {
            var centre = position + Vector3.up * (TaillePlaceVoiture.y / 2f + 0.25f);
            foreach (var c in Physics.OverlapBox(centre, TaillePlaceVoiture / 2f, rotation, ~0, QueryTriggerInteraction.Ignore))
            {
                if (c is TerrainCollider || c.GetComponent<SolMarchable>()) continue;
                return false;
            }
            return true;
        }

        static float Cap(Vector3 direction) => Quaternion.LookRotation(Vector3.ProjectOnPlane(direction, Vector3.up)).eulerAngles.y;

        // Le long des trottoirs des rues larges, des deux côtés, garées dans le sens de la circulation (à droite).
        static int PlacesDeRue(ReseauRoutier reseau)
        {
            int n = 0;
            for (int i = 0; i < reseau.troncons.Count; i++)
            {
                var t = reseau.troncons[i];
                if (t.demiChaussee < DemiChausseeRueLarge) continue;
                foreach (bool versB in new[] { true, false })
                {
                    var axe = new List<Vector3>(t.axe);
                    if (!versB) axe.Reverse();
                    var voie = reseau.VoieDroite(i, versB);
                    float cumul = 0f, prochaine = MargeCarrefourPlaces;
                    for (int s = 0; s + 1 < axe.Count; s++)
                    {
                        Vector3 a = axe[s], b = axe[s + 1];
                        float l = Vector3.ProjectOnPlane(b - a, Vector3.up).magnitude;
                        while (prochaine <= cumul + l && prochaine <= t.longueur - MargeCarrefourPlaces)
                        {
                            float f = (prochaine - cumul) / Mathf.Max(0.001f, l);
                            Vector3 sur = Vector3.Lerp(a, b, f);
                            Vector3 avant = Vector3.ProjectOnPlane(b - a, Vector3.up).normalized;
                            Vector3 droite = new Vector3(avant.z, 0f, -avant.x);
                            Vector3 position = sur + droite * (t.demiChaussee - TaillePlaceVoiture.x / 2f - 0.2f);
                            var rotation = Quaternion.LookRotation(avant);
                            if (PlaceLibreVoiture(position, rotation))
                            {
                                Vector3 acces = sur + droite * reseau.Decalage(t) - avant * 7f;
                                reseau.places.Add(new ReseauRoutier.Place
                                {
                                    genre = ReseauRoutier.GenrePlace.Rue, position = position, cap = Cap(avant), acces = acces, troncon = i, versB = versB,
                                });
                                n++;
                            }
                            prochaine += EcartPlacesRue;
                        }
                        cumul += l;
                    }
                }
            }
            return n;
        }

        // Entre deux lignes peintes d'un parking, le nez vers le fond (à l'opposé de l'allée du parking). Une ligne : un objet « Ligne » ou
        // « LigneParking » (les modèles du Food Mart, du motel, du fast-food, de l'agence Fox l'appellent « Ligne » : ils manquaient avant
        // le 2026-11-16), fine et longue de 3,5 à 10 m, posée sur une dalle « Parking » (les lignes d'un terrain de sport n'y sont pas).
        static int PlacesDeParking(ReseauRoutier reseau)
        {
            var lignes = new List<Transform>();
            var dalles = new List<Renderer>();
            foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
            {
                if (t.name == "LigneParking" || t.name == "Ligne")
                {
                    var taille = t.lossyScale;
                    float longue = Mathf.Max(Mathf.Abs(taille.x), Mathf.Abs(taille.z)), fine = Mathf.Min(Mathf.Abs(taille.x), Mathf.Abs(taille.z));
                    if (longue >= 3.5f && longue <= 10f && fine <= 0.3f) lignes.Add(t);
                }
                else if (t.name == "Parking" && t.GetComponent<Renderer>()) dalles.Add(t.GetComponent<Renderer>());
            }
            Vector3 Long(Transform l) => (l.lossyScale.x >= l.lossyScale.z ? l.right : l.forward).normalized;
            int n = 0;
            for (int i = 0; i < lignes.Count; i++)
                for (int j = i + 1; j < lignes.Count; j++)
                {
                    Transform a = lignes[i], b = lignes[j];
                    Vector3 u = Long(a);
                    if (Mathf.Abs(Vector3.Dot(u, Long(b))) < 0.95f) continue;
                    Vector3 ab = Vector3.ProjectOnPlane(b.position - a.position, Vector3.up);
                    float le_long = Mathf.Abs(Vector3.Dot(ab, u)), en_travers = Vector3.ProjectOnPlane(ab, u).magnitude;
                    if (le_long > 1f || en_travers < 2.4f || en_travers > 4.3f) continue;
                    Vector3 milieu = (a.position + b.position) / 2f;
                    Renderer dalle = null;
                    foreach (var d in dalles)
                    {
                        var bo = d.bounds;
                        if (milieu.x >= bo.min.x && milieu.x <= bo.max.x && milieu.z >= bo.min.z && milieu.z <= bo.max.z) { dalle = d; break; }
                    }
                    if (!dalle) continue;
                    // l'allée du parking : du côté du centre de la dalle ; le nez de la voiture à l'opposé
                    float cote = Mathf.Sign(Vector3.Dot(dalle.bounds.center - milieu, u));
                    if (cote == 0f) cote = 1f;
                    Vector3 nez = -cote * u;
                    var position = new Vector3(milieu.x, dalle.bounds.max.y, milieu.z);
                    if (!PlaceLibreVoiture(position, Quaternion.LookRotation(nez))) continue;
                    var acces = position - nez * 7.5f;
                    reseau.PlusProche(acces, out int troncon, out _, out float sAcces, out Vector3 surAxe);
                    // le sens dont la voie de droite est du côté du parking (2026-11-16 : avec « versB = true » partout, la voiture
                    // traversait l'autre voie pour entrer quand le parking était à gauche)
                    reseau.SurAxe(troncon, sAcces, out var dirAxe);
                    bool versB = Vector3.Dot(new Vector3(dirAxe.z, 0f, -dirAxe.x), acces - surAxe) > 0f;
                    reseau.places.Add(new ReseauRoutier.Place
                    {
                        genre = ReseauRoutier.GenrePlace.Parking, position = position, cap = Cap(nez), acces = acces, troncon = troncon, versB = versB,
                    });
                    n++;
                }
            return n;
        }

        // L'allée du garage de chaque maison (lot : (5, 0, 6,8)), le nez vers le garage ; l'accès sur la voie qui passe du côté de la maison.
        static int PlacesDAllees(ReseauRoutier reseau)
        {
            var lots = QuartierResidentiel.Lots();
            int n = 0;
            for (int i = 0; i < lots.Count; i++)
            {
                var lot = lots[i];
                var position = QuartierResidentiel.AuSol(lot.TransformPoint(new Vector3(5f, 0f, 6.8f)), lot.position.y);
                var devant = lot.TransformPoint(new Vector3(5f, 0f, 15f));
                if (!reseau.PlusProche(devant, out int troncon, out _, out _, out Vector3 surAxe)) continue;
                var t = reseau.troncons[troncon];
                // le sens dont la droite est du côté de la maison
                int k = 0;
                float meilleur = float.MaxValue;
                for (int p = 0; p < t.axe.Count; p++) { float d = (t.axe[p] - surAxe).sqrMagnitude; if (d < meilleur) { meilleur = d; k = p; } }
                Vector3 avant = Vector3.ProjectOnPlane(t.axe[Mathf.Min(k + 1, t.axe.Count - 1)] - t.axe[Mathf.Max(k - 1, 0)], Vector3.up).normalized;
                Vector3 droite = new Vector3(avant.z, 0f, -avant.x);
                bool versB = Vector3.Dot(droite, lot.position - surAxe) > 0f;
                Vector3 droiteSens = versB ? droite : -droite;
                reseau.places.Add(new ReseauRoutier.Place
                {
                    genre = ReseauRoutier.GenrePlace.Allee, position = position, cap = Cap(-lot.forward),
                    acces = surAxe + droiteSens * reseau.Decalage(t), troncon = troncon, versB = versB, lot = i,
                });
                n++;
            }
            return n;
        }
    }
}
