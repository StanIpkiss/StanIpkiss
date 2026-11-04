using UnityEngine;

namespace Ranch
{
    // L'AMÉLIORATION DU SAUT (onglet Amélioration de la fiche ; Benjamin, 2026-10-30) : « chaque cheval a un saut max ; au début il est au plus bas. Chaque fois
    // que le joueur réussit sans faute, il gagne un % de saut ; s'il ne réussit pas une fois, il doit attendre pour recommencer ; à 100 %, le cheval atteint
    // son max. » Il faut le Saut acquis (100 %).
    //  - Le même mini-jeu que la séance de Saut (SeanceSaut : monté dans la carrière, sauter le vertical signalé en jaune, 3 sauts), mais la BARRE MONTE :
    //    elle est posée à la hauteur du niveau visé (Cheval.BarreA : de 0,95 m au plus bas à sa hauteur max), et pendant la séance il saute à ce niveau-là.
    //  - SANS FAUTE : 3 sauts réussis → +`gainAmelioration` % (25). UNE faute (barre touchée, manche trop longue) : séance ratée, et l'attente court.
    // Réglages : sur la carrière (Carriere > Saut) ; sa hauteur max : sur le cheval (Cheval > Saut max).
    public class SeanceAmeliorationSaut : SeanceSaut
    {
        public override bool EstAmelioration => true;
        protected override string ObjectifDeManche => "Sauter la barre plus haute sans la toucher";
        protected override int ErreursPermises => 0;

        protected override float NiveauDuCheval() => Cheval.Education.Niveau(Amelioration.Saut);
        protected override float NiveauApresReussite(float avant) => Mathf.Min(100f, avant + Gagne);
        protected override void FaireProgresser(float gain) => Cheval.Education.Progresser(Amelioration.Saut, gain);
        protected override void LancerAttente(float minutes) => Cheval.Education.Attendre(Amelioration.Saut, minutes);
        protected override float AttenteActuelle() => Cheval.Education.AttenteRestante(Amelioration.Saut);
        protected override bool AuMaximum() => Cheval.Education.Niveau(Amelioration.Saut) >= 100f;
        protected override bool PrerequisOk() => Cheval.Education.Niveau(CompetenceDeBase.Saut) >= 100f;

        float Gagne => r != null ? r.gainAmelioration : 25f;
        // Le niveau visé par la séance (le niveau du cheval + le gain) : la barre est posée à sa hauteur, et il saute à ce niveau-là pendant la séance.
        public float Cible { get; private set; }

        public static new string Refus(Cheval cheval, Mains mains)
        {
            if (Courante) return "Une séance est en cours";
            if (cheval.Education.Niveau(CompetenceDeBase.Saut) < 100f) return "Il faut d'abord le Saut";
            if (cheval.Education.AttenteRestante(Amelioration.Saut) > 0f) return "Il se repose";
            return MonteDansLaCarriere(cheval, mains) ? null : "Il faut le monter dans la carrière";
        }
        public static new SeanceAmeliorationSaut Preparer(Cheval cheval, Mains mains) => PreparerDe<SeanceAmeliorationSaut>(cheval, mains);
        public static new SeanceAmeliorationSaut Lancer(Cheval cheval, Mains mains) => LancerDe<SeanceAmeliorationSaut>(cheval, mains);

        protected override void FixerLieu()
        {
            base.FixerLieu();
            Cible = Mathf.Min(100f, Cheval.Education.Niveau(Amelioration.Saut) + Gagne);
            if (obstacle) obstacle.PoserHauteur(Cheval.BarreA(Cible));
        }
    }
}
