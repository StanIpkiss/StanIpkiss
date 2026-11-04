#if UNITY_EDITOR
using System.Collections;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace Ranch.Tests
{
    // Le cheval mange et boit dans son box (Benjamin, 2026-10-28 : « il ne mange pas dans la mangeoire ») : un vrai box (prefab BoxEcurie), du foin
    // au râtelier, de l'eau au bac. Assoiffé : il va au bac et boit ; affamé : il va au râtelier et mange ; la tête baissée (animation « Manger »).
    public class ChevalBoxMange : Scenario
    {
        public override string Description => "box : le cheval va boire au bac et manger au râtelier, tête baissée, jauges qui remontent";
        public override float DureeMax => 100f;

        const BindingFlags Prive = BindingFlags.Instance | BindingFlags.NonPublic;

        public override IEnumerator Jouer(Banc banc)
        {
            banc.Sol(300f, Banc.Arene);
            var boxObjet = banc.Poser("BoxEcurie", Banc.Arene);
            // Le râtelier rempli par l'option de debug « plein au lancement » (cochée avant son Start).
            var ratelier = boxObjet.GetComponentInChildren<Ratelier>();
            if (ratelier) typeof(Ratelier).GetField("debugPleinAuLancement", Prive).SetValue(ratelier, true);
            yield return null;
            var box = boxObjet.GetComponentInChildren<BoxCheval>();
            banc.Verifier(box && box.Manger && box.Bac, "le box a son râtelier et son bac");
            if (!box || !box.Manger || !box.Bac) yield break;
            banc.Verifier(box.Manger.Contenu.quantite >= box.Manger.CapacitePlace - 0.01f,
                $"« plein au lancement » : le râtelier démarre plein ({box.Manger.Contenu.quantite:F1} / {box.Manger.CapacitePlace:F0}, {box.Manger.Contenu.Nom})");
            box.Bac.Ajouter(100f);
            banc.Note($"râtelier {box.Manger.Contenu.quantite:F1}, bac {box.Bac.Eau:F1} L");

            var objet = banc.Poser("Cheval", box.transform.position + Vector3.up * 0.05f);
            var cheval = objet.GetComponent<Cheval>();
            var anim = objet.GetComponent<ChevalAnimation>();
            var cou = objet.GetComponent<CouProcedural>();
            banc.Verifier(cou, "le cheval a son cou procédural");
            Transform tete = null;
            foreach (var t in objet.GetComponentsInChildren<Transform>()) if (t.name == "head") { tete = t; break; }
            var champSoin = typeof(Cheval).GetField("soin", Prive);
            var champFaim = typeof(Cheval).GetField("faim", Prive);
            var champSoif = typeof(Cheval).GetField("soif", Prive);
            yield return banc.Attendre(1f);

            IEnumerator Essai(string nom, FieldInfo jauge, string etatVise, System.Func<float> reserve)
            {
                champFaim.SetValue(cheval, 100f);
                champSoif.SetValue(cheval, 100f);
                jauge.SetValue(cheval, 30f);
                float avant = (float)jauge.GetValue(cheval), reserveAvant = reserve(), teteBaissee = 0f, auBonEtat = 0f;
                string etats = "";
                string dernier = null;
                bool noteTete = false;
                float prochaineHauteur = 0f, gainTeteHaute = 0f, jaugeAvantImage = 30f;
                float sommeBouche = 0f, pireBouche = 0f, hauteurBouche = 0f, debutTeteBas = 0f, pireDeformation = 0f, dedansDepuis = 0f;
                int imagesBouche = 0, imagesDedans = 0;
                bool capture = false;
                string courbe = "";
                float prochaineNote = banc.Temps;
                Vector3 place = nom == "manger" ? box.PlaceManger : box.PlaceBac;
                for (float fin = banc.Temps + 40f; banc.Temps < fin;)
                {
                    yield return null;
                    string etat = champSoin.GetValue(cheval).ToString();
                    if ((etat == "Mange" || etat == "Boit") && banc.Temps >= prochaineNote && !(cou && cou.Poids > 0.9f))
                    {
                        prochaineNote = banc.Temps + 2f;
                        banc.Note($"{nom} se place : {cheval.EtatPlace}");
                    }
                    if (etat.StartsWith("Vers") && banc.Temps >= prochaineNote)
                    {
                        prochaineNote = banc.Temps + 1f;
                        Vector3 ecart = Vector3.ProjectOnPlane(place - objet.transform.position, Vector3.up);
                        banc.Note($"{nom} en route : à {ecart.magnitude:F2} m de sa place (angle {Vector3.SignedAngle(objet.transform.forward, ecart, Vector3.up):F0}°), " +
                                  $"vitesse {cheval.Vitesse:F2}, cheval {objet.transform.position}, place {place}");
                    }
                    if (etat != dernier) { etats += (etats.Length > 0 ? " → " : "") + $"{etat} ({banc.Temps:F1} s)"; dernier = etat; }
                    if (etat == etatVise) auBonEtat += Time.deltaTime;
                    // La bouche (bout du museau, CouProcedural) sur le point de repas, tête en bas.
                    if (cou && anim && anim.TeteBaissee && cheval.PointRepas(out var pointRepas))
                    {
                        pireDeformation = Mathf.Max(pireDeformation, cou.Deformation);
                        // Le vrai critère : le museau DANS ce qui se mange (au-dessus de l'emprise du foin / de l'eau, entre les rambardes, à sa surface).
                        var zone = cheval.ZoneRepasDe(nom == "manger" ? (Component)box.Manger : box.Bac);
                        Vector3 m = cou.Bouche;
                        bool dedans = m.x > zone.min.x + 0.02f && m.x < zone.max.x - 0.02f && m.z > zone.min.z + 0.02f && m.z < zone.max.z - 0.02f
                                      && Mathf.Abs(m.y - zone.max.y) < 0.12f;
                        if (dedans) { imagesDedans++; dedansDepuis += Time.deltaTime; } else dedansDepuis = 0f;
                        if (imagesBouche % 90 == 0)
                            banc.Note($"{nom} : zone de repas {zone.min} → {zone.max} ; museau {m} ; manque (repère du cheval) {cou.ResteLocal} ; mélange voulu " +
                                      $"{anim.HauteurRepasVoulue:F2}, suivi {anim.HauteurRepasLissee:F2} ; bouche de base {cou.BoucheBaseLocale} ; {cheval.EtatPlace}");
                        float d = Vector3.Distance(cou.Bouche, pointRepas);
                        sommeBouche += d;
                        pireBouche = Mathf.Max(pireBouche, d);
                        imagesBouche++;
                        hauteurBouche = cou.Bouche.y - objet.transform.position.y;
                        if (imagesBouche % 60 == 1)
                            banc.Note($"{nom} : bouche {cou.Bouche - objet.transform.position} / repas {pointRepas - objet.transform.position} ; écart restant après le cou {cou.EcartRestant:F2} m, phase du clip {cou.Phase:F2}, poids {cou.Poids:F2}, déformation {cou.Deformation:F2}");
                        if (!capture && dedansDepuis > 3f)   // une fois vraiment installé, le museau dans le repas depuis 3 s
                        {
                            capture = true;
                            Vector3 cote = Vector3.Cross(Vector3.up, Vector3.ProjectOnPlane(objet.transform.forward, Vector3.up).normalized);
                            // le côté libre (pas dans une cloison du box)
                            Vector3 placeCam = pointRepas + cote * 1.3f + Vector3.up * 1.5f;   // de côté et de haut : on voit le dedans du meuble
                            if (Physics.CheckSphere(placeCam, 0.3f, ~0, QueryTriggerInteraction.Ignore)) placeCam = pointRepas - cote * 2.2f + Vector3.up * 0.4f;
                            if (Physics.CheckSphere(placeCam, 0.3f, ~0, QueryTriggerInteraction.Ignore))
                                placeCam = pointRepas - Vector3.ProjectOnPlane(objet.transform.forward, Vector3.up).normalized * 0.3f + cote * 1.2f + Vector3.up * 1.4f;
                            banc.Camera($"Repas_{nom}", placeCam, pointRepas, 55f);
                            banc.Capturer($"repas_{nom}", 480, 270);
                        }
                        if (debutTeteBas <= 0f) debutTeteBas = banc.Temps;
                    }
                    float jaugeIci = (float)jauge.GetValue(cheval);
                    // Tête haute dans le clip (le cou procédural relève la tête au râtelier : la hauteur de l'os ne dit plus si le clip la baisse).
                    if (anim && !anim.TeteBaissee) gainTeteHaute += Mathf.Max(0f, jaugeIci - jaugeAvantImage);
                    jaugeAvantImage = jaugeIci;
                    // La hauteur de la tête pendant l'état « Manger », toutes les 0,5 s, avec la jauge : quand la tête est-elle vraiment en bas ?
                    if (anim && tete && etat == etatVise && banc.Temps >= prochaineHauteur)
                    {
                        prochaineHauteur = banc.Temps + 0.5f;
                        var info = objet.GetComponentInChildren<Animator>().GetCurrentAnimatorStateInfo(0);
                        courbe += $" {tete.position.y - objet.transform.position.y:F2}m/{(float)jauge.GetValue(cheval):F0}@{info.normalizedTime % 1f:F2}";
                    }
                    if (anim && anim.TeteBaissee) teteBaissee += Time.deltaTime;
                    // Où est sa tête quand il mange : l'os « head » du modèle par rapport au meuble (sa boîte), et son poitrail.
                    if (anim && anim.TeteBaissee && tete && !noteTete)
                    {
                        noteTete = true;
                        var meuble = nom == "manger" ? (Component)box.Manger : box.Bac;
                        var b = new Bounds(meuble.transform.position, Vector3.zero);
                        foreach (var r in meuble.GetComponentsInChildren<Renderer>()) b.Encapsulate(r.bounds);
                        Vector3 devant = Vector3.ProjectOnPlane(objet.transform.forward, Vector3.up).normalized;
                        Vector3 bouche = objet.transform.position + devant * (float)typeof(Cheval).GetField("distanceBouche", Prive).GetValue(cheval);
                        Vector3 versMeuble = Vector3.ProjectOnPlane(b.ClosestPoint(bouche + Vector3.up * b.center.y) - bouche, Vector3.up);
                        banc.Mesurer($"{nom}_bouche_au_meuble_m", versMeuble.magnitude);
                        banc.Note($"{nom} : bouche (devant lui, à distanceBouche) à {versMeuble.magnitude:F2} m du meuble en plan");
                        float teteMeuble = Vector3.Distance(tete.position, b.ClosestPoint(tete.position));
                        banc.Mesurer($"{nom}_tete_au_meuble_m", teteMeuble);
                        banc.Note($"{nom} tête baissée : os head à {teteMeuble:F2} m du meuble (haut du meuble {b.max.y - objet.transform.position.y:F2} m, tête à " +
                                  $"{tete.position.y - objet.transform.position.y:F2} m du sol) ; centre du cheval à {Vector3.ProjectOnPlane(b.ClosestPoint(objet.transform.position) - objet.transform.position, Vector3.up).magnitude:F2} m du meuble, " +
                                  $"angle {Vector3.SignedAngle(devant, Vector3.ProjectOnPlane(b.center - objet.transform.position, Vector3.up), Vector3.up):F0}°");
                    }
                    if ((float)jauge.GetValue(cheval) >= 97f) break;
                }
                banc.Note($"{nom} : hauteur de la tête (os head) / jauge @ temps du clip :{courbe}");
                float moyenneBouche = sommeBouche / Mathf.Max(1, imagesBouche);
                banc.Mesurer($"{nom}_bouche_au_repas_moyenne_m", moyenneBouche);
                banc.Mesurer($"{nom}_bouche_au_repas_pire_m", pireBouche);
                var meubleBoite = new Bounds((nom == "manger" ? (Component)box.Manger : box.Bac).transform.position, Vector3.zero);
                foreach (var r in (nom == "manger" ? (Component)box.Manger : box.Bac).GetComponentsInChildren<Renderer>()) if (!(r is ParticleSystemRenderer)) meubleBoite.Encapsulate(r.bounds);
                banc.Note($"{nom} : bouche (bout du museau) au point de repas : {moyenneBouche:F2} m en moyenne, {pireBouche:F2} au pire ; bouche à {hauteurBouche:F2} m du sol, " +
                          $"bord du meuble à {meubleBoite.max.y - objet.transform.position.y:F2} m");
                banc.Verifier(imagesBouche > 0 && moyenneBouche < 0.15f, $"{nom} : la bouche est dans le meuble ({moyenneBouche:F2} m du point de repas en moyenne)");
                float partDedans = imagesBouche > 0 ? (float)imagesDedans / imagesBouche : 0f;
                banc.Mesurer($"{nom}_museau_dans_le_repas_part", partDedans);
                banc.Verifier(partDedans >= 0.8f, $"{nom} : le museau est DANS {(nom == "manger" ? "le foin" : "l'eau")} (au-dessus de son emprise, à sa surface) {partDedans:P0} du temps tête en bas");
                banc.Mesurer($"{nom}_deformation_pire", pireDeformation);
                banc.Verifier(pireDeformation < 0.95f, $"{nom} : le cou garde une forme naturelle (déformation au pire {pireDeformation:F2} de ses limites)");
                banc.Mesurer($"{nom}_gain_tete_haute", gainTeteHaute);
                banc.Verifier(gainTeteHaute < 0.5f, $"{nom} : rien n'est pris tête haute (hors de la partie tête en bas du clip) : {gainTeteHaute:F2} point");
                float gain = (float)jauge.GetValue(cheval) - avant;
                banc.Note($"{nom} : {etats} ; {etatVise} pendant {auBonEtat:F1} s, tête baissée {teteBaissee:F1} s ; réserve {reserveAvant:F1} → {reserve():F1}");
                banc.Mesurer($"{nom}_gain", gain);
                banc.Mesurer($"{nom}_tete_baissee_s", teteBaissee);
                banc.Verifier(gain > 50f, $"{nom} : la jauge remonte ({avant:F0} → {(float)jauge.GetValue(cheval):F0}), tête baissée {teteBaissee:F1} s");
            }

            yield return Essai("boire", champSoif, "Boit", () => box.Bac.Eau);
            yield return banc.Attendre(1f);
            yield return Essai("manger", champFaim, "Mange", () => box.Manger.Contenu.quantite);
        }
    }
}
#endif
