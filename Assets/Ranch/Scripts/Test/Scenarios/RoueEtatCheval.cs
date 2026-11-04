#if UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Ranch.Tests
{
    // L'état du cheval dans la roue d'actions (Docs/Elevage.md, « La roue d'actions ») : la roue d'un cheval a une part « État » ; le point poussé dessus, un panneau
    // de quatre anneaux (soif, faim, santé, propreté) s'ouvre à droite de la roue, chaque anneau rempli selon la valeur du cheval, et tient dans l'écran.
    // L'interface est en surimpression : les caméras du banc ne la voient pas, l'image est une capture de l'écran (ecran.jpg).
    public class RoueEtatCheval : Scenario
    {
        public override string Description => "roue du cheval : part État, panneau de 4 anneaux justes et dans l'écran";
        public override float DureeMax => 20f;

        public override IEnumerator Jouer(Banc banc)
        {
            yield return banc.ChargerScene("Assets/Ranch/BacASable.unity");
            yield return banc.Attendre(0.5f);
            var mains = Object.FindAnyObjectByType<Mains>();
            var cheval = Cheval.Tous.FirstOrDefault();
            banc.Verifier(mains && cheval, "un joueur et un cheval dans la scène");
            if (!mains || !cheval) yield break;

            // Les autres bêtes (plus de fiche en les visant) : leur roue n'a que « État », avec soif, faim, santé.
            foreach (var bete in new Animal[] { Object.FindAnyObjectByType<Bovin>(), Object.FindAnyObjectByType<Poule>() })
            {
                if (!bete) continue;
                var roueBete = bete.ActionsRoue(mains);
                var jaugesBete = roueBete.Count == 1 ? roueBete[0].jauges : null;
                banc.Verifier(roueBete.Count == 1 && roueBete[0].nom == "État" && jaugesBete != null && jaugesBete.Select(j => j.nom).SequenceEqual(new[] { "Soif", "Faim", "Santé" }),
                    $"{bete.GetType().Name} : roue {string.Join(", ", roueBete.Select(a => a.nom))}, jauges {(jaugesBete != null ? string.Join(", ", jaugesBete.Select(j => j.nom)) : "aucune")}, titre « {roueBete[0].titre} »");
            }

            var actions = cheval.ActionsRoue(mains);
            int iEtat = actions.FindIndex(a => a.jauges != null);
            banc.Verifier(iEtat >= 0, $"la roue a une part État ({string.Join(", ", actions.Select(a => a.nom))})");
            if (iEtat < 0) yield break;

            // [E] tenu (la roue se ferme quand on le relâche), puis le point poussé vers la part État (même calcul d'angle que la roue).
            banc.Touche(Key.E, true);
            yield return null;
            RoueActions.Ouvrir(mains, actions, Key.E);
            yield return null;
            banc.Verifier(RoueActions.EstOuverte, "la roue est ouverte");
            var roue = Object.FindAnyObjectByType<RoueActions>();
            int n = actions.Count;
            float milieu = ((n == 2 ? 180f : 90f) - iEtat * 360f / n) * Mathf.Deg2Rad;
            typeof(RoueActions).GetField("curseur", BindingFlags.NonPublic | BindingFlags.Instance)
                .SetValue(roue, new Vector2(Mathf.Cos(milieu), Mathf.Sin(milieu)) * 80f);
            yield return new WaitForSecondsRealtime(0.3f);

            var panneau = roue.transform.Find("Centre/Etat") as RectTransform;
            banc.Verifier(panneau && panneau.gameObject.activeInHierarchy, "le panneau d'état est ouvert, point sur État");
            if (panneau)
            {
                var anneaux = panneau.GetComponentsInChildren<Image>().Where(i => i.name.StartsWith("Anneau ")).ToArray();
                banc.Verifier(anneaux.Length == 4, $"quatre anneaux ({anneaux.Length})");
                foreach (var jauge in actions[iEtat].jauges)
                {
                    var anneau = anneaux.FirstOrDefault(a => a.name == "Anneau " + jauge.nom);
                    float attendu = Mathf.Clamp01(jauge.valeur() / 100f);
                    banc.Mesurer("ecart_remplissage_" + jauge.nom, anneau ? Mathf.Abs(anneau.fillAmount - attendu) : 1f);
                    banc.Verifier(anneau && Mathf.Abs(anneau.fillAmount - attendu) < 0.01f, $"{jauge.nom} : anneau à {(anneau ? anneau.fillAmount : -1f):0.00} pour {attendu:0.00}");
                }
                // Le panneau tient dans l'écran (la roue est au centre, le panneau à sa droite).
                var coins = new Vector3[4];
                panneau.GetWorldCorners(coins);
                banc.Mesurer("marge_droite_px", Screen.width - coins[2].x);
                banc.Verifier(coins[0].x >= 0f && coins[2].x <= Screen.width && coins[0].y >= 0f && coins[2].y <= Screen.height,
                    $"le panneau tient dans l'écran ({coins[0].x:0}-{coins[2].x:0} px sur {Screen.width})");
            }

            yield return new WaitForEndOfFrame();
            var ecran = ScreenCapture.CaptureScreenshotAsTexture();
            var dossier = typeof(Banc).GetField("dossier", BindingFlags.NonPublic | BindingFlags.Instance)?.GetValue(banc) as string;
            if (!string.IsNullOrEmpty(dossier)) File.WriteAllBytes(Path.Combine(dossier, "ecran.jpg"), ecran.EncodeToJPG(70));
            Object.Destroy(ecran);

            // Relâcher [E] sur État : la roue se ferme sans rien faire.
            banc.Touche(Key.E, false);
            yield return new WaitForSecondsRealtime(0.2f);
            banc.Verifier(!RoueActions.EstOuverte, "relâcher [E] ferme la roue");
            banc.Verifier(!mains.MiniJeuEnCours, "rien n'est lancé");
        }
    }
}
#endif
