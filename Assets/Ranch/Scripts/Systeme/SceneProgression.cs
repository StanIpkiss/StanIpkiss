using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace Ranch
{
    // LA SCÈNE D'ESSAI DE LA PROGRESSION (Assets/Ranch/Scenes/Essais/Progression.unity, 2026-12-07, Benjamin : « fais-moi une scène avec
    // tout ce qu'il faut pour vendre, et j'aimerais tester chaque palier »). Posé dans la scène par son constructeur
    // (Editor/Outils/SceneEssaiProgression.cs) :
    //  - sa RUE (un réseau routier d'une seule route, le long de X en z 0) remplace celui de la carte pendant le Play : les caisses de
    //    livraison et l'employée du comté se posent sur SON trottoir (ReseauRoutier.Remplacer, comme l'essai du vol) ;
    //  - les ENSEIGNES des bâtiments affichent le nom de leur client, traduit (Langue.T) ;
    //  - le reste est dans [F8] > Progression (EssaiProgression) : les 5 étapes, les paniers, les bêtes des commandes.
    public class SceneProgression : MonoBehaviour
    {
        [Tooltip("La rue : de ce point…")]
        [SerializeField] Vector3 rueDebut = new Vector3(-78f, 0f, 0f);
        [Tooltip("… à ce point.")]
        [SerializeField] Vector3 rueFin = new Vector3(78f, 0f, 0f);
        [SerializeField, Min(1f)] float demiChaussee = 4f;
        [Tooltip("Chaque enseigne et le nom (en français) qu'elle affiche.")]
        [SerializeField] List<TextMeshPro> enseignes = new List<TextMeshPro>();
        [SerializeField] List<string> nomsEnseignes = new List<string>();

        // La version de la scène : plus petite que VersionActuelle, le TOUT LANCER la refait (2 : le parc d'engraissement, 2026-12-07).
        public const int VersionActuelle = 3;   // 3 : le groupe sud renommé, la zone du ranch avec son trait
        [SerializeField, HideInInspector] int version;
        public int Version => version;

        ReseauRoutier reseau;

        void Awake()
        {
            reseau = ScriptableObject.CreateInstance<ReseauRoutier>();
            reseau.name = "Rue de l'essai de la progression";
            reseau.hideFlags = HideFlags.DontSave;
            reseau.noeuds.Add(new ReseauRoutier.Noeud { position = rueDebut });
            reseau.noeuds.Add(new ReseauRoutier.Noeud { position = rueFin });
            var axe = new List<Vector3>();
            for (int i = 0; i <= 16; i++) axe.Add(Vector3.Lerp(rueDebut, rueFin, i / 16f));
            var t = new ReseauRoutier.Troncon { a = 0, b = 1, axe = axe, demiChaussee = demiChaussee, longueur = Vector3.Distance(rueDebut, rueFin) };
            reseau.troncons.Add(t);
            reseau.noeuds[0].troncons.Add(0);
            reseau.noeuds[1].troncons.Add(0);
            ReseauRoutier.Remplacer(reseau);
        }

        void Start()
        {
            for (int i = 0; i < enseignes.Count && i < nomsEnseignes.Count; i++)
                if (enseignes[i])
                {
                    enseignes[i].text = Langue.T(nomsEnseignes[i]);
                    if (StyleRanch.Titre) enseignes[i].font = StyleRanch.Titre;
                }
        }

        void OnDestroy()
        {
            ReseauRoutier.Remplacer(null);
            if (reseau) Destroy(reseau);
        }
    }
}
