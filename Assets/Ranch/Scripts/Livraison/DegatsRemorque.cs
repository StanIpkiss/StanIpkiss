using System;
using UnityEngine;

namespace Ranch
{
    // LES DÉGÂTS DE LA REMORQUE (2026-12-27, Benjamin après le premier essai : « je suis pas du tout fan que chaque bête a sa vie ; il faudrait que la
    // remorque ait son propre pourcentage de dégâts », « je roule normalement et elles prennent des dégâts ») : UN pourcentage, son ÉTAT, de 100 (neuve) à 0
    // (deuxième essai : « mets la remorque à 100 % et quand on prend des dégâts, on réduit, pour qu'on comprenne mieux »). Les bêtes, elles, ne perdent
    // rien (une bête qui perd de la santé crie : Detresse).
    // Ce qui l'abîme : LES CHOCS, rien d'autre (14e essai : « il faut que tu enlèves les dégâts quand on va sur l'herbe […] c'est pas ça qui compte, c'est les
    // chocs ») : contre un mur, une haie, un Hill (Carambolages). Les virages, les champs, la façon de conduire : jamais. Ne pas les remettre.
    public class DegatsRemorque : MonoBehaviour
    {
        [SerializeField] ReglagesLivraison reglages;

        Remorque remorque;
        PareChocs pareChocs;

        // Faux : la livraison n'est pas en cours, rien ne l'abîme.
        public bool Actif { get; set; }
        public Remorque Remorque => remorque ? remorque : remorque = GetComponent<Remorque>();
        // 100 : intacte ; 0 : au plus mal.
        public float Etat { get; private set; } = 100f;
        // Elle vient de prendre tant de points.
        public event Action<float> Abimee;

        public void Preparer(ReglagesLivraison r, PareChocs devant)
        {
            reglages = r;
            if (pareChocs) pareChocs.Choc -= Choquer;
            pareChocs = devant;
            if (pareChocs) pareChocs.Choc += Choquer;
            Etat = 100f;
        }

        void OnDestroy() { if (pareChocs) pareChocs.Choc -= Choquer; }

        void Choquer(float force, Collider contre)
        {
            if (!Actif || !reglages) return;
            float kmh = force * 3.6f, points = Mathf.Max(0f, kmh - reglages.chocDoux) / 3.6f * reglages.degatsChoc;
            if (points > 0f) Abimer(points);
            LivraisonProtegee.Noter($"choc à {kmh:0} km/h contre « {contre.name} » : -{points:0.0} % (remorque à {Etat:0} %)");
        }

        // Les Hill et lui se sont tapés (Carambolages). Dans la remorque : elle prend. Pick-up contre pick-up : elle ne sent que ce que lui a perdu ou pris
        // de vitesse dans sa longueur ; un coup d'épaule le pousse de côté, elle n'a rien.
        public void Heurtee(Carambolages.Coup c)
        {
            if (!Actif || !reglages) return;
            float points = c.surRemorque && c.parEux ? reglages.degatsBelier * Mathf.Clamp(c.force * 3.6f / 30f, 0.5f, 1.5f)   // (exprès : même un petit coup compte)
                : c.surRemorque ? reglages.degatsPercute * Mathf.Clamp((c.force * 3.6f - reglages.chocDoux) / 20f, 0f, 1.6f)
                : Mathf.Max(0f, Mathf.Abs(Vector3.Dot(c.pousse, Remorque.transform.forward)) * 3.6f - reglages.chocDoux) / 3.6f * reglages.degatsChoc;
            if (points > 0f) Abimer(points);
            LivraisonProtegee.Noter($"{(c.parEux ? c.hill.name + " le percute" : "contact avec " + c.hill.name)}, {(c.surRemorque ? "dans la remorque" : "dans son pick-up")}, à {c.force * 3.6f:0} km/h : -{points:0.0} % (remorque à {Etat:0} %)");
        }

        void Abimer(float points)
        {
            Etat = Mathf.Max(0f, Etat - points);
            Abimee?.Invoke(points);
        }
    }
}
