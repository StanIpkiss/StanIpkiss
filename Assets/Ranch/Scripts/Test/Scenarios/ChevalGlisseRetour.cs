#if UNITY_EDITOR
using System.Collections;
using UnityEngine;

namespace Ranch.Tests
{
    // Le retour de l'arrêt glissé (RetourGlisse, Cheval « Glisse ressentie », SouffleCheval) : un cheval Particulier (galop 9 m/s) galope tout droit dans
    // l'arène (mode Pilote), puis on le retient : il glisse jusqu'à l'arrêt. Mesures : force de la glisse (ce qui pilote la caméra du cavalier : de 1 à 0),
    // traces dans le sable (deux, de la longueur de la glisse, posées sur le sol, écartées comme les postérieurs), souffles au galop (un par foulée).
    // La caméra elle-même et le verdict de la piste demandent un cavalier : non mesurés ici.
    public class ChevalGlisseRetour : Scenario
    {
        public override string Description => "arrêt glissé : traces dans le sable, force de la glisse, souffle au galop";
        public override float DureeMax => 60f;

        public override IEnumerator Jouer(Banc banc)
        {
            banc.Sol(300f, Banc.Arene);
            var objet = banc.Poser("Cheval", Banc.Arene + new Vector3(0f, 0.05f, -60f));
            var cheval = objet.GetComponent<Cheval>();
            var retour = objet.GetComponent<RetourGlisse>();
            var souffle = objet.GetComponent<SouffleCheval>();
            banc.Verifier(retour && souffle, "RetourGlisse et SouffleCheval sont sur le cheval");
            if (!retour) yield break;
            if (cheval.Stats) { cheval.Stats.VersParticulier = 1f; cheval.Stats.Remplir(); }
            banc.CameraSuit("profil", objet.transform, new Vector3(9f, 3f, 0f), 1.5f, 40f);
            // On écoute près du cheval (comme ChevalSabots) : loin de l'oreille du joueur, SabotsCheval ne calcule pas les appuis, donc pas de souffle.
            var oreillesCoupees = new System.Collections.Generic.List<AudioListener>();
            foreach (var l in Object.FindObjectsByType<AudioListener>(FindObjectsSortMode.None))
                if (l.enabled) { l.enabled = false; oreillesCoupees.Add(l); }
            var oreille = new GameObject("Oreille de test");
            oreille.transform.SetParent(objet.transform, false);
            oreille.transform.localPosition = new Vector3(4f, 1.6f, 0f);
            oreille.AddComponent<AudioListener>();

            // Le galop : 8 s tout droit.
            cheval.Pilote = true;
            cheval.PiloteAllure = cheval.NombreAllures - 1;
            cheval.PiloteAvance = true;
            cheval.PiloteDirection = 0f;
            int soufflesAvant = souffle ? souffle.Souffles : 0;
            yield return banc.Attendre(8f);
            int souffles = (souffle ? souffle.Souffles : 0) - soufflesAvant;
            var sabots = objet.GetComponentInChildren<SabotsCheval>();
            float duree = sabots ? sabots.DureeFoulee : float.NaN;
            banc.Mesurer("souffles_8s", souffles);
            banc.Note($"galop : {cheval.Vitesse:F2} m/s, {souffles} souffles en 8 s, foulée de {duree:F2} s (≈ {(float.IsNaN(duree) ? 0 : 8f / duree):F0} foulées)");
            banc.Verifier(!float.IsNaN(duree) && Mathf.Abs(souffles - 8f / duree) <= 3f, $"un souffle par foulée au galop ({souffles} pour ~{(float.IsNaN(duree) ? 0 : 8f / duree):F0} foulées)");

            // La glisse : on lâche l'avant et on retient (comme [S]) jusqu'à l'arrêt.
            Vector3 debut = objet.transform.position;
            float vitesseDebut = cheval.Vitesse;
            cheval.PiloteAvance = false;
            float forceMax = 0f, t = 0f;
            bool aGlisse = false;
            while (t < 6f)
            {
                cheval.PiloteRecule = true;   // redemandé à chaque image
                yield return null;
                t += Time.deltaTime;
                aGlisse |= cheval.Glisse;
                forceMax = Mathf.Max(forceMax, cheval.ForceGlisse);
                if (Mathf.Repeat(t, 0.1f) < Time.deltaTime) banc.Mesurer("force_glisse", cheval.ForceGlisse);
                if (aGlisse && !cheval.Glisse && cheval.Vitesse < 0.3f) break;
            }
            cheval.PiloteRecule = false;
            float glisse = Vector3.Distance(debut, objet.transform.position);
            yield return banc.Attendre(0.5f);   // la force retombe
            banc.Verifier(aGlisse, $"il a glissé (vitesse au début {vitesseDebut:F2} m/s)");
            // (Sans éducation, la glisse est courte, ~0,6 s : la force, adoucie, n'a pas le temps d'atteindre 1.)
            banc.Verifier(forceMax > 0.7f && cheval.ForceGlisse < 0.05f, $"force de la glisse : jusqu'à {forceMax:F2}, puis {cheval.ForceGlisse:F2} à l'arrêt");

            // Les traces.
            var racine = GameObject.Find($"Traces de glisse ({objet.name})");
            var lignes = racine ? racine.GetComponentsInChildren<LineRenderer>() : new LineRenderer[0];
            banc.Verifier(lignes.Length == 2, $"deux traces ({lignes.Length})");
            if (lignes.Length == 2)
            {
                float l0 = Longueur(lignes[0]), l1 = Longueur(lignes[1]);
                banc.Mesurer("trace_longueur", l0);
                Vector3 milieu0 = lignes[0].GetPosition(lignes[0].positionCount / 2), milieu1 = lignes[1].GetPosition(lignes[1].positionCount / 2);
                float ecart = Vector3.Distance(milieu0, milieu1);
                float hauteur = Mathf.Max(Mathf.Abs(milieu0.y - Banc.Arene.y), Mathf.Abs(milieu1.y - Banc.Arene.y));
                banc.Note($"glissé {glisse:F2} m ; traces {l0:F2} / {l1:F2} m ({lignes[0].positionCount} / {lignes[1].positionCount} points), écart {ecart:F2} m, à {hauteur * 100f:F1} cm du sol");
                // D'un bout à l'autre : sans éducation il dévie, et ses traces courbes sont plus longues que la glisse.
                float e0 = Vector3.Distance(lignes[0].GetPosition(0), lignes[0].GetPosition(lignes[0].positionCount - 1));
                float e1 = Vector3.Distance(lignes[1].GetPosition(0), lignes[1].GetPosition(lignes[1].positionCount - 1));
                banc.Verifier(Mathf.Abs(e0 - glisse) < glisse * 0.25f && Mathf.Abs(e1 - glisse) < glisse * 0.25f, $"traces de la longueur de la glisse ({e0:F2}, {e1:F2} pour {glisse:F2} m)");
                banc.Verifier(ecart > 0.1f && ecart < 1.2f, $"traces écartées comme les postérieurs ({ecart:F2} m)");
                banc.Verifier(hauteur < 0.05f, $"traces posées sur le sol ({hauteur * 100f:F1} cm)");
            }
            banc.Capturer("traces");
            Object.Destroy(oreille);
            foreach (var l in oreillesCoupees) if (l) l.enabled = true;

            // Le geste du joueur sur un cheval sans spécialisation : [Z] lâché, puis [S] un peu plus tard (il roule sur son élan entre les deux).
            var departObjet = banc.Poser("Cheval", Banc.Arene + new Vector3(40f, 0.05f, -60f));
            var depart = departObjet.GetComponent<Cheval>();
            if (depart.Stats) { depart.Stats.VersParticulier = 0f; depart.Stats.Remplir(); }
            depart.Pilote = true;
            depart.PiloteAllure = depart.NombreAllures - 1;
            depart.PiloteDirection = 0f;
            foreach (float delai in new[] { 0.15f, 0.3f })
            {
                depart.PiloteAvance = true;
                yield return banc.Attendre(5f);
                float galopDepart = depart.Vitesse;
                depart.PiloteAvance = false;
                yield return banc.Attendre(delai);
                float auFrein = depart.Vitesse;
                bool glisseDepart = false;
                Vector3 frein = departObjet.transform.position;
                float capFrein = departObjet.transform.eulerAngles.y, ecartCap = 0f, dureeGlisse = 0f, saccade = 0f, vitessePrecedente = auFrein;
                float deceleMin = float.MaxValue, deceleMax = 0f, coupMax = 0f;
                for (float d = 0f; d < 4f && depart.Vitesse > 0.2f; d += Time.deltaTime)
                {
                    depart.PiloteRecule = true;
                    yield return null;
                    glisseDepart |= depart.Glisse;
                    coupMax = Mathf.Max(coupMax, depart.CoupGlisse);
                    if (!depart.Glisse) continue;
                    dureeGlisse += Time.deltaTime;
                    ecartCap = Mathf.Max(ecartCap, Mathf.Abs(Mathf.DeltaAngle(capFrein, departObjet.transform.eulerAngles.y)));
                    float decele = (vitessePrecedente - depart.Vitesse) / Time.deltaTime;
                    vitessePrecedente = depart.Vitesse;
                    deceleMin = Mathf.Min(deceleMin, decele);
                    deceleMax = Mathf.Max(deceleMax, decele);
                }
                saccade = deceleMax - deceleMin;
                depart.PiloteRecule = false;
                float glisseeDepart = Vector3.Distance(frein, departObjet.transform.position);
                banc.Mesurer($"glisse_m_{delai:F2}s", glisseeDepart);
                banc.Mesurer($"glisse_duree_{delai:F2}s", dureeGlisse);
                banc.Mesurer($"glisse_ecart_cap_{delai:F2}s", ecartCap);
                banc.Mesurer($"glisse_saccade_{delai:F2}s", saccade);
                banc.Mesurer($"vitesse_au_frein_{delai:F2}s", auFrein);
                // Même une glisse très courte donne le coup entier à la caméra (le mouvement lui-même se juge en selle).
                banc.Verifier(coupMax >= 0.99f, $"coup de glisse entier sur la caméra ({coupMax:F2}, glisse de {dureeGlisse:F2} s)");
                banc.Verifier(glisseeDepart < 4.5f, $"glisse courte : {glisseeDepart:F2} m, {ecartCap:F1}° de travers");
                banc.Verifier(glisseDepart, $"sans spécialisation, [S] {delai:F2} s après [Z] : glisse ({galopDepart:F2} m/s au galop, {auFrein:F2} m/s au frein)");
            }
        }

        static float Longueur(LineRenderer l)
        {
            float d = 0f;
            for (int i = 1; i < l.positionCount; i++) d += Vector3.Distance(l.GetPosition(i - 1), l.GetPosition(i));
            return d;
        }
    }
}
#endif
