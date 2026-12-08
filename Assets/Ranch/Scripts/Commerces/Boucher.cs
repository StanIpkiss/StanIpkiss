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
        // (× le facteur du marché de la viande, 2026-12-02 : 1 sans marché)
        protected override float PrixAuKg(Bovin bete) => bete.PrixKgBoucher * Facteur;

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

        // ───── pour son menu (MenuBoucher, 2026-11-10) ; le nom de sa boutique est sur Acheteur (même champ « nomBoutique ») ─────

        protected override string NomBoutiqueParDefaut => "Boucherie de Beckwood";
        protected override Palier[] PaliersPropres => Paliers ?? new Palier[0];
        protected override bool SanteRemplieAuPalier(Bovin bete, Palier p) => SanteOk(bete, p);
        protected override bool PoidsRempliAuPalier(Bovin bete, Palier p) => PoidsOk(bete, p);
        protected override bool AgeRempliAuPalier(Bovin bete, Palier p) => AgeOk(bete, p);
        protected override bool QualiteRemplieAuPalier(Bovin bete, Palier p) => QualiteOk(bete, p);
        protected override bool PalierAtteintPropre(Bovin bete, Palier p) => Atteint(bete, p);
        // Ce qu'il paierait pour cette bête à ce palier (le prix « estimé » du menu, même si elle ne l'atteint pas encore).
        protected override int PrixAuPalierPropre(Bovin bete, Palier p) => Mathf.RoundToInt(bete.Poids * PrixAuKg(bete) * p.multiplicateur);
        // Ses exigences : texte en français à trous (le menu traduit « à » et « mois » ; les nombres restent).
        protected override string TexteExigencePropre(int critere, Palier p) => critere switch
        {
            0 => $"> {p.santeMin:0}",
            1 => $"> {p.poidsMin:0} kg",
            2 => $"{p.ageMois.x:0} {Langue.T("à")} {p.ageMois.y:0} {Langue.T("mois")}",
            _ => ReglagesRanch.NomNiveau(p.qualiteMin),
        };
        public override string PhraseDonne => "Le boucher vous en donne {0}.";
        public override string BoutonVendre => "Vendre au boucher";

        // [E] : son dialogue s'il en a un (Acheteur.Interagir), sinon son menu si une bête est amenée.
        // Son menu à lui (le style de la maquette de Benjamin), pas la fiche de vente commune.
        public override void OuvrirVente(Mains mains)
        {
            if (BeteApportee(mains)) MenuBoucher.Ouvrir(this, mains);
        }

        protected override bool AvecFicheDeVente => false;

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
