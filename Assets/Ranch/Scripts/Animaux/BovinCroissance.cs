using UnityEngine;

namespace Ranch
{
    // Ce que la bête dit à son modèle (CroissanceBovin, CorpsBovin) : où elle en est de sa croissance, et ce qu'elle fait de sa tête.
    public partial class Bovin
    {
        CroissanceBovin croissance;

        // 0 : vient de naître ; 1 : adulte (EstAdulte).
        public float PartCroissance => MinutesCroissance <= 0f ? 1f : Mathf.Clamp01(ageMinutes / MinutesCroissance);

        // 1 : elle grandit normalement ; moins : en mauvaise santé, elle prend du retard (seulement les bêtes qui ont leurs modèles par âge).
        public float RythmeCroissance => croissance && !EstAdulte ? croissance.Rythme(sante) : 1f;

        // Son poids par rapport à celui d'une bête normale de son âge (1 = normal).
        public float PoidsPourSonAge => poids / Mathf.Max(1f, Mathf.Lerp(PoidsNaissance, PoidsDepart, PartCroissance));

        // La tête : 0 levée, 1 au sol (elle broute), entre les deux au bac et au râtelier.
        public float TeteVoulue => activite == Activite.Broute ? (Regarde ? 0f : 1f) : activite == Activite.Boit || activite == Activite.MangeFoin ? 0.55f : 0f;

        // Son modèle vient de changer : les distances au bout de son corps se remesurent.
        public void ModeleChange()
        {
            boutAvant = -1f;
            if (marque != 0) MarqueFer.Poser(this, marque, false);
            // (l'ancien corps, éteint, part à la fin de l'image : s'il portait la corde, le nouveau la reprend)
            if (GetComponentsInChildren<CordeChoisie>(true).Length > 0) CordeChoisie.Mettre(this, false);
        }

        // Son vrai corps (null : une bête sans modèle par âge).
        public CorpsBovin CorpsVivant => croissance ? croissance.Corps : null;

        // Libre, elle va à l'allure de son corps : une petite bête plus lentement qu'une grande, sans que ses pattes s'affolent. Les vitesses des réglages
        // disent toujours laquelle est la plus pressée (aller boire > flâner) ; quand on lui verse de l'eau, elle accourt à pleine vitesse.
        float AllureNaturelle(float vitesse) => CorpsVivant && !accourt ? croissance.Allure(vitesse / Mathf.Max(0.01f, reglages.vitesseErrance)) : vitesse;

        // Libre, elle se tourne à son rythme ; menée, au lasso ou conduite : comme avant.
        protected override float VirageMax => CorpsVivant && (activite == Activite.Errance || activite == Activite.VersAbreuvoir || activite == Activite.Boit
            || activite == Activite.VersRatelier || activite == Activite.MangeFoin) ? croissance.VirageDeMarche * 1.3f : base.VirageMax;

        // Où se mettre au bac : le museau juste au-dessus de l'eau ou du foin, selon la longueur de son corps (au plus, la distance du bac).
        public float DistanceAuBac(float prevue) => CorpsVivant ? Mathf.Clamp(BoutAvantMetres + 0.1f, 0.85f, prevue) : prevue;

        // (essai) comme si elle avait cet âge : 0 = vient de naître, 1 = adulte ; son poids suit : 1 = normal pour son âge, moins = maigre.
        public void EssaiCroissance(float part, float corpulence = 1f)
        {
            ageMinutes = Mathf.Max(0f, part) * MinutesCroissance;
            poids = Mathf.Lerp(PoidsNaissance, PoidsDepart, Mathf.Clamp01(part)) * corpulence;
        }

        // (essai de la clôture) ce qu'elle fait, et lui donner faim
        public bool AuFoin => activite == Activite.MangeFoin;
        public bool VersLeFoin => activite == Activite.VersRatelier;
        public bool ALEau => activite == Activite.Boit;
        public void EssaiFaim(float valeur) => faim = Mathf.Clamp(valeur, 0f, 100f);

        public void EssaiSante(float valeur) => sante = Mathf.Clamp(valeur, 1f, 100f);
    }
}
