using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // Un terrain à vendre de la carte (piquets blancs, pancarte « À VENDRE ») : il s'achète à l'AGENCE DES FOX (sur la carte de l'agence,
    // CarteAgenceFox), pas à la pancarte (2026-11-12, Benjamin : « pour avoir des terres, il faut passer par eux »). Posé sur la pancarte par la migration « Agence des
    // Fox : terrains à vendre (carte ouverte) ».
    // PREMIÈRE VERSION (choix de Benjamin) : à l'achat, la pancarte disparaît et le terrain est au joueur. Pas encore : la clôture, la
    // petite maison (lit + PC), le PC qui gère ce terrain.
    // Sauvegardé (2026-11-17, audit) : la Sauvegarde garde le nom (GameObject) des terrains achetés et les remet achetés au chargement
    // (Acheter, qui ne débite rien : le prix est payé par MenuAgenceFox.Acheter) ; ProprietesJoueur les retrouve alors comme lieu de livraison.
    public class TerrainAVendre : MonoBehaviour
    {
        [Tooltip("Le nom du terrain (dans le menu de l'agence).")]
        public string nomTerrain = "Terrain";
        [Tooltip("Sa taille (m), largeur × profondeur.")]
        public Vector2 taille = new Vector2(60f, 50f);
        [Tooltip("Son prix de base (€), avant le statut chez les Fox. 0 : surface × « Prix Terrain Fox Par M2 » (ReglagesRanch > Agence des Fox).")]
        [Min(0)] public int prixDeBase;
        [Tooltip("Le centre du terrain dans la scène (pour la carte de l'agence) ; posé par la migration. (0, 0, 0) : la place de la pancarte.")]
        public Vector3 centre;

        public Vector3 Centre => centre != Vector3.zero ? centre : transform.position;

        [Tooltip("La photo du terrain (fiche de l'agence des Fox), prise par « Ranch > Carte > Dessiner la carte de l'agence » ou « Photographier les terrains à vendre ».")]
        public Texture2D photo;

        public bool Achete { get; private set; }

        // Tous les terrains à vendre de la scène, même déjà achetés (leur pancarte est alors cachée).
        public static readonly List<TerrainAVendre> Tous = new List<TerrainAVendre>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Oublier() => Tous.Clear();

        void Awake() { if (!Tous.Contains(this)) Tous.Add(this); }
        void OnDestroy() => Tous.Remove(this);

        public int PrixDeBase(ReglagesRanch r) =>
            prixDeBase > 0 ? prixDeBase : Mathf.Max(100, Mathf.RoundToInt(taille.x * taille.y * (r ? r.prixTerrainFoxParM2 : 1f) / 100f) * 100);

        // Le terrain passe au joueur (sans rien débiter : l'agence paie avant, la sauvegarde le remet tel quel au chargement).
        public void Acheter()
        {
            if (Achete) return;
            Achete = true;
            gameObject.SetActive(false);
        }
    }
}
