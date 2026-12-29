using UnityEngine;

namespace Ranch
{
    // LE PC DU RANCH DANS LA FORÊT (essai du 2026-12-29, Docs/RanchForet.md ; Benjamin : « copier le ranch », « le menu pour poser, il faut que ça soit nickel ») : la même vue
    // du ranch, la même navigation, le même aperçu. En plus : poser une construction (payée en troncs, seulement là où la forêt est ouverte), et cliquer un morceau de
    // forêt ou un chantier pour choisir qui y va (menuTravail ; l'écran : EcranConstruire). Sans ForetRanch dans la scène, rien ne change.
    public partial class PosteDeGestion
    {
        ConstructionRanch constructionAPoser;
        TravailRanch menuTravail;

        // La forêt de cette propriété (null : un ranch normal).
        public ForetRanch Foret => ForetRanch.Actuelle && ForetRanch.Actuelle.Zone == zone ? ForetRanch.Actuelle : null;

        public TravailRanch TravailDuMenu => menuTravail;
        public bool MenuOuvert => menu || menuTravail;

        void SuivreForet(bool vue)
        {
            if (Foret) Foret.MontrerAuPC(vue, vue && EnPose);
        }

        // Une carte de la colonne « Construire » : la construction suit la souris dans la vue.
        public void PrendreConstruction(ConstructionRanch c)
        {
            frameClicUI = Time.frameCount;
            if (!Foret || !c || !c.modele || !Foret.Assez(c)) { SonsInterface.Sons.commun.refus.Jouer(); return; }
            Annuler();
            constructionAPoser = c;
            Deplacable.EmpriseDe(c.modele, out centreFantome, out tailleFantome);
            if (c.modele.TryGetComponent<Deplacable>(out var sienne)) { centreFantome = sienne.CentreEmprise; tailleFantome = sienne.Emprise; }
            // la façade vers la caméra
            rotationFantome = AngleAligne((zone ? zone.transform.eulerAngles.y : 0f) + (c.demiTour ? 0f : 180f));
            mode = ModePC.Reorganiser;
            zone.Afficher(true);
        }

        void PoserConstruction(Vector3 sol, bool clic, bool tourner)
        {
            var c = constructionAPoser;
            if (!Foret || !Foret.Assez(c)) { Annuler(); return; }
            if (tourner) rotationFantome = (rotationFantome + 90f) % 360f;
            var rotation = Quaternion.Euler(0f, rotationFantome, 0f);
            Vector3 position = sol - rotation * new Vector3(centreFantome.x, 0f, centreFantome.y);
            // un pâturage : il se colle à son voisin, et garde son passage libre devant lui, comme d'habitude
            var enclos = c.modele.GetComponent<PaturageCloture>();
            if (enclos) PoseCloture.Coller(enclos, null, position, rotationFantome, aimantCloture,
                p => EstValide(Deplacable.EmpriseDe(p, rotationFantome, centreFantome, tailleFantome), enclos, p, rotationFantome), out position);
            var rectangle = Deplacable.EmpriseDe(position, rotationFantome, centreFantome, tailleFantome);
            position.y = HauteurDePose(rectangle, new Vector3(rectangle.centre.x, 0f, rectangle.centre.y), out _);
            bool valide = EstValide(rectangle, enclos, position, rotationFantome);
            nomAffiche = c.nom;
            contour.enabled = true;
            Tracer(enclos ? enclos.PlaceA(position, rotationFantome) : rectangle, valide ? couleurValide : couleurInvalide);
            MontrerApercu(c.modele, position, rotationFantome);
            if (!clic) return;
            if (!valide) { SonsInterface.Sons.commun.refus.Jouer(); return; }
            var chantier = Foret.Commencer(c, position, rotation);
            contour.enabled = false;
            Annuler();
            if (!chantier) return;
            SonsInterface.Sons.commun.clic.Jouer();
            if (chantier.Fini) return;   // (un champ : rien à monter)
            // il reste à choisir qui le monte
            menuTravail = chantier;
            RecentrerSur(chantier.Emprise);
        }

        // Rien en main : un chantier ou un morceau encore en forêt sous la souris s'entoure ; un clic ouvre son menu. Vrai : c'était pour lui.
        bool SurvolerForet(Vector3 sol, bool clic, bool surUI)
        {
            var foret = Foret;
            if (!foret) return false;
            if (menuTravail && (!menuTravail.isActiveAndEnabled || menuTravail.Fini)) menuTravail = null;
            TravailRanch survole = null;
            if (!surUI)
            {
                var element = ElementSous(sol);
                survole = element ? element.GetComponent<TravailRanch>() : foret.MorceauFermeA(sol);   // (un chantier, un champ de foin)
                if (element && !survole)
                {
                    if (clic) menuTravail = null;   // (un bâtiment : son menu à lui)
                    return false;
                }
            }
            var montre = survole ? survole : menuTravail;
            if (!montre) return false;
            contour.enabled = true;
            Tracer(montre.Emprise, montre == menuTravail ? CouleurMenu : couleurSurvol);
            nomAffiche = survole && survole != menuTravail ? survole.Nom : null;
            if (!clic) return true;
            menu = null;
            // (« Le ranch qui grandit » : la forêt, c'est le voisin qui l'ouvre ; ses hommes à lui n'y vont pas)
            if (survole is MorceauForet && foret.Reglages.foretAuVoisin) { menuTravail = null; return true; }
            menuTravail = survole;
            if (survole) RecentrerSur(survole.Emprise);
            return true;
        }

        public void Envoyer(Employe homme, bool oui)
        {
            frameClicUI = Time.frameCount;
            if (!menuTravail || !homme) return;
            if (oui) homme.EnvoyerAuTravail(menuTravail);
            else if (homme.Travail == menuTravail) homme.EnvoyerAuTravail(null);
        }
    }
}
