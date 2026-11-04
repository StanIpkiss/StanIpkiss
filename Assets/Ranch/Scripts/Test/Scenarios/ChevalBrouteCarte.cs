#if UNITY_EDITOR
using System.Collections;
using System.Reflection;
using UnityEngine;

namespace Ranch.Tests
{
    // L'herbe de la carte se broute et repousse (2026-10-28) : un terrain d'essai couvert de brins (40 × 40 m, cases de 0,5 m), un cheval affamé.
    //  1. il broute une bouchée devant lui, à la vitesse de l'herbe (`partHerbe`) ;
    //  2. la bouchée finie, ses brins disparaissent (part d'herbe ~0, détails à 0) et il va à la touffe d'à côté ;
    //  3. repousse progressive (raccourcie à 20 s le temps de l'essai, réglage remis ensuite) : à mi-temps ~moitié, puis entière, brins revenus ;
    //  4. sauvegarde : l'herbe broutée se relit (HerbeTerrain.Sauver / RestaurerBroutage).
    public class ChevalBrouteCarte : Scenario
    {
        public override string Description => "herbe de la carte : le cheval broute une bouchée qui disparaît, va à la suivante, l'herbe repousse peu à peu, se sauve";
        public override float DureeMax => 70f;

        const BindingFlags Prive = BindingFlags.Instance | BindingFlags.NonPublic;
        const int Densite = 8;

