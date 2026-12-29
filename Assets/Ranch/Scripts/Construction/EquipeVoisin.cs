using System;
using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // LE VOISIN ET SES HOMMES (essai « Le ranch qui grandit », 2026-12-29, Docs/RanchQuiGrandit.md ; Benjamin : « je voyais plus quelque chose comme un service […] ils viennent te
    // couper »). On lui donne du foin (MenuVoisin) ; ses hommes traversent la route, ouvrent le morceau arbre par arbre, tirent chaque tronc jusqu'au tas de bois, puis
    // rentrent en tirant les bottes. Un morceau à la fois : tant qu'ils ne sont pas rentrés avec le foin, il n'en prend pas d'autre. La nuit, ils sont chez eux.
    // Ce que fait chaque homme : EmployeVoisin.
    [DefaultExecutionOrder(-10)]
    public class EquipeVoisin : MonoBehaviour
    {
        public static EquipeVoisin Actuelle { get; private set; }

        [Tooltip("Le nom du voisin (ses messages au téléphone).")]
        [SerializeField] string nomDuVoisin = "Hollis Boyd";
        [SerializeField] Employe[] hommes = Array.Empty<Employe>();
        [Tooltip("Où ils se tiennent quand ils n'ont rien à faire (côte à côte, tournés vers +Z).")]
        [SerializeField] Transform chezEux;
        [Tooltip("Le tas de foin du ranch de John, où ils prennent les bottes.")]
        [SerializeField] TasDeFoin tasDuRanch;
        [Tooltip("Le tas du voisin, où ils les amènent.")]
        [SerializeField] TasDeFoin tasDuVoisin;

        MorceauForet morceau;
        int ouverts;

        public string NomDuVoisin => nomDuVoisin;
        public TasDeFoin TasDuRanch => tasDuRanch;
        public TasDeFoin TasDuVoisin => tasDuVoisin;
        public MorceauForet Morceau => morceau;
        public IReadOnlyList<Employe> Hommes => hommes;
        // Il a une demande en cours : la forêt, ou ses bottes à rentrer.
        public bool Occupee => morceau || tasDuRanch.Promises > 0;
        public int Ouverts => ouverts;

        // Ce qu'il demande pour le prochain morceau.
        public int Prix
        {
            get
            {
                var prix = ForetRanch.Actuelle ? ForetRanch.Actuelle.Reglages.bottesParMorceau : null;
                return prix == null || prix.Length == 0 ? 1 : prix[Mathf.Min(ouverts, prix.Length - 1)];
            }
        }

        void Awake()
        {
            Actuelle = this;
            foreach (var h in hommes) if (h) h.EntrerChezLeVoisin(this);
        }

        void OnDestroy() { if (Actuelle == this) Actuelle = null; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Oublier() => Actuelle = null;

        public bool Commander(MorceauForet m)
        {
            int prix = Prix;
            if (!m || m.Ouvert || Occupee || !tasDuRanch.Promettre(prix)) return false;
            morceau = m;
            ouverts++;
            ForetRanch.Actuelle.Noter($"LE VOISIN VIENT : {m.Nom} contre {prix} bottes (reste {tasDuRanch.Disponibles} au tas)");
            return true;
        }

        // (les étapes de l'essai : des morceaux déjà ouverts avant)
        public void DejaOuverts(int n) => ouverts = Mathf.Max(ouverts, n);

        float finiDepuis = -1f;
        void Update()
        {
            // (le dernier arbre met un moment à tomber, et son tronc n'arrive qu'ensuite)
            if (!morceau || !morceau.Ouvert || UnTronc(null)) { finiDepuis = -1f; return; }
            if (finiDepuis < 0f) finiDepuis = Time.time;
            if (Time.time - finiDepuis < ForetRanch.Actuelle.Reglages.dureeChute + 2f) return;
            finiDepuis = -1f;
            string nom = morceau.Nom;
            int bottes = tasDuRanch.Promises;
            morceau = null;
            ForetRanch.Actuelle.Noter($"le voisin a fini {nom} : ses hommes emportent {bottes} bottes");
            MessagesVoisin.Envoyer(nomDuVoisin, nom, bottes);
        }

        // Un tronc à tirer pour cet homme (le plus près de lui) ; sans homme : en reste-t-il un, au sol ou en route ?
        public TroncRanch UnTronc(Employe homme)
        {
            TroncRanch choisi = null;
            float plusPres = float.MaxValue;
            foreach (var t in TroncRanch.Tous)
            {
                if (!t || !morceau) continue;
                if (!homme) { if (t.Reserve || (!t.Tenu && t.PeutEtreAttrapee)) return t; continue; }
                if (!t.PeutEtreAttrapee || (t.Reserve && t.Reserve != homme)) continue;
                float d = (t.transform.position - homme.transform.position).sqrMagnitude;
                if (d < plusPres) { plusPres = d; choisi = t; }
            }
            return choisi;
        }

        public int Rang(Employe e) => Mathf.Max(0, Array.IndexOf(hommes, e));

        public Vector3 PlaceChezEux(Employe e)
        {
            int rang = Rang(e);
            return chezEux.TransformPoint(new Vector3((rang - (hommes.Length - 1) * 0.5f) * 1.3f, 0f, 0f));
        }

        public Vector3 FaceChezEux => chezEux.forward;
    }
}
