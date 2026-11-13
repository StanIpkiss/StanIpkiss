using UnityEngine;
using UnityEngine.InputSystem;

namespace Ranch
{
    // La cabine d'essayage d'une boutique (2026-11-09, choix de Benjamin : « cabine d'essayage d'abord ») : le joueur dit « Oui, je veux
    // tester » au commerçant → son personnage apparaît au milieu de la boutique, vu à la 3e personne (la caméra tourne autour : clic
    // droit, molette ; M : il marche), l'interface du jeu est cachée, le menu des habits s'ouvre en mode essayage (Chapeau, Haut,
    // Pantalon, Chaussures, Lunettes). « Terminer » ou Échap referme tout, le joueur reprend la main là où il était.
    // La tenue essayée est gardée pour la partie (Tenue) ; son vrai corps (Joueur.fbx, tenue fixe) ne change pas encore : étape suivante.
    // Le joueur est bloqué comme par un menu (Mains.MiniJeuEnCours, MenuOuvert, RegardBloque ; curseur libre) : son corps est caché.
    //
    // ACHETER (2026-11-11, Benjamin : « il n'y a pas de bouton pour acheter » ; prix : lunettes 15-20 €, chapeaux 40-50, pantalons 60-70,
    // hauts 70-80, réglés dans ReglagesRanch) : le joueur essaie sur une COPIE de sa tenue (essai) ; chaque vêtement a son prix
    // (Prix : la fourchette de sa sorte, répartie sur les modèles du catalogue) ; ce qu'il porte et ne possède pas encore fait le total
    // (APayer) ; « Acheter » paie (Argent) et le garde (Possedes, Tenue = l'essai). En partant, ce qui n'est pas payé est retiré : il
    // retrouve sa tenue pour ces emplacements-là (les couleurs, elles, sont gratuites). Possédés au départ : ce que porte sa tenue.
    public class CabineEssayage : MonoBehaviour
    {
        // La tenue du joueur et ce qu'il possède : la GARDE-ROBE (GardeRobe, sauvegardée, 2026-11-11).
        public static ProfilPnj Tenue => dernierCatalogue ? GardeRobe.Tenue(dernierCatalogue) : null;
        static CataloguePiecesPnj dernierCatalogue;

        static CabineEssayage ouverte;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void RemettreAZero() { ouverte = null; dernierCatalogue = null; }

        // Les emplacements qui s'achètent ici.
        static CataloguePiecesPnj.Emplacement[] Vendus => GardeRobe.Vetements;

        ProfilPnj essai;
        CataloguePiecesPnj catalogue;

        // ARMOIRE (2026-11-11) : la même cabine, mais seulement les vêtements qu'il possède, sans prix ni caisse ; ce qu'il choisit est
        // gardé en partant (ArmoireVetements).
        public bool GardeRobeSeulement { get; private set; }

        // Un vêtement possédé = une pièce dans une couleur (GardeRobe) : la couleur portée à cet emplacement.
        static Color CouleurDe(ProfilPnj f, CataloguePiecesPnj.Emplacement e) => e == CataloguePiecesPnj.Emplacement.Lunettes ? Color.clear : f.CouleurVetement(e);
        public static bool PossedeUneCouleur(CataloguePiecesPnj cat, GameObject piece) => GardeRobe.PossedeUneCouleur(cat, piece);
        public static bool Possede(CataloguePiecesPnj cat, GameObject piece, Color couleur) => GardeRobe.Possede(cat, piece, couleur);

        // Le prix d'un vêtement : la fourchette de sa sorte (ReglagesRanch), du premier modèle du catalogue (le moins cher) au dernier.
        public static int Prix(CataloguePiecesPnj cat, GameObject piece)
        {
            if (!piece || !cat) return 0;
            var r = ReglagesRanch.Charges;
            foreach (var e in Vendus)
            {
                var pieces = cat.PiecesDe(e);
                int i = pieces == null ? -1 : System.Array.IndexOf(pieces, piece);
                if (i < 0) continue;
                int sorte = e switch
                {
                    CataloguePiecesPnj.Emplacement.Lunettes => 0,
                    CataloguePiecesPnj.Emplacement.Chapeau => 1,
                    CataloguePiecesPnj.Emplacement.Pantalon => 2,
                    CataloguePiecesPnj.Emplacement.Haut => 3,
                    _ => 4,
                };
                var f = r ? r.FourchetteVetement(sorte) : new Vector2Int(20, 20);
                float t = pieces.Length > 1 ? i / (float)(pieces.Length - 1) : 0f;
                return Mathf.RoundToInt(Mathf.Lerp(f.x, f.y, t));
            }
            return 0;
        }