        public override IEnumerator Jouer(Banc banc)
        {
            // Le terrain d'essai, couvert de brins partout.
            var donnees = new TerrainData { heightmapResolution = 33, size = new Vector3(40f, 10f, 40f) };
            donnees.SetDetailResolution(80, 16);
            donnees.detailPrototypes = new[]
            {
                new DetailPrototype { prototypeTexture = Texture2D.whiteTexture, renderMode = DetailRenderMode.GrassBillboard, usePrototypeMesh = false,
                                      healthyColor = new Color(0.3f, 0.6f, 0.2f), dryColor = new Color(0.4f, 0.55f, 0.2f), minWidth = 0.2f, maxWidth = 0.3f, minHeight = 0.2f, maxHeight = 0.35f }
            };
            var plein = new int[80, 80];
            for (int j = 0; j < 80; j++) for (int i = 0; i < 80; i++) plein[j, i] = Densite;
            donnees.SetDetailLayer(0, 0, 0, plein);
            var terrainObjet = Terrain.CreateTerrainGameObject(donnees);
            terrainObjet.name = "TerrainEssaiHerbe";
            terrainObjet.transform.SetParent(banc.Monde, false);
            terrainObjet.transform.position = Banc.Arene - new Vector3(20f, 0f, 20f);
            yield return null;

            var objet = banc.Poser("Cheval", Banc.Arene + Vector3.up * 0.05f);
            var cheval = objet.GetComponent<Cheval>();
            var champFaim = typeof(Cheval).GetField("faim", Prive);
            float parSeconde = (float)typeof(Cheval).GetField("faimRegagneeParSeconde", Prive).GetValue(cheval);
            float part = (float)typeof(Cheval).GetField("partHerbe", Prive).GetValue(cheval);
            float duree = (float)typeof(Cheval).GetField("secondesParBouchee", Prive).GetValue(cheval);
            float rayon = (float)typeof(Cheval).GetField("rayonBouchee", Prive).GetValue(cheval);
            float distance = (float)typeof(Cheval).GetField("distanceBouche", Prive).GetValue(cheval);

            var reglages = ReglagesRanch.Charges;
            float joursAvant = reglages ? reglages.joursRepousseHerbeCarte : 1f;
            try
            {
                // 1. Une bouchée.
                yield return banc.Attendre(1f);
                Vector3 bouche = objet.transform.position + Vector3.ProjectOnPlane(objet.transform.forward, Vector3.up).normalized * distance;
                banc.Mesurer("herbe_avant", HerbeTerrain.Herbe(bouche, rayon));
                champFaim.SetValue(cheval, 40f);
                yield return banc.Attendre(1.5f);
                banc.Verifier(cheval.EnTrainDeBrouter, "sur les brins, affamé, il broute");
                // La vitesse, tête en bas seulement (il ne mange que là : ChevalAnimation.TeteBaissee) ; jusqu'à la fin de la bouchée.
                var animation = objet.GetComponent<ChevalAnimation>();
                var champTemps = typeof(Cheval).GetField("tempsBouchee", Prive);
                float gagne = 0f, tempsBas = 0f, faimImage = cheval.Faim, tempsAvant = 0f;
                for (float fin = banc.Temps + 25f; banc.Temps < fin;)
                {
                    yield return null;
                    float tb = (float)champTemps.GetValue(cheval);
                    if (tb < tempsAvant) break;   // la bouchée est finie (une nouvelle commence)
                    tempsAvant = tb;
                    if (animation && animation.TeteBaissee)
                    {
                        gagne += cheval.Faim - faimImage;
                        tempsBas += Time.deltaTime;
                    }
                    faimImage = cheval.Faim;
                }
                float vitesse = gagne / Mathf.Max(0.01f, tempsBas);
                banc.Mesurer("faim_par_seconde_herbe", vitesse);
                banc.Verifier(Mathf.Abs(vitesse - parSeconde * part) < 0.25f * parSeconde * part, $"tête en bas, il regagne {vitesse:F2} points/s (attendu {parSeconde * part:F2})");

                // 2. La bouchée finie : les brins ont disparu, il va plus loin.
                yield return null;
                float reste = HerbeTerrain.Herbe(bouche, rayon * 0.6f);
                banc.Mesurer("herbe_apres_bouchee", reste);
                banc.Verifier(reste < 0.05f, $"la bouchée finie, il ne reste rien à cet endroit ({reste:F2})");
                Vector3 local = bouche - terrainObjet.transform.position;
                int ci = Mathf.FloorToInt(local.x / 0.5f), cj = Mathf.FloorToInt(local.z / 0.5f);
                int brins = donnees.GetDetailLayer(ci, cj, 1, 1, 0)[0, 0];
                banc.Verifier(brins == 0, $"les brins ont disparu ({brins})");
                yield return banc.Attendre(1f);
                banc.Verifier(cheval.EnTrainDeBrouter, "il a encore faim : il broute la touffe d'à côté");

                // 2 bis. Plus d'herbe à portée (pelé sur 2,5 m autour de sa bouche) : il marche jusqu'à la plus proche et y broute.
                Vector3 avant = objet.transform.position;
                HerbeTerrain.Brouter(objet.transform.position + Vector3.ProjectOnPlane(objet.transform.forward, Vector3.up).normalized * distance, 2.5f);
                champFaim.SetValue(cheval, 40f);
                float marche = 0f;
                bool reprise = false;
                // La faim ne monte que tête baissée (animation « Manger ») : jamais pendant qu'il marche ou que sa tête descend.
                var anim = objet.GetComponent<ChevalAnimation>();
                float gainSansManger = 0f, faimAvantImage = cheval.Faim;
                for (float fin = banc.Temps + 20f; banc.Temps < fin && !reprise;)
                {
                    yield return null;
                    if (anim && !anim.TeteBaissee) gainSansManger += Mathf.Max(0f, cheval.Faim - faimAvantImage);
                    faimAvantImage = cheval.Faim;
                    marche = Vector3.ProjectOnPlane(objet.transform.position - avant, Vector3.up).magnitude;
                    reprise = marche > 0.5f && cheval.EnTrainDeBrouter;
                }
                banc.Mesurer("marche_vers_herbe_m", marche);
                banc.Verifier(reprise, $"plus d'herbe à portée : il marche jusqu'à la touffe la plus proche ({marche:F2} m) et y broute");
                // Encore un peu après l'arrivée : le temps que la tête descende (le clip la baisse entre 10 et 21 % de ses 12 s).
                for (float fin = banc.Temps + 4f; banc.Temps < fin && !(anim && anim.TeteBaissee);)
                {
                    yield return null;
                    if (anim && !anim.TeteBaissee) gainSansManger += Mathf.Max(0f, cheval.Faim - faimAvantImage);
                    faimAvantImage = cheval.Faim;
                }
                banc.Mesurer("faim_gagnee_sans_manger", gainSansManger);
                banc.Verifier(anim && gainSansManger < 0.01f, $"en marchant et pendant que la tête descend, la faim ne monte pas ({gainSansManger:F3} point)");
                banc.Verifier(anim && anim.TeteBaissee, "arrivé, la tête baissée (animation Manger)");

                // 2 ter. Une seule touffe autour de lui, sur le côté de sa bouche, puis à côté de son épaule : il doit y aller sans tourner en rond
                // (Benjamin, en jeu : « il tourne en rond, en boucle »). Mesures : le cap total parcouru et le temps avant de brouter de nouveau.
                champFaim.SetValue(cheval, 100f);
                yield return banc.Attendre(0.5f);
                foreach (var (nom, cote, avance) in new[] { ("cote_bouche", 1.3f, distance), ("cote_epaule", 1.1f, 0f) })
                {
                    HerbeTerrain.RestaurerBroutage(null);   // toute l'herbe entière
                    Vector3 devant = Vector3.ProjectOnPlane(objet.transform.forward, Vector3.up).normalized, droite = Vector3.Cross(Vector3.up, devant);
                    Vector3 touffe = objet.transform.position + devant * avance + droite * cote;
                    // tout pelé sur 4 m autour du cheval, sauf la touffe
                    for (float x = -4.5f; x <= 4.5f; x += 0.25f)
                        for (float z = -4.5f; z <= 4.5f; z += 0.25f)
                        {
                            Vector3 p = objet.transform.position + new Vector3(x, 0f, z);
                            if (Vector3.ProjectOnPlane(p - touffe, Vector3.up).magnitude > 0.8f) HerbeTerrain.Brouter(p, 0.3f);
                        }
                    Vector3 boucheIci = objet.transform.position + Vector3.ProjectOnPlane(objet.transform.forward, Vector3.up).normalized * distance;
                    banc.Note($"{nom} : herbe devant sa bouche {HerbeTerrain.Herbe(boucheIci, rayon):F2}, sur la touffe {HerbeTerrain.Herbe(touffe, rayon):F2}");
                    champFaim.SetValue(cheval, 40f);
                    float cap = objet.transform.eulerAngles.y, tourne = 0f, debut = banc.Temps;
                    bool reprend = false;
                    for (float fin = banc.Temps + 20f; banc.Temps < fin && !reprend;)
                    {
                        yield return null;
                        tourne += Mathf.Abs(Mathf.DeltaAngle(cap, objet.transform.eulerAngles.y));
                        cap = objet.transform.eulerAngles.y;
                        reprend = cheval.EnTrainDeBrouter;
                    }
                    // L'endroit qu'il broute (lieuBouchee) par rapport à sa bouche (droit devant, à distanceBouche) : sa tête se baisse là.
                    var lieu = (Vector3)typeof(Cheval).GetField("lieuBouchee", Prive).GetValue(cheval);
                    float ecartBouche = Vector3.ProjectOnPlane(objet.transform.position + Vector3.ProjectOnPlane(objet.transform.forward, Vector3.up).normalized * distance - lieu, Vector3.up).magnitude;
                    banc.Note($"{nom} : broute à {Vector3.ProjectOnPlane(lieu - touffe, Vector3.up).magnitude:F2} m du centre de la touffe");
                    banc.Mesurer($"tour_{nom}_deg", tourne);
                    banc.Mesurer($"duree_{nom}_s", banc.Temps - debut);
                    banc.Verifier(reprend && tourne < 270f && ecartBouche < 0.5f,
                        $"une touffe {nom.Replace('_', ' ')} : il y va sans tourner en rond ({tourne:F0}° de cap en {banc.Temps - debut:F1} s, broute : {reprend}, bouche à {ecartBouche:F2} m de ce qu'il broute)");
                    champFaim.SetValue(cheval, 100f);
                    yield return banc.Attendre(0.5f);
                }
                HerbeTerrain.RestaurerBroutage(null);

                // 4. Sauvegarde (avant la repousse) : relue, la case broutée est toujours broutée ; une partie sans herbe broutée la rend entière.
                champFaim.SetValue(cheval, 100f);   // il arrête de brouter
                HerbeTerrain.Brouter(bouche, rayon);   // la case mesurée, broutée à l'instant
                var sauvee = HerbeTerrain.Sauver();
                banc.Mesurer("cases_sauvees", sauvee.Count);
                // L'âge de la case mesurée (celle de la première bouchée), en minutes de l'horloge de l'herbe.
                float ageSauve = 0f;
                foreach (var c in sauvee)
                    if (c.i == ci && c.j == cj) ageSauve = c.age;
                banc.Note($"case mesurée ({ci}, {cj}) : âge sauvé {ageSauve * 60f:F1} s");
                HerbeTerrain.RestaurerBroutage(null);
                banc.Verifier(HerbeTerrain.Herbe(bouche, rayon * 0.6f) > 0.95f, "une partie sans herbe broutée : l'herbe est entière");
                HerbeTerrain.RestaurerBroutage(sauvee);
                float relue = HerbeTerrain.Herbe(bouche, rayon * 0.6f);
                banc.Verifier(relue < 0.2f && donnees.GetDetailLayer(ci, cj, 1, 1, 0)[0, 0] == 0, $"relue, la case broutée l'est encore ({relue:F2})");

                // 3. Repousse progressive, raccourcie à 20 s.
                if (reglages) reglages.joursRepousseHerbeCarte = (20f / 60f) / reglages.minutesParJour;
                HerbeTerrain.RestaurerBroutage(sauvee);   // repart de ces âges (quelques secondes) avec la repousse courte
                banc.Note($"juste après la relecture (repousse 20 s) : herbe de la case {HerbeTerrain.Herbe(bouche, 0.01f):F2}");
                yield return banc.Attendre(10f);
                float moitie = HerbeTerrain.Herbe(bouche, 0.01f);
                int brinsMoitie = donnees.GetDetailLayer(ci, cj, 1, 1, 0)[0, 0];
                banc.Mesurer("herbe_a_mi_repousse", moitie);
                banc.Mesurer("brins_a_mi_repousse", brinsMoitie);
                float attendue = Mathf.Clamp01((ageSauve * 60f + 10f) / 20f);   // âge sauvé (minutes de l'horloge = minutes réelles) + 10 s, sur 20 s
                banc.Verifier(Mathf.Abs(moitie - attendue) < 0.15f && brinsMoitie > 0 && brinsMoitie < Densite,
                    $"en cours de repousse, l'herbe revient peu à peu ({moitie:F2} pour {attendue:F2} attendu, {brinsMoitie} brins sur {Densite})");
                yield return banc.Attendre(12f);
                float entiere = HerbeTerrain.Herbe(bouche, rayon * 0.6f);
                int brinsFin = donnees.GetDetailLayer(ci, cj, 1, 1, 0)[0, 0];
                banc.Mesurer("herbe_repoussee", entiere);
                banc.Verifier(entiere > 0.95f && brinsFin == Densite, $"repoussée entière ({entiere:F2}, {brinsFin} brins)");
            }
            finally
            {
                if (reglages) reglages.joursRepousseHerbeCarte = joursAvant;
            }
        }
    }
}
#endif
