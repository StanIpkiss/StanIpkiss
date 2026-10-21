using UnityEngine;

namespace Ranch
{
    // Le boucher : il ne prend que les meilleures bêtes, et paie cher la qualité.
    // Des paliers (Supérieur, Excellent) fixent ce qu'il exige : santé, poids, âge, qualité d'élevage.
    // Il paie selon le plus haut palier atteint, et refuse une bête qui n'en atteint aucun.
    // Ses prix et ses paliers se règlent dans ReglagesRanch (section Vente des bêtes).
    public class Boucher : Acheteur
    {
        [System.Serializable]
        public class Palier
        {
            public string nom;
            [Tooltip("La santé doit être au-dessus de cette valeur.")]
            public float santeMin;
            [Tooltip("Le poids (kg) doit être au-dessus de cette valeur.")]
            public float poidsMin;
            [Tooltip("Âge accepté en mois (min, max), bornes comprises.")]
            public Vector2 ageMois;
            [Tooltip("Qualité d'élevage minimum.")]
            public NiveauElevage qualiteMin;
            [Tooltip("Multiplie le prix au kilo.")]
            public float multiplicateur = 1f;

            public Palier(string nom, float santeMin, float poidsMin, Vector2 ageMois, NiveauElevage qualiteMin, float multiplicateur)
            {
                this.nom = nom;
                this.santeMin = santeMin;
                this.poidsMin = poidsMin;
                this.ageMois = ageMois;
                this.qualiteMin = qualiteMin;
                this.multiplicateur = multiplicateur;
            }
        }

        // Anciens paliers (avant ReglagesRanch) : copiés une fois dans les réglages par la migration « Mettre tous
        // les prix dans les réglages », qui les vide alors. À supprimer avec elle.
        [SerializeField, HideInInspector] Palier[] paliers = new Palier[0];

        // Le prix au kilo (Acheteur) est multiplié par celui du palier atteint.
        Palier[] Paliers => reglages.paliersBoucher;
        protected override float PrixAuKg(Bovin bete) => bete.PrixKgBoucher;

        public override string NomAffiche => "le boucher";
        public override string Titre => "Boucher";

        bool SanteOk(Bovin bete, Palier palier) => bete.Sante > palier.santeMin;
        bool PoidsOk(Bovin bete, Palier palier) => bete.Poids > palier.poidsMin;
        bool AgeOk(Bovin bete, Palier palier) => bete.AgeMois >= palier.ageMois.x && bete.AgeMois <= palier.ageMois.y;
        bool QualiteOk(Bovin bete, Palier palier) => reglages.NiveauElevageDe(bete) >= palier.qualiteMin;
        bool Atteint(Bovin bete, Palier palier) =>
            SanteOk(bete, palier) && PoidsOk(bete, palier) && AgeOk(bete, palier) && QualiteOk(bete, palier);

        Palier PalierAtteint(Bovin bete)
        {
            Palier atteint = null;
            foreach (var palier in Paliers)
                if (Atteint(bete, palier)) atteint = palier;
            return atteint;
        }

        // Refusée si elle n'atteint aucun palier ; le tableau montre en rouge ce qui manque.
        public override string Refus(Bovin bete)
        {
            if (Paliers.Length == 0 || PalierAtteint(bete) != null) return null;
            return "Il la refuse : il faut tout en vert dans une colonne.";
        }

        // Une colonne par palier : chaque exigence en vert si la bête la remplit, en rouge sinon.
        public override string Tableau(Bovin bete)
        {
            var atteint = PalierAtteint(bete);
            string Entete(Palier p) => p == atteint ? $"<color={CouleurOr}><b>{p.nom}</b></color>" : $"<b>{p.nom}</b>";
            var tableau = new System.Text.StringBuilder();
            tableau.Append(Ligne("", "", System.Array.ConvertAll(Paliers, Entete)));
            tableau.Append(Ligne("Santé", $"{bete.Sante:0}",
                System.Array.ConvertAll(Paliers, p => Exigence(SanteOk(bete, p), $"> {p.santeMin:0}"))));
            tableau.Append(Ligne("Poids", $"{bete.Poids:0} kg",
                System.Array.ConvertAll(Paliers, p => Exigence(PoidsOk(bete, p), $"> {p.poidsMin:0} kg"))));
            tableau.Append(Ligne("Âge", $"{bete.AgeMois:0} mois",
                System.Array.ConvertAll(Paliers, p => Exigence(AgeOk(bete, p), $"{p.ageMois.x:0} à {p.ageMois.y:0}"))));
            tableau.Append(Ligne("Qualité", $"{bete.Qualite:0} · {reglages.QualiteElevage(bete)}",
                System.Array.ConvertAll(Paliers, p => Exigence(QualiteOk(bete, p), ReglagesRanch.NomNiveau(p.qualiteMin)))));
            return tableau.ToString();
        }

        protected override int PrixPropose(Bovin bete)
        {
            var palier = PalierAtteint(bete);
            return palier == null ? 0 : Mathf.RoundToInt(bete.Poids * PrixAuKg(bete) * palier.multiplicateur);
        }

        public override string DetailPrix(Bovin bete)
        {
            var palier = PalierAtteint(bete);
            if (palier == null) return Refus(bete);
            return $"{palier.nom} : {bete.Poids:0} kg × {PrixAuKg(bete):0.##} €/kg " +
                   $"({Genre(bete)}) × {palier.multiplicateur:0.##}";
        }
    }
}