        // Ce que le joueur porte dans la cabine et ne possède pas encore : le total à payer.
        public int APayer
        {
            get
            {
                int total = 0;
                if (!essai) return 0;
                foreach (var e in Vendus)
                {
                    var piece = essai.PieceDe(e);
                    if (!Possede(catalogue, piece, CouleurDe(essai, e))) total += Prix(catalogue, piece);
                }
                return total;
            }
        }

        // « Acheter » : vrai si c'est payé (sinon : rien à payer ou pas assez d'argent).
        public bool Acheter()
        {
            int total = APayer;
            if (total <= 0 || Argent.Solde < total || !Argent.Depenser(total)) return false;
            foreach (var e in Vendus)
            {
                var piece = essai.PieceDe(e);
                if (piece) GardeRobe.Donner(catalogue, piece, CouleurDe(essai, e));   // à lui, dans cette couleur, sauvegardé
            }
            PlaytestTracker.NoterAchat("Vêtements", 1, total);
            GarderLaTenue();
            return true;
        }

        // La tenue du joueur = l'essai, sauf les emplacements pas payés (il retrouve ce qu'il avait) ; les couleurs sont gratuites.
        void GarderLaTenue()
        {
            var actuelle = GardeRobe.Tenue(catalogue);
            if (!essai || !actuelle) return;
            var gardee = Instantiate(essai);
            gardee.name = "Tenue du joueur";
            foreach (var e in Vendus)
            {
                if (Possede(catalogue, essai.PieceDe(e), CouleurDe(essai, e))) continue;
                gardee.Mettre(e, actuelle.PieceDe(e));
                if (e != CataloguePiecesPnj.Emplacement.Lunettes) gardee.MettreCouleurVetement(e, actuelle.CouleurVetement(e));
            }
            GardeRobe.Porter(gardee);   // sa tenue, sauvegardée
        }

        Mains mains;
        Camera cameraJoueur;
        GameObject mannequin, cameraCabine;
        MenuCreationPersonnage menu;
        int imageOuverture;

        // L'armoire du joueur : ses vêtements, devant elle.
        public static void OuvrirArmoire(Mains mains, Transform armoire, CataloguePiecesPnj catalogue)
        {
            Ouvrir(mains, null, catalogue, armoire);
        }

        public static void Ouvrir(Mains mains, Transform commerce, CataloguePiecesPnj catalogue, Transform armoire = null)
        {
            if (ouverte || !mains) return;
            if (!catalogue || !catalogue.prefabPersonnage)
            {
                Debug.LogWarning("Cabine d'essayage : pas de catalogue ou pas de personnage modulable (prefabPersonnage du catalogue).");
                return;
            }
            ouverte = new GameObject("Cabine d'essayage").AddComponent<CabineEssayage>();
            ouverte.GardeRobeSeulement = armoire;
            ouverte.Preparer(mains, commerce, catalogue, armoire);
        }

