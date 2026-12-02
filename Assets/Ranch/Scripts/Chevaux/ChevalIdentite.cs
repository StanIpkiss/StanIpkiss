using UnityEngine;

namespace Ranch
{
    public enum SexeCheval { AuHasard, Jument, Etalon }

    // Les races (Docs/Elevage.md « Les races ») : pour l'instant, seulement la photo de la fiche (PortraitCheval). Une race de plus s'ajoute à la fin.
    public enum RaceCheval { QuarterHorse, Paint, Appaloosa, Mustang, Shire }

    // L'identité d'un cheval, écrite sur sa fiche sous son nom (Benjamin, 2026-11-05) : son sexe et son âge. Réglables sur le prefab ; laissés tels quels, ils sont tirés une fois pour
    // ce cheval, à la première demande. Son âge n'avance pas encore ; tout est sauvegardé (ChevalSauvegarde).
    public partial class Cheval
    {
        [Header("Identité")]
        [Tooltip("Sa race : la fiche montre la photo de cette race (Resources/Fiche/Portraits, menu Ranch > Outils > Photographier les races de chevaux).")]
        [SerializeField] RaceCheval race = RaceCheval.QuarterHorse;
        [Tooltip("Au hasard : tiré une fois pour ce cheval.")]
        [SerializeField] SexeCheval sexe = SexeCheval.AuHasard;
        [Tooltip("Son âge en années. 0 : tiré entre les deux valeurs ci-dessous.")]
        [SerializeField, Min(0)] int ageAns;
        [SerializeField] Vector2Int agesPossibles = new Vector2Int(3, 12);

        public RaceCheval Race => race;

        // (2026-12-02) un cheval ACHETÉ chez l'éleveur (EleveurChevaux) : sa race choisie, il est au joueur ; la sauvegarde le recrée.
        public bool Achete { get; set; }
        public void MarquerAchete(RaceCheval r)
        {
            race = r;
            Achete = true;
        }

        public SexeCheval Sexe
        {
            get
            {
                if (sexe == SexeCheval.AuHasard) sexe = Random.value < 0.5f ? SexeCheval.Jument : SexeCheval.Etalon;
                return sexe;
            }
        }

        public int AgeAns
        {
            get
            {
                if (ageAns <= 0) ageAns = Random.Range(agesPossibles.x, agesPossibles.y + 1);
                return ageAns;
            }
        }

        // « 6 ans » : à afficher tel quel, déjà traduit. Le sexe se lit sur son symbole (PlancheCheval).
        public string Age => $"{AgeAns} {Langue.T(AgeAns > 1 ? "ans" : "an")}";
    }
}
