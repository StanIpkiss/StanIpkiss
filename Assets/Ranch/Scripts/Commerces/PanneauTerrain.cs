using UnityEngine;

namespace Ranch
{
    // La pancarte « À VENDRE » du terrain de la suite du tutoriel : on l'achète en la visant ([E]) et en payant. Une fois
    // acheté, la pancarte disparaît, la clôture du terrain se forme (ClotureTerrain) et sa petite maison (lit, PC) se construit (MaisonDuTerrain). Le prix se règle ici (40 € : ce que
    // John a gagné en vendant ses œufs). Se pose sur la pancarte de la scène (ConstructeurScene.PoserSuiteTutoriel).
    public class PanneauTerrain : MonoBehaviour, IInteractif
    {
        [Tooltip("Prix du terrain (€).")]
        [SerializeField, Min(0)] int prix = 40;
        [Tooltip("La clôture qui se forme autour du terrain quand il est acheté.")]
        [SerializeField] ClotureTerrain cloture;
        [Tooltip("La maison livrée avec le terrain (petite maison, lit et PC) : elle se construit à l'achat.")]
        [SerializeField] MaisonDuTerrain maison;

        public int Prix => prix;
        // Le terrain est acheté (même si la pancarte, cachée, est désactivée).
        public bool Achete { get; private set; }

        public string Decrire(Mains mains, out bool peutAgir)
        {
            peutAgir = !Achete && Argent.Solde >= prix;
            if (Achete) return "Ton terrain";
            return peutAgir ? $"Acheter ce terrain : {prix} €" : $"Terrain à vendre : {prix} € (pas assez d'argent)";
        }

        public void Interagir(Mains mains)
        {
            if (Achete || !Argent.Depenser(prix)) return;
            PlaytestTracker.NoterAchat("Terrain", 1, prix);
            StatutSocial.AchatDeTerrain(mains);
            Acheter();
            mains.Inventaire.Annoncer("Ton terrain est à toi !");
        }

        // Pour passer l'étape avec [F9] : sans payer.
        public void AcheterGratuitement()
        {
            if (!Achete) Acheter();
        }

        void Acheter()
        {
            Achete = true;
            // La clôture se forme sur un autre objet : elle continue après que la pancarte a disparu.
            if (cloture) cloture.Former();
            // Un terrain acheté a toujours sa petite maison (lit et PC).
            if (maison) maison.Livrer();
            gameObject.SetActive(false);
        }
    }
}
