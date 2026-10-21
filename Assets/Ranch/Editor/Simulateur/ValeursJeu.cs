using System;

namespace Ranch.Editeur.Simulation
{
    // Les valeurs du jeu dont le simulateur a besoin, recopiées des assets (ReglagesRanch, prefabs, nourritures) par
    // LectureValeurs. Rien ici ne dépend de Unity : le simulateur tourne aussi hors de l'éditeur (vérification).
    // Les valeurs par défaut sont celles du code, au cas où un asset manquerait.
    [Serializable]
    public class ValeursJeu
    {
        // ───── Journée ─────
        public float minutesParJour = 15f, heureDepart = 7f, heureReveil = 6f;
        public float heureDebutTravail = 7f, heureFinTravail = 19f;

        // ───── Employés ─────
        public int stocksMaxSoigneur = 4, poulaillersMaxRamasseur = 2;
        public float seuilEauEmploye = 0.6f, seuilRatelierEmploye = 0.5f, seuilMangeoireEmploye = 0.4f;
        public float grainesParSecondeEmploye = 2f, secondesParOeufEmploye = 1.2f;

        // ───── Argent et prix ─────
        public int argentDepart = 0;
        public int prixBonbonne = 600, prixCiterne = 10000, prixAbreuvoirSimple = 300, prixAbreuvoirDouble = 550;
        public int prixBrouetteMoyenne = 150, prixQuad = 3500, prixGrandRatelier = 250, prixPanier = 10;
        public int prixVeauFemelle = 300, prixVeauMale = 500, prixVacheAdulte = 2000, prixTaureauAdulte = 3100;
        public int prixOeuf = 5, prixStockFoin = 10, salaireEmploye = 50;
        public float foinParAchat = 200f;
        public int[] prixAbreuvoirsPoules = { 150, 600, 800 }, prixMangeoires = { 150, 600, 800 };
        public float[] eauAbreuvoirsPoules = { 20f, 60f, 100f }, grainesMangeoires = { 5f, 10f, 20f };
        public float[] kgSacs = { 5f, 10f, 20f };
        public int[] prixSacs = { 20, 30, 40 };
        public int terrainsMax = 2;
        public int[] prixTerrains = { 300, 600, 900, 1400, 2200 };
        public int[] betesTerrains = { 3, 6, 8, 12, 18 };

        // ───── Eau ─────
        public float contenanceSeau = 40f, tempsRemplissageSeau = 3.3f;
        public float contenanceBonbonne = 65f, tempsRemplissageBonbonne = 5f;
        public float contenanceCiterne = 800f, tempsRemplissageCiterne = 26.7f, tempsVidageCiterne = 26.7f;
        public float eauAbreuvoirSimple = 130f, tempsRemplissageAbreuvoir = 4.3f, eauAbreuvoirDouble = 260f;
        public float debitVersement = 18f;
        public float eauParPointDeSoifBovin = 0.2f;

        // ───── Foin ─────
        public float ratelierPetit = 80f, ratelierGrand = 160f;
        public float brouetteSimple = 80f, brouetteMoyenne = 110f;
        public float quad = 400f, tempsRemplissageQuad = 6.7f, tempsVidageQuad = 6.7f;
        public float grange = 300f, tempsRemplissageGrange = 5f, stockGrangeDepart = 200f;
        public float kgFoinParMinute = 26.7f;

        // ───── Poulaillers ─────
        public int[] nidsPoulaillers = { 2, 4, 6 };
        public int[] maxPoulesPoulaillers = { 2, 4, 6 };
        public int oeufsParNid = 3, contenancePanier = 6;
        public float debitVerserGraines = 1.5f;

        // ───── Poule (prefab) ─────
        public float poidsPoule = 2.5f, kgParMinutePoule = 0.25f, secondesFaimPoule = 120f, seuilFaimPoule = 60f,
            secondesPourManger = 20f, secondesSoifPoule = 600f, seuilSoifPoule = 60f, secondesPourBoire = 8f,
            eauParPointDeSoifPoule = 0.03f, seuilBienNourriPoule = 50f, perteSantePoule = 5f,
            secondesPerteUnePoule = 60f, secondesPerteDeuxPoule = 30f, gainSantePoule = 0.5f, minutesEntrePontes = 3f;

