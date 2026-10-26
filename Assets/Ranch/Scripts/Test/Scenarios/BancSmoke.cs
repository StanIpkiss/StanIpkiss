#if UNITY_EDITOR
using System.Collections;
using UnityEngine;

namespace Ranch.Tests
{
    // Le scénario de contrôle du banc lui-même : un sol, un cube qui tombe, une caméra, une image, des mesures. S'il échoue, le problème vient du
    // banc (ou de l'environnement : Unity, carte graphique), pas du jeu.
    public class BancSmoke : Scenario
    {
        public override string Description => "le banc fonctionne : physique, caméra, capture d'image, mesures";
        public override float DureeMax => 15f;

        public override IEnumerator Jouer(Banc banc)
        {
            banc.Sol();
            var cube = banc.Boite("Cube", new Vector3(0f, 3f, 0f), Vector3.one * 0.5f);
            cube.AddComponent<Rigidbody>();
            banc.Camera("face", new Vector3(0f, 1.5f, -6f), new Vector3(0f, 1f, 0f));
            for (int i = 0; i < 90; i++)
            {
                banc.Mesurer("hauteur_du_cube", cube.transform.position.y);
                yield return null;
            }
            banc.Capturer("fin");
            banc.Verifier(banc.Derniere("hauteur_du_cube") < 0.4f, "le cube est tombé sur le sol");
            banc.Verifier(banc.Maximum("hauteur_du_cube") > 2.9f, "le cube est parti de haut");
            banc.Verifier(Mathf.Abs(banc.Temps - 1.5f) < 0.1f, "le temps de jeu avance à 60 images par seconde (1,5 s attendues)");
        }
    }
}
#endif
