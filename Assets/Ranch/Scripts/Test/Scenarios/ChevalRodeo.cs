#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Ranch.Tests
{
    // Le rodéo (RodeoCheval), avec de vraies touches : un joueur monte à cru, et on répond à chaque coup d'après le sens où le cheval part, comme le ferait Benjamin.
    // Trois manches : mauvaise touche (il doit éjecter), bonne touche tard (0,75 s), bonne touche vite (0,35 s). Mesures à chaque coup : bascule et regard du cavalier au
    // moment d'appuyer, erreurs, temps tenu, vitesse.
    public class ChevalRodeo : Scenario
    {
        public override string Description => "rodéo : chaque coup, la touche dans le sens du cheval est comptée ; la mauvaise fait tomber";
        public override float DureeMax => 150f;

        public override IEnumerator Jouer(Banc banc)
        {
            yield return banc.ChargerScene("Assets/Ranch/Scenes/BacASable.unity");
            yield return banc.Attendre(0.5f);
            var joueur = Object.FindAnyObjectByType<Joueur>();
            var mains = joueur.GetComponent<Mains>();
            var obstacles = ObstacleSaut.Tous.ToArray();
            var cheval = Object.FindObjectsByType<Cheval>(FindObjectsSortMode.None).FirstOrDefault(c => !c.Sauvage && !RondDebourrage.Contenant(c.transform.position));
            banc.Verifier(cheval, $"un cheval ({(cheval ? cheval.name : "aucun")})");
            if (!cheval) yield break;
            Vector3 centre = obstacles.Length > 0 ? obstacles.Aggregate(Vector3.zero, (a, o) => a + o.transform.position) / obstacles.Length : cheval.transform.position;

            IEnumerator Monter()
            {
                var cc = cheval.GetComponent<CharacterController>();
                cc.enabled = false;
                Vector3 p = centre + Vector3.right * 4f;
                p.y = cheval.transform.position.y;
                cheval.transform.SetPositionAndRotation(p, Quaternion.LookRotation(Vector3.forward));
                cc.enabled = true;
                var ctrl = joueur.GetComponent<CharacterController>();
                ctrl.enabled = false;
                joueur.transform.position = cheval.transform.position + cheval.transform.right * 1.2f;
                ctrl.enabled = true;
                yield return null;
                cheval.ADebourrer = true;
                cheval.Interagir(mains);
                yield return null;
            }

            // Une manche : à chaque coup, `delai` s après son début, on lit son sens et on appuie.
            IEnumerator Manche(string nom, float delai, bool bonneTouche)
            {
                var rodeo = cheval.Rodeo;
                float limite = Time.time + 32f;
                int n = 0;
                while (rodeo.EnCours && Time.time < limite)
                {
                    while (rodeo.EnCours && !rodeo.EnCoup && Time.time < limite) yield return null;
                    if (!rodeo.EnCours) break;
                    float vitesse = cheval.Vitesse;
                    yield return banc.Attendre(delai);
                    float bascule = rodeo.Bascule, regard = Mathf.DeltaAngle(0f, mains.CameraJoueur.localEulerAngles.x);
                    int erreursAvant = rodeo.Erreurs;
                    bool versAvant = bascule > 0f;
                    Key touche = (versAvant != rodeo.compenser) == bonneTouche ? Key.W : Key.S;
                    yield return banc.Appuyer(touche, 0.1f);
                    n++;
                    banc.Note($"{nom} coup {n} : bascule {bascule:F0}° ({(versAvant ? "avant" : "arrière")}), regard {regard:F0}°, touche {(touche == Key.W ? "Z" : "S")}, erreurs {erreursAvant} -> {rodeo.Erreurs}, réussites {rodeo.Reussites}, {vitesse:F1} m/s au début du coup");
                    while (rodeo.EnCoup && Time.time < limite) yield return null;
                }
                banc.Note($"{nom} : fin après {n} coups, en selle {cheval.EnSelle}, à débourrer {cheval.ADebourrer}, erreurs {rodeo.Erreurs}");
            }

            yield return Monter();
            banc.Verifier(mains.Monture == cheval && cheval.Rodeo.EnCours, "monté à cru, le rodéo démarre");
            yield return Manche("mauvaise touche", 0.35f, false);
            banc.Verifier(!cheval.EnSelle && cheval.ADebourrer, "mauvaises touches : éjecté, toujours à débourrer");
            yield return banc.Attendre(3.5f);

            yield return Monter();
            yield return Manche("bonne touche, 0,75 s", 0.75f, true);
            banc.Verifier(cheval.Rodeo.Erreurs == 0 && !cheval.ADebourrer, $"bonne touche tard : aucune erreur, débourré ({cheval.Rodeo.Erreurs} erreurs)");
            yield return banc.Attendre(3f);
            cheval.Descendre();
            yield return banc.Attendre(1.5f);

            yield return Monter();
            yield return Manche("bonne touche, 0,35 s", 0.35f, true);
            banc.Verifier(cheval.Rodeo.Erreurs == 0 && !cheval.ADebourrer, $"bonne touche vite : aucune erreur, débourré ({cheval.Rodeo.Erreurs} erreurs)");
            yield return banc.Attendre(3f);
            cheval.Descendre();
            yield return banc.Attendre(1.5f);

            // Le geste d'un joueur : il garde la touche enfoncée tant que le cheval ne repart pas de l'autre côté.
            yield return Monter();
            var r = cheval.Rodeo;
            Key tenue = Key.None;
            float fin = Time.time + 32f;
            int coups = 0;
            while (r.EnCours && Time.time < fin)
            {
                while (r.EnCours && !r.EnCoup && Time.time < fin) yield return null;
                if (!r.EnCours) break;
                yield return banc.Attendre(0.35f);
                Key voulue = (r.Bascule > 0f) != r.compenser ? Key.W : Key.S;
                int erreursAvant = r.Erreurs;
                if (tenue != voulue)
                {
                    // Enfoncée d'abord, l'ancienne relâchée ensuite : le joueur qui passe de l'une à l'autre.
                    banc.Touche(voulue, true);
                    yield return null;
                    if (tenue != Key.None) banc.Touche(tenue, false);
                    tenue = voulue;
                }
                while (r.EnCoup && Time.time < fin) yield return null;
                coups++;
                banc.Note($"touche gardée coup {coups} : {(voulue == Key.W ? "Z" : "S")}, erreurs {erreursAvant} -> {r.Erreurs}, réussites {r.Reussites}");
            }
            if (tenue != Key.None) banc.Touche(tenue, false);
            banc.Verifier(r.Erreurs == 0, $"touche gardée : aucune erreur ({r.Erreurs} erreurs en {coups} coups)");
        }
    }
}
#endif
