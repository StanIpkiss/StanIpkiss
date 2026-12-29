using UnityEngine;

namespace Ranch
{
    // Un véhicule (ou une remorque) posé dans la carte et DÉJÀ AU JOUEUR (2026-12-29, le ranch du joueur) : il entre dans la liste de ses véhicules comme
    // s'il l'avait acheté, donc la sauvegarde le garde (sa place, son nom) et le recrée. Son GameObject porte le nom du modèle vendu en magasin
    // (« Remorque ») : c'est par lui que la sauvegarde le retrouve (Boutique.RecreerVehicule).
    public class VehiculeOffert : MonoBehaviour
    {
        [Tooltip("Son nom dans la liste des véhicules du joueur.")]
        [SerializeField] string nom = "Remorque";

        // (dès Awake : avant que la sauvegarde ne recrée les siens, sinon il y en aurait deux)
        void Awake() => VehiculesDuJoueur.Ajouter(gameObject, nom);
    }
}