        void Preparer(Mains m, Transform commerce, CataloguePiecesPnj catalogue, Transform armoire)
        {
            mains = m;
            imageOuverture = Time.frameCount;
            this.catalogue = catalogue;
            dernierCatalogue = catalogue;
            essai = Instantiate(GardeRobe.Tenue(catalogue));
            essai.name = "Essai du joueur";

            // le personnage du joueur, au milieu de la pièce, face à la porte (sinon devant le joueur)
            Vector3 place = mains.transform.position + mains.transform.forward * 2f;
            Quaternion regard = Quaternion.LookRotation(-Vector3.ProjectOnPlane(mains.transform.forward, Vector3.up));
            var sol = commerce ? commerce.Find("PieceRdc/Sol") : null;
            var porte = commerce ? commerce.Find("PieceRdc/PorteDedans") : null;
            if (sol)
            {
                place = sol.position + Vector3.up * 0.05f;
                if (porte) regard = Quaternion.LookRotation(Vector3.ProjectOnPlane(porte.position - place, Vector3.up).normalized);
                place = Vector3.Lerp(place, porte ? porte.position : place, 0.35f);   // un peu vers la porte : de la place pour la caméra
                if (porte) place.y = porte.position.y;
            }
            if (armoire)
            {
                // devant l'armoire, tourné vers la pièce (dos à l'armoire)
                Vector3 devant = Vector3.ProjectOnPlane(armoire.forward, Vector3.up).normalized;
                if (devant.sqrMagnitude < 0.01f) devant = Vector3.forward;
                place = armoire.position + devant * 1.4f;
                place.y = mains.transform.position.y;
                regard = Quaternion.LookRotation(devant);
            }
            mannequin = Instantiate(catalogue.prefabPersonnage, place, regard);
            mannequin.name = "Le joueur (essayage)";
            var apparence = mannequin.GetComponent<ApparencePnj>();
            if (apparence) apparence.Profil = essai;

            // la caméra de la cabine ; celle du joueur s'éteint
            cameraJoueur = mains.CameraJoueur ? mains.CameraJoueur.GetComponent<Camera>() : null;
            cameraCabine = new GameObject("Caméra de la cabine");
            var camera = cameraCabine.AddComponent<Camera>();
            camera.nearClipPlane = 0.05f;
            if (cameraJoueur)
            {
                camera.fieldOfView = cameraJoueur.fieldOfView;
                camera.cullingMask = cameraJoueur.cullingMask | (1 << Mathf.Max(0, LayerMask.NameToLayer(CorpsJoueur.CalqueTete)));
                cameraJoueur.enabled = false;
            }
            UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(camera).renderPostProcessing = true;
            var orbite = cameraCabine.AddComponent<CameraCreateur>();
            orbite.Viser(mannequin.transform, 1.5f, 2.6f);   // au centre de la moitié gauche (la feuille prend la droite jusqu'au milieu)

            // ce qu'il tient en main ne se voit pas dans la vue d'habillage (Benjamin, 2026-11-12) : ses rendus éteints, rallumés en sortant
            CacherCeQuIlTient();

            // bloqué comme par un menu ; l'interface du jeu cachée
            mains.MiniJeuEnCours = true;
            mains.MenuOuvert = true;
            if (mains.Joueur) mains.Joueur.RegardBloque = true;
            InterfaceJeu.Masquer(true);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            SonsInterface.Sons.pancartes.prise.Jouer();   // le son d'ouverture des menus du jeu
            menu = gameObject.AddComponent<MenuCreationPersonnage>();
            menu.essayage = true;
            menu.garderobe = GardeRobeSeulement;
            menu.Personnage = apparence;
            menu.Fiche = essai;
            menu.quandTermine = Fermer;
            menu.Cabine = this;
        }

        readonly System.Collections.Generic.List<Renderer> rendusCaches = new System.Collections.Generic.List<Renderer>();

        void CacherCeQuIlTient()
        {
            var objets = new System.Collections.Generic.List<Component>();
            if (mains.Inventaire && mains.Inventaire.EnMain is Component enMain && enMain) objets.Add(enMain);
            if (mains.Recipient && mains.Recipient.EnMain) objets.Add(mains.Recipient);
            foreach (var objet in objets)
                foreach (var rendu in objet.GetComponentsInChildren<Renderer>())
                    if (rendu.enabled) { rendu.enabled = false; rendusCaches.Add(rendu); }
        }

        void Update()
        {
            var clavier = Keyboard.current;
            if (clavier != null && Time.frameCount > imageOuverture + 1 && clavier.escapeKey.wasPressedThisFrame) Fermer();
        }

        void Fermer()
        {
            if (ouverte != this) return;
            ouverte = null;
            GarderLaTenue();   // ce qui n'est pas payé est retiré
            foreach (var rendu in rendusCaches) if (rendu) rendu.enabled = true;
            rendusCaches.Clear();
            SonsInterface.Sons.pancartes.raccrochage.Jouer();
            if (essai) Destroy(essai);
            if (mannequin) Destroy(mannequin);
            if (cameraCabine) Destroy(cameraCabine);
            if (cameraJoueur) cameraJoueur.enabled = true;
            if (mains)
            {
                mains.MiniJeuEnCours = false;
                mains.MenuOuvert = false;
                if (mains.Joueur) mains.Joueur.RegardBloque = false;
            }
            InterfaceJeu.Masquer(false);
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
            Destroy(gameObject);   // le menu (et sa feuille) avec
        }
    }
}
