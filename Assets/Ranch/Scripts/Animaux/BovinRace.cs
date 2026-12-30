using UnityEngine;

namespace Ranch
{
    // UNE BÊTE DE RACE (prototype du 2026-12-30, Docs/Croisement.md). Son poids est celui de sa race : il monte jusqu'à l'âge adulte, puis ne bouge plus.
    // Dans l'enclos des croisements, elle mange le mélange de la mangeoire (MangeoireMelange), puis la vache porte un veau dont la race vient des deux parents
    // ET du mélange (EnclosCroisement). Sans race (tout le reste du jeu) : rien ne change. PAS SAUVÉ tant que la mécanique n'est pas validée (accord du 2026-12-30).
    public partial class Bovin
    {
        RaceBovin race, raceDuVeau;
        public RaceBovin Race => race;

        // La mère, puis son veau (une naissance chez les bêtes de race).
        public static event System.Action<Bovin, Bovin> VeauDeRaceNe;

        // Appelé juste après Instantiate (avant Start).
        public void PreparerRace(RaceBovin sienne) => race = sienne;

        float FacteurSexe => race && sexe == Sexe.Taureau ? race.reglages.facteurTaureau : 1f;
        float Appetit => race ? race.appetit : 1f;

        // Le corps d'un veau, sans la bête (la photo d'une race : MangeoireMelange).
        public CorpsBovin ModeleVeau => croissance ? croissance.ModeleVeau : null;

        // Son poids suit sa race (réglé dans l'inspecteur pendant le jeu : on le voit tout de suite).
        void EvoluerSelonLaRace() => poids = Mathf.Lerp(PoidsNaissance, PoidsDepart, PartCroissance);

        // ───── Le mélange de la mangeoire ─────

        // La mangeoire est pleine et c'est pour elle : elle y va et finit sa part, même sans faim. Vrai : rien d'autre à choisir.
        bool ChoisirLeMelange()
        {
            var mangeoire = race ? MangeoireMelange.De(paturage) : null;
            if (!mangeoire || !mangeoire.Attend(this)) return false;
            if (activite == Activite.MangeFoin) return true;
            if (activite != Activite.Errance && activite != Activite.Broute) return false;
            if (PlaceAuBac(false)) AllerRatelier();
            return activite == Activite.VersRatelier;
        }

        // Faux : ce n'est pas la mangeoire du mélange, elle mange comme les autres.
        bool MangerLeMelange(Nourriture nourriture)
        {
            var mangeoire = race ? MangeoireMelange.De(paturage) : null;
            if (!mangeoire) return false;
            faim += mangeoire.Manger(this, Time.deltaTime) * nourriture.valeurNutritive;
            return true;
        }

        // ───── Croiser ─────

        // Pourquoi elle ne peut pas être croisée (null : elle peut). Une phrase pour le joueur (Langue).
        public string RefusCroisement()
        {
            bool vache = sexe == Sexe.Vache;
            string Dire(string pourElle, string pourLui) => vache ? $"La vache {pourElle}." : $"Le taureau {pourLui}.";
            if (!EstAdulte) return Dire("est trop jeune", "est trop jeune");
            if (race.croisee) return Dire("est déjà croisée", "est déjà croisé");
            if (gestationRestante > 0f) return Dire("est déjà pleine", "est déjà pris");
            if (reposRestant > 0f) return Dire("se remet de son vêlage", "se repose");
            return sante < race.reglages.santeMin ? Dire("n'est pas en bonne santé", "n'est pas en bonne santé") : null;
        }

        // En deux ou trois mots, pour la fiche du lasso (FicheLasso) et la mangeoire (MangeoireMelange) : prête, ou ce qui l'en empêche.
        public string EtatPourCroiser(out bool prete)
        {
            prete = RefusCroisement() == null;
            if (prete) return sexe == Sexe.Vache ? "Prête à croiser" : "Prêt à croiser";
            if (!EstAdulte) return "Trop jeune";
            if (race.croisee) return "Déjà croisé";
            if (gestationRestante > 0f) return "Pleine";
            return reposRestant > 0f ? "Se repose" : "Pas en bonne santé";
        }

        public void Feconder(RaceBovin veau)
        {
            raceDuVeau = veau;
            gestationRestante = MinutesGestation;
        }

        // Où naît le veau : à côté d'elle, dans son enclos.
        Vector3 PlaceDuVeau()
        {
            Vector3 derriere = transform.position - transform.forward * 1.5f;
            if (!race || !paturage) return derriere;
            foreach (var cote in new[] { -transform.forward, transform.right, -transform.right, transform.forward })
            {
                Vector3 p = transform.position + cote * 1.8f;
                if (paturage.Contient(p, 0.8f)) return p;
            }
            return paturage.Contient(transform.position) ? paturage.transform.position : derriere;
        }

        void NaitreDeRace(Bovin veau)
        {
            if (!race) return;
            veau.PreparerRace(raceDuVeau ? raceDuVeau : race);
            raceDuVeau = null;
            VeauDeRaceNe?.Invoke(this, veau);
        }
    }
}
