using UnityEngine;

namespace Ranch
{
    // L'agent de l'agence foncière : il vend une parcelle précise (celle de Walt) à prix fixe, posé par le tutoriel
    // (ReglagesRanch, section Tutoriel : « Prix Parcelle Tutoriel »).
    // Une fois vendue, la pancarte « À vendre » disparaît.
    public class VenteParcelle : MonoBehaviour, IInteractif
    {
        [SerializeField] Paturage parcelle;
        [Tooltip("Pancarte « À vendre » sur la parcelle (cachée après la vente).")]
        [SerializeField] GameObject panneauAVendre;
        int prix;

        public bool Vendue { get; private set; }

        public void ImposerPrix(int nouveauPrix) => prix = nouveauPrix;

        public string Decrire(Mains mains, out bool peutAgir)
        {
            peutAgir = !Vendue && Argent.Solde >= prix;
            if (Vendue) return $"Tu as acheté {parcelle.NomAffiche}";
            return peutAgir ? $"Acheter {parcelle.NomAffiche} : {prix} €" : $"{parcelle.NomAffiche} : {prix} € (pas assez d'argent)";
        }

        public void Interagir(Mains mains)
        {
            if (!Argent.Depenser(prix)) return;
            StatutSocial.AchatDeTerrain(mains);
            Vendre();
        }

        // Aussi utilisé par le tutoriel quand on passe l'étape.
        public void Vendre()
        {
            Vendue = true;
            if (panneauAVendre) panneauAVendre.SetActive(false);
        }
    }
}
