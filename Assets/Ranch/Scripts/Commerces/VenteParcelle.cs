using UnityEngine;

namespace Ranch
{
    // L'agent de l'agence foncière : il vend une parcelle précise (celle de Walt) à prix fixe.
    // Une fois vendue, la pancarte « À vendre » disparaît.
    public class VenteParcelle : MonoBehaviour, IInteractif
    {
        [SerializeField] Argent argent;
        [SerializeField] Paturage parcelle;
        [Tooltip("Pancarte « À vendre » sur la parcelle (cachée après la vente).")]
        [SerializeField] GameObject panneauAVendre;
        [SerializeField] int prix = 400;

        public bool Vendue { get; private set; }

        public void ImposerPrix(int nouveauPrix) => prix = nouveauPrix;

        public string Decrire(Mains mains, out bool peutAgir)
        {
            peutAgir = !Vendue && argent.Solde >= prix;
            if (Vendue) return $"Tu as acheté {parcelle.NomAffiche}";
            return peutAgir ? $"Acheter {parcelle.NomAffiche} : {prix} €" : $"{parcelle.NomAffiche} : {prix} € (pas assez d'argent)";
        }

        public void Interagir(Mains mains)
        {
            if (argent.Depenser(prix)) Vendre();
        }

        // Aussi utilisé par le tutoriel quand on passe l'étape.
        public void Vendre()
        {
            Vendue = true;
            if (panneauAVendre) panneauAVendre.SetActive(false);
        }
    }
}
