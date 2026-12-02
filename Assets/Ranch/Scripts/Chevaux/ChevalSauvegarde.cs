using System;
using UnityEngine;

namespace Ranch
{
    // LA SAUVEGARDE D'UN CHEVAL (2026-11-26, Benjamin : « une mécanique validée doit être dans la sauvegarde » ; Docs/Chevaux.md) : où il est, ses
    // besoins, son endurance, sauvage ou non, sa morphologie, son identité, ses compétences et sa fatigue, sa saleté, son pelage, son licol.
    // Sa selle est sauvée par Sauvegarde (elle sait quelle selle est celle de la scène). La longe, elle, est détachée au chargement.
    [Serializable]
    public class ChevalSauve
    {
        public string chemin, nom;
        public Vector3 position;
        public float rotationY;
        public float faim, soif, sante, endurance = -1f;
        public bool sauvage;
        public float athletique, robuste;
        public int race, sexe, age;
        public float[] niveaux = new float[0];
        public float desensibilisation, tenirCorde, troupeau, fatigue;
        public float[] salete = new float[0], humide = new float[0];
        public Color[] couleurs = new Color[0];
        public float[] pelage = new float[0];
        public bool licol;
        // La selle sur son dos : « depart:<clé> » (celle de la scène), « achetee », ou vide.
        public string selle = "";
        // La séance d'éducation en cours (2026-11-26, Benjamin : « très important ») : -1 aucune ; 0-2 une compétence de compétition
        // (CompetenceCompetition) ; 10 désensibilisation, 11 tenir la corde, 12 diriger le troupeau. Son avancée : manches faites et
        // réussies (et chacune), ou objets atteints / prises / ballons rentrés et erreurs, et le temps qui restait.
        public int seance = -1;
        public int seanceA, seanceB;
        public bool[] manches = new bool[0];
        public float seanceTemps;
        // (2026-12-02) un cheval ACHETÉ chez l'éleveur : il n'est pas dans la scène, la sauvegarde le recrée (le modèle des réglages)
        public bool achete;
    }

    public partial class Cheval
    {
        public ChevalSauve Sauver()
        {
            var s = new ChevalSauve
            {
                // (dans la remorque : remis à côté d'elle, au sol ; son chemin sous la remorque ne se retrouverait pas)
                chemin = Remorque ? name : Sauvegarde.CheminDe(transform), nom = name, position = PlaceHorsRemorque, rotationY = transform.eulerAngles.y,
                faim = faim, soif = soif, sante = sante, sauvage = Sauvage,
                race = (int)race, sexe = (int)Sexe, age = AgeAns, achete = Achete,
            };
            var stats = GetComponent<StatsCheval>();
            if (stats) s.endurance = stats.EnduranceSauvee;
            var morpho = GetComponentInChildren<MorphologieCheval>(true);
            if (morpho) { s.athletique = morpho.PoidsAthletique; s.robuste = morpho.PoidsRobuste; }
            var education = GetComponent<EducationCheval>();
            if (education) education.Sauver(s);
            var sale = GetComponent<Salissure>();
            if (sale) sale.Sauver(s);
            var poil = GetComponent<Pelage>();
            if (poil)
            {
                s.pelage = new float[Pelage.Zones];
                for (int i = 0; i < Pelage.Zones; i++) s.pelage[i] = poil.Zone(i);
            }
            var equipement = GetComponent<EquipementCheval>();
            s.licol = equipement && equipement.Porte(NomPieceLicol);
            return s;
        }

        public const string NomPieceLicol = "Licol_Simple";

        // (le licol se pose à part, avec le modèle des objets du joueur : Sauvegarde)
        public void Restaurer(ChevalSauve s)
        {
            faim = Mathf.Clamp(s.faim, 0f, 100f);
            soif = Mathf.Clamp(s.soif, 0f, 100f);
            sante = Mathf.Clamp(s.sante, 0f, 100f);
            race = (RaceCheval)s.race;
            if (s.sexe > 0) sexe = (SexeCheval)s.sexe;
            if (s.age > 0) ageAns = s.age;
            var bete = GetComponent<BeteSauvage>();
            if (bete) bete.PoserSauvage(s.sauvage);
            var stats = GetComponent<StatsCheval>();
            if (stats && s.endurance >= 0f) stats.RestaurerEndurance(s.endurance);
            var morpho = GetComponentInChildren<MorphologieCheval>(true);
            if (morpho) morpho.Regler(s.athletique, s.robuste);
            // (2026-12-02) son éducation, même si elle n'est pas encore posée sur lui (un cheval recréé : elle se serait perdue)
            Education.Restaurer(s);
            Achete = s.achete;
            var sale = GetComponent<Salissure>();
            if (sale) sale.Restaurer(s);
            var poil = GetComponent<Pelage>();
            if (poil && s.pelage != null)
                for (int i = 0; i < s.pelage.Length && i < Pelage.Zones; i++) poil.Restaurer(i, s.pelage[i]);
            if (corps) corps.enabled = false;
            transform.SetPositionAndRotation(s.position, Quaternion.Euler(0f, s.rotationY, 0f));
            if (corps) corps.enabled = true;
        }
    }
}
