using System;
using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // Le râtelier d'un pâturage : on y vide la brouette de foin,
    // les bêtes affamées viennent y manger. Comme l'abreuvoir, il prévient
    // les bêtes quand on le remplit, pour qu'elles accourent.
    public class Ratelier : MonoBehaviour, IInteractif
    {
        [SerializeField] ReglagesRanch reglages;
        [Tooltip("Pivot du foin visible, étiré en hauteur selon la quantité.")]
        [SerializeField] Transform niveauFoin;
        [Tooltip("Le foin en vraie paille (2026-12-22) ; vide : le bloc de « Niveau Foin ». Les autres nourritures gardent le bloc.")]
        [SerializeField] FormePaille paille;
        [SerializeField] ParticleSystem brins;
        [Tooltip("Longueur utile, pour répartir les bêtes.")]
        [SerializeField] float longueur = 2f;
        [Tooltip("Distance entre le râtelier et le centre d'une bête qui mange (côté +Z local).")]
        [SerializeField] float distanceBete = 1.4f;

        // Une seule nourriture à la fois.
        readonly Lot contenu = new Lot();
        public Lot Contenu => contenu;
        [Tooltip("0 : petit (offert), 1 : grand. S'achète au magasin de matériel.")]
        [SerializeField, Range(0, 1)] int amelioration;

        [Header("Stockage")]
        [Tooltip("Foin que contient le petit râtelier (en unités de place).")]
        [SerializeField] float contenancePetit = 80f;
        [Tooltip("Foin que contient le grand râtelier (en unités de place).")]
        [SerializeField] float contenanceGrand = 160f;
        [Tooltip("Secondes pour remplir le râtelier vide à la remorque du quad (la brouette, elle, se vide d'un coup).")]
        [SerializeField] float tempsRemplissage = 1.3f;

        public float CapacitePlace => amelioration >= 1 ? contenanceGrand : contenancePetit;
        public float ContenancePetit => contenancePetit;
        public float ContenanceGrand => contenanceGrand;
        // Foin qu'on peut y déposer par seconde : de vide à plein en « temps de remplissage ».
        public float DebitEntree => CapacitePlace / Mathf.Max(0.1f, tempsRemplissage);
        public int Amelioration => amelioration;
        public void Ameliorer() => amelioration = 1;
        public void RestaurerAmelioration(int niveau) => amelioration = Mathf.Clamp(niveau, 0, 1);

        [Header("Debug")]
        [Tooltip("Coché : le râtelier démarre plein (la nourriture d'ici, sinon du foin moyen). Pour les essais seulement ; " +
                 "le menu ⋮ du composant, « Debug : remplir le râtelier », le remplit tout de suite en Play (et coche cette case hors Play).")]
        [SerializeField] Nourriture debugNourriture;
        [SerializeField] bool debugPleinAuLancement;

        public event Action FoinDepose;

        void Start()
        {
            if (debugPleinAuLancement) RemplirPourEssai();
        }

        // Remplit jusqu'en haut avec ce qu'il contient déjà, sinon `debugNourriture`, sinon du foin moyen (éditeur). Rend ce qui est entré.
        float RemplirPourEssai()
        {
            var nourriture = contenu.nourriture ? contenu.nourriture : debugNourriture;
#if UNITY_EDITOR
            if (!nourriture) nourriture = UnityEditor.AssetDatabase.LoadAssetAtPath<Nourriture>("Assets/Ranch/Nourritures/FoinMoyen.asset");
#endif
            if (!nourriture)
            {
                Debug.LogWarning($"Râtelier {name} : rien pour le remplir (choisir « Debug Nourriture »).", this);
                return 0f;
            }
            float depose = Deposer(nourriture, CapacitePlace, 0f);
            Debug.Log($"Râtelier {name} : +{depose:0.#} de {nourriture.Nom} ({contenu.quantite:0.#} / {CapacitePlace:0}).", this);
            return depose;
        }

        void Update()
        {
            contenu.VieillirCetteFrame();
            bool enPaille = paille && !contenu.Vide && contenu.nourriture.type == TypeNourriture.Foin;
            if (paille && paille.gameObject.activeSelf != enPaille) paille.gameObject.SetActive(enPaille);
            if (!enPaille) { partMontree = 0f; contenu.Afficher(niveauFoin, CapacitePlace); return; }
            if (niveauFoin.gameObject.activeSelf) niveauFoin.gameObject.SetActive(false);
            // (une fourchée déposée : le foin monte vite, il ne saute pas)
            float part = contenu.quantite * contenu.nourriture.encombrement / CapacitePlace;
            partMontree = partMontree <= 0f ? part : Mathf.MoveTowards(partMontree, part, Time.deltaTime * 1.5f);
            paille.Montrer(partMontree, contenu.nourriture);
        }
        float partMontree;

        // Là où une bête mange : la boîte du foin qu'on voit (dans le râtelier, entre ses rambardes), pas celle de tout le meuble.
        public Bounds ZoneRepas
        {
            get
            {
                if (paille && paille.gameObject.activeInHierarchy) return paille.Zone;
                var b = new Bounds(niveauFoin ? niveauFoin.position : transform.position, Vector3.zero);
                bool premier = true;
                if (niveauFoin)
                    foreach (var r in niveauFoin.GetComponentsInChildren<Renderer>())
                    {
                        if (premier) { b = r.bounds; premier = false; }
                        else b.Encapsulate(r.bounds);
                    }
                return b;
            }
        }

        public float Retirer(float quantite)
        {
            return contenu.Retirer(quantite);
        }

        // Une place par bête, côte à côte le long du bord ; quand il est complet, les suivantes
        // restent ailleurs (Paturage.RatelierLibrePour) et viennent quand une place se libère.
        readonly List<Bovin> places = new List<Bovin>();
        const float EcartBetes = 1.05f;

        int PlacesParRangee => Mathf.Max(1, Mathf.FloorToInt((longueur + 0.3f) / EcartBetes));

        public Vector3 PlacePour(Bovin bete)
        {
            places.RemoveAll(b => !b);
            if (!places.Contains(bete)) places.Add(bete);
            int i = places.IndexOf(bete);
            int colonne = i % PlacesParRangee, rangee = i / PlacesParRangee;
            float x = (colonne - (PlacesParRangee - 1) / 2f) * EcartBetes;
            return transform.position + transform.right * x + transform.forward * (bete.DistanceAuBac(distanceBete) + rangee * 2f);
        }

        // Reste-t-il une place au bord pour elle ?
        public bool PlaceLibrePour(Bovin bete)
        {
            places.RemoveAll(b => !b);
            return AuBord(bete) || places.Count < PlacesParRangee;
        }

        // Au bord (première rangée) : elle peut boire ou manger ; sinon elle repart (Bovin.RenoncerAuBac).
        public bool AuBord(Bovin bete) => places.IndexOf(bete) is int i && i >= 0 && i < PlacesParRangee;

        public void Liberer(Bovin bete) => places.Remove(bete);

        public string Decrire(Mains mains, out bool peutAgir)
        {
            peutAgir = false;
            // (2026-12-22) la fourche chargée de foin : elle s'y vide elle-même, au clic (Fourche)
            if (mains.Inventaire && mains.Inventaire.EnMain is Fourche fourche)
            {
                peutAgir = fourche.PeutVider(this);
                return "Râtelier";
            }
            var charge = mains.Brouette ? mains.Brouette.Contenu : null;
            if (charge == null || charge.Vide) return "Il te faut la brouette pleine de nourriture";
            if (charge.nourriture.PourLaTerre) return "La brouette contient du fumier";
            // un salarié a prévu de le remplir (2026-12-03, Benjamin)
            var employe = Employe.QuiFait(this);
            if (employe) return $"{employe.Nom} remplit ce râtelier";
            if (!contenu.Accepte(charge.nourriture)) return $"Le râtelier contient du {contenu.Nom}";
            if (contenu.QuantiteMax(charge.nourriture, CapacitePlace) < 0.5f) return "Râtelier plein";
            peutAgir = true;
            return $"Vider la brouette dans le râtelier ({charge.Nom})";
        }

        public void Interagir(Mains mains)
        {
            var charge = mains.Brouette.Contenu;
            charge.Retirer(Deposer(charge.nourriture, charge.quantite, charge.age));
        }

        // Juste au-dessus du foin qu'il contient : là où la fourche se vide.
        public Vector3 DessusDuFoin => (niveauFoin ? niveauFoin.position : transform.position) + Vector3.up * (0.4f * Mathf.Clamp01(contenu.quantite / CapacitePlace));

        // Du foin déposé (brouette, remorque du quad) : les bêtes affamées accourent. Retourne ce qui est entré.
        public float Deposer(Nourriture nourriture, float quantite, float age)
        {
            if (nourriture && nourriture.PourLaTerre) return 0f;
            float depose = contenu.Ajouter(nourriture, quantite, age, CapacitePlace);
            if (depose <= 0f) return 0f;
            brins.transform.SetPositionAndRotation(niveauFoin.position + Vector3.up * 0.3f, Quaternion.LookRotation(Vector3.up, Vector3.forward));
            brins.Emit(Mathf.Clamp(Mathf.RoundToInt(depose * 2f), 2, 40));
            FoinDepose?.Invoke();
            return depose;
        }

#if UNITY_EDITOR
        // Debug (menu ⋮ du composant) : en Play, remplit tout de suite ; hors Play, coche « plein au lancement » (le contenu n'existe qu'en jeu).
        [ContextMenu("Debug : remplir le râtelier")]
        void RemplirDebug()
        {
            if (Application.isPlaying)
            {
                RemplirPourEssai();
                return;
            }
            UnityEditor.Undo.RecordObject(this, "Râtelier plein au lancement");
            debugPleinAuLancement = true;
            UnityEditor.EditorUtility.SetDirty(this);
            Debug.Log($"Râtelier {name} : hors Play, il démarrera plein au lancement (case « Debug Plein Au Lancement » cochée ; enregistre la scène pour la garder).", this);
        }
#endif
    }
}
