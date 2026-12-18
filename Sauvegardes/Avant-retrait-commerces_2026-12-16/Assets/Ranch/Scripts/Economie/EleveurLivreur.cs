using System.Collections;
using UnityEngine;

namespace Ranch
{
    // L'ÉLEVEUR (2026-12-11, prototype économique du Studio, DEC-002 / DEC-003 ; Docs/EconomieBoucherie.md) : il fournit la boucherie en
    // viande, et ses actions se voient :
    //  - le boucher l'appelle : il décroche chez lui (son téléphone à l'oreille) ;
    //  - il va à sa remise, prend une caisse de viande, marche jusqu'à la boucherie, REMPLIT LE RAYON morceau par morceau (le stock monte),
    //    se fait payer au comptoir (le billet passe dans sa main), rentre, repose la caisse et attend à sa ferme.
    public class EleveurLivreur : MonoBehaviour
    {
        [Tooltip("À sa ferme : où il attend (tourné vers où il regarde).")]
        [SerializeField] Transform placeFerme;
        [Tooltip("Sa remise : où il prend et repose la caisse de viande (tourné vers elle).")]
        [SerializeField] Transform remise;
        [Tooltip("Il pose un morceau sur le rayon toutes les … secondes.")]
        [Min(0.1f)] [SerializeField] float secondesParMorceau = 0.5f;

        CorpsPnj corps;
        GameObject caisse;
        bool enLivraison;

        public bool Libre => !enLivraison;
        public string Etat { get; private set; } = "à sa ferme";

        void Start() => corps = CorpsPnj.De(transform);

        // Le boucher l'appelle : il décroche.
        public void Decrocher(float duree)
        {
            Etat = "décroche : le boucher l'appelle";
            var geste = GestePnj.De(transform);
            if (geste) geste.Telephoner(transform, null, duree, null);
        }

        public void Commander(BoucherieIndependante boucherie, int morceaux)
        {
            if (enLivraison || !boucherie || morceaux <= 0) return;
            enLivraison = true;
            StartCoroutine(Livrer(boucherie, morceaux));
        }

        IEnumerator Livrer(BoucherieIndependante boucherie, int morceaux)
        {
            if (!corps) corps = CorpsPnj.De(transform);
            for (float limite = Time.time + 6f; GestePnj.Occupe(transform) && Time.time < limite; ) yield return null;   // (il raccroche)
            var commerce = boucherie.Commerce;

            // sa caisse de viande, à la remise
            Etat = "va chercher la viande à sa remise";
            BoucherieIndependante.Noter($"l'éleveur part chercher {morceaux} morceau(x) à sa remise");
            if (remise)
            {
                yield return MainPnj.Marcher(corps, new[] { remise.position }, remise.forward);
                yield return new WaitForSeconds(0.8f);
            }
            caisse = MainPnj.Tenir(transform, "Caisse de viande", new Vector3(0.5f, 0.28f, 0.36f), null, new Color(0.5f, 0.36f, 0.22f));

            // au rayon
            var rayon = boucherie.PlaceRayonLivreur;
            Etat = $"livre {morceaux} morceau(x) à la boucherie";
            yield return MainPnj.Marcher(corps, commerce ? commerce.Chemin(transform.position, rayon.position) : new[] { rayon.position }, rayon.forward);
            Etat = "remplit le rayon";
            int poses = 0;
            for (int i = 0; i < morceaux; i++)
            {
                if (!boucherie.PoserUnMorceau()) break;
                poses++;
                yield return new WaitForSeconds(secondesParMorceau);
            }

            // payé au comptoir
            var comptoir = boucherie.PlaceComptoirLivreur;
            Etat = "va se faire payer";
            yield return MainPnj.Marcher(corps, commerce ? commerce.Chemin(transform.position, comptoir.position) : new[] { comptoir.position }, comptoir.forward);
            Etat = "se fait payer";
            yield return boucherie.PayerLivraison(transform, poses);

            // chez lui
            Etat = "rentre à sa ferme";
            if (remise)
            {
                yield return MainPnj.Marcher(corps, commerce ? commerce.Chemin(transform.position, remise.position) : new[] { remise.position }, remise.forward);
                yield return new WaitForSeconds(0.6f);
            }
            MainPnj.Lacher(ref caisse);
            if (placeFerme) yield return MainPnj.Marcher(corps, new[] { placeFerme.position }, placeFerme.forward);
            BoucherieIndependante.Noter("l'éleveur est rentré à sa ferme");
            Etat = "à sa ferme";
            enLivraison = false;
        }
    }
}
