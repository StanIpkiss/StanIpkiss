using System.Collections;
using UnityEngine;

namespace Ranch
{
    // L'HABITANT (2026-12-11, prototype économique du Studio, DEC-002 / DEC-003 ; Docs/EconomieBoucherie.md) : son BESOIN, la faim, le fait
    // agir, et ses actions se voient :
    //  - chez lui, sa faim monte (0 → 100 en `secondesEntreRepas`) ;
    //  - à 100, il sort de sa maison et va à la boucherie (BoucherieIndependante), au rayon ; il prend `morceauxParAchat` morceaux (ils
    //    quittent le rayon, la viande est dans sa main), va payer au comptoir (le billet passe au boucher), rentre chez lui et mange : faim 0 ;
    //  - le rayon vide : il le regarde, repart sans rien, et réessaie `attenteSiVide` secondes plus tard.
    public class HabitantAffame : MonoBehaviour
    {
        [Tooltip("La boucherie où il fait ses courses.")]
        [SerializeField] BoucherieIndependante boucherie;
        [Tooltip("Chez lui : où il attend et mange (tourné vers où il regarde).")]
        [SerializeField] Transform interieurMaison;
        [Tooltip("La porte de sa maison : un repère dedans, un dehors.")]
        [SerializeField] Transform porteMaisonDedans;
        [SerializeField] Transform porteMaisonDehors;

        [Header("Sa faim (FICTIF, à régler)")]
        [Tooltip("Sa faim au début (0 à 100) : à 100, il va acheter à manger.")]
        [Range(0f, 100f)] [SerializeField] float faimDepart = 80f;
        [Tooltip("Secondes pour que sa faim passe de 0 à 100.")]
        [Min(5f)] [SerializeField] float secondesEntreRepas = 60f;
        [Tooltip("Morceaux qu'il achète à chaque fois.")]
        [Min(1)] [SerializeField] int morceauxParAchat = 2;
        [Tooltip("Rentré sans rien (rayon vide) : il réessaie au bout de ce temps (s).")]
        [Min(1f)] [SerializeField] float attenteSiVide = 25f;
        [Tooltip("Il mange pendant ce temps (s), chez lui.")]
        [Min(0.5f)] [SerializeField] float dureeRepas = 3f;

        CorpsPnj corps;
        GameObject viande;
        float reessayerA;

        public float Faim { get; private set; }
        public string Etat { get; private set; } = "chez lui";

        void Start()
        {
            Faim = faimDepart;
            corps = CorpsPnj.De(transform);
            if (boucherie && interieurMaison && porteMaisonDedans && porteMaisonDehors) StartCoroutine(Vie());
            else Debug.LogWarning("Ranch : habitant : il manque sa boucherie ou les repères de sa maison.", this);
        }

        // L'essai : il a faim tout de suite.
        public void AFaimMaintenant()
        {
            Faim = 100f;
            reessayerA = 0f;
            BoucherieIndependante.Noter("essai : l'habitant a faim tout de suite");
        }

        IEnumerator Vie()
        {
            yield return null;
            while (true)
            {
                // chez lui : sa faim monte
                while (Faim < 100f || Time.time < reessayerA)
                {
                    Faim = Mathf.Min(100f, Faim + 100f / secondesEntreRepas * Time.deltaTime);
                    Etat = Time.time < reessayerA ? $"chez lui, il réessaiera dans {reessayerA - Time.time:0} s (faim {Faim:0})" : $"chez lui (faim {Faim:0})";
                    yield return null;
                }

                // à la boucherie, au rayon
                var commerce = boucherie.Commerce;
                var rayon = boucherie.PlaceRayonClient;
                Etat = "a faim : va à la boucherie";
                BoucherieIndependante.Noter("l'habitant a faim : il part à la boucherie");
                var aller = MainPnj.Chemin(new[] { porteMaisonDedans.position, porteMaisonDehors.position },
                    commerce ? commerce.Chemin(porteMaisonDehors.position, rayon.position) : new[] { rayon.position });
                yield return MainPnj.Marcher(corps, aller, rayon.forward);
                Etat = "regarde le rayon";
                yield return new WaitForSeconds(1.2f);

                int pris = 0;
                for (int i = 0; i < morceauxParAchat; i++)
                {
                    if (!boucherie.PrendreUnMorceau()) break;
                    pris++;
                    if (!viande) viande = MainPnj.Tenir(transform, "Viande achetée", new Vector3(0.26f, 0.12f, 0.18f), boucherie.MateriauViande, new Color(0.62f, 0.16f, 0.14f));
                    Etat = $"prend {pris} morceau(x)";
                    yield return new WaitForSeconds(0.7f);
                }

                if (pris > 0)
                {
                    var comptoir = boucherie.PlaceComptoirClient;
                    Etat = "va payer au comptoir";
                    yield return MainPnj.Marcher(corps, commerce ? commerce.Chemin(transform.position, comptoir.position) : new[] { comptoir.position }, comptoir.forward);
                    Etat = $"paie {pris * boucherie.prixVente} $";
                    yield return boucherie.Encaisser(transform, pris * boucherie.prixVente, pris);
                    Etat = "rentre chez lui avec sa viande";
                }
                else
                {
                    Etat = "rayon vide : il rentre sans rien";
                    BoucherieIndependante.Noter($"l'habitant trouve le rayon vide : il repart sans rien (il réessaiera dans {attenteSiVide:0} s)");
                    yield return new WaitForSeconds(1.5f);
                    reessayerA = Time.time + attenteSiVide;
                }

                // chez lui
                var retour = MainPnj.Chemin(commerce ? commerce.Chemin(transform.position, porteMaisonDehors.position) : new[] { porteMaisonDehors.position },
                    new[] { porteMaisonDedans.position, interieurMaison.position });
                yield return MainPnj.Marcher(corps, retour, interieurMaison.forward);
                if (pris > 0)
                {
                    Etat = "mange";
                    yield return new WaitForSeconds(dureeRepas);
                    MainPnj.Lacher(ref viande);
                    Faim = 0f;
                    BoucherieIndependante.Noter("l'habitant a mangé chez lui : faim 0");
                }
            }
        }
    }
}