        // ───── Bœuf ─────
        public float secondesSoifBovin = 120f, secondesFaimBovin = 90f, multiplicateurPrisePoids = 1f;
        public float perteSante = 5f, secondesPerteUne = 60f, secondesPerteDeux = 30f, gainSante = 0.5f, seuilBienNourri = 50f;
        public float poidsDepart = 250f, soifDepart = 80f, faimDepart = 80f, santeDepart = 100f;
        public float minutesGestation = 30f, minutesReposApresNaissance = 20f, minutesCroissance = 50f, poidsNaissance = 60f;
        public float multiplicateurCroissanceVeau = 3f, secondesParMois = 60f;
        public float seuilSoif = 60f, seuilFaim = 60f, soifRegagneeParSeconde = 15f, faimRegagneeParSeconde = 8f;
        public float poidsMaxVache = 600f, poidsMaxTaureau = 750f, faimVache = 1f, faimTaureau = 1.2f;

        // ───── Herbe ─────
        public bool repousseSeulementSansBetes = true;
        public float herbeMax = 100f, herbeDepart = 100f, minutesEpuisementHerbe = 9f, minutesRepousseHerbe = 13f;
        public int betesReference = 3;

        // ───── Nourritures ─────
        public Aliment herbe = new Aliment("Herbe", 2f, 0.8f, 70f);
        public Aliment foinFaible = new Aliment("Foin faible", 1f, 0.3f, 40f);
        public Aliment foinMoyen = new Aliment("Foin moyen", 2f, 0.8f, 70f);
        public Aliment foinEleve = new Aliment("Foin élevé", 3f, 2.4f, 100f);
        public Aliment graines = new Aliment("Graines", 15f, 30f, 70f);

        // ───── Vente et qualité ─────
        public float abattoirKgVache = 1.5f, abattoirKgTaureau = 1.8f, boucherKgVache = 2f, boucherKgTaureau = 2.5f;
        public PalierBoucher[] paliers =
        {
            new PalierBoucher("Supérieur", 80f, 500f, 18f, 24f, 2, 1f),
            new PalierBoucher("Excellent", 90f, 560f, 20f, 22f, 3, 1.2f),
        };
        public float qualiteExcellent = 90f, qualiteBon = 70f, qualiteMoyen = 50f;

        // Les durées converties comme dans le jeu.
        public float BaisseSoifParMinute => 100f * 60f / Math.Max(1f, secondesSoifBovin);
        public float BaisseFaimParMinute => 100f * 60f / Math.Max(1f, secondesFaimBovin);
        public float ConsommationHerbeParBeteParMinute => herbeMax / (Math.Max(0.01f, minutesEpuisementHerbe) * betesReference);
        public float RepousseHerbeParMinute => herbeMax / Math.Max(0.01f, minutesRepousseHerbe);
        public float FoinParPointDeFaim => kgFoinParMinute / BaisseFaimParMinute;

        // 0 mauvais, 1 moyen, 2 bon, 3 excellent (comme NiveauElevage).
        public int NiveauElevage(float qualite) =>
            qualite > qualiteExcellent ? 3 : qualite >= qualiteBon ? 2 : qualite > qualiteMoyen ? 1 : 0;

        public Aliment Foin(FoinAchete foin) => foin == FoinAchete.Faible ? foinFaible : foin == FoinAchete.Eleve ? foinEleve : foinMoyen;
    }

    public enum FoinAchete { Faible, Moyen, Eleve }

    // Comme EffetSante.
    public enum EffetAliment { Positif, Neutre, NegatifALaLongue }

    [Serializable]
    public class Aliment
    {
        public string nom;
        public float valeurNutritive, gainPoids, note;
        public EffetAliment effet = EffetAliment.Neutre;
        public float santeParMinute, minutesAvantEffetNegatif = 20f;

        public Aliment() { }
        public Aliment(string nom, float valeurNutritive, float gainPoids, float note)
        {
            this.nom = nom;
            this.valeurNutritive = valeurNutritive;
            this.gainPoids = gainPoids;
            this.note = note;
        }
    }

    [Serializable]
    public class PalierBoucher
    {
        public string nom;
        public float santeMin, poidsMin, ageMin, ageMax;
        public int qualiteMin;
        public float multiplicateur;

        public PalierBoucher() { }
        public PalierBoucher(string nom, float santeMin, float poidsMin, float ageMin, float ageMax, int qualiteMin, float multiplicateur)
        {
            this.nom = nom;
            this.santeMin = santeMin;
            this.poidsMin = poidsMin;
            this.ageMin = ageMin;
            this.ageMax = ageMax;
            this.qualiteMin = qualiteMin;
            this.multiplicateur = multiplicateur;
        }
    }
}
