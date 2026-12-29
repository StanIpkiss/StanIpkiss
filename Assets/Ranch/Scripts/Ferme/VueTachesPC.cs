using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Ranch
{
    // Les tâches d'un salarié, sur la vue iso du PC (2026-11-22, maquette validée « PC du ranch » ; revu le 2026-11-27, maquette validée
    // « Tâches des employés » ; Docs/Employes.md). Une tâche = UNE ZONE + jusqu'à 2 choses à REMPLIR + EN PLUS « Ramasser les œufs ».
    // À droite, un panneau : le salarié, « Tâche 1 / Tâche 2 », puis dans l'ordre :
    //   1. Où il travaille (la zone) ;
    //   2. Ce qu'il fait : des cases à cocher, « Remplir · 2 au plus » puis « Ramasser · en plus » ; « Continuer » passe aux objets ;
    //   puis pour chaque chose cochée : où il prend son objet (3) et sa provision ou, pour les œufs, où il range les paniers pleins (4).
    // Un clic sur une étape ouvre sa liste juste dessous (le choix fait en vert, avec ✓) ; on choisit dans la liste ou en cliquant dans la
    // vue, et l'étape suivante s'ouvre.
    // Sur la vue :
    // - ce qu'on peut choisir à l'étape ouverte : entouré de pointillés blancs qui tournent, son nom dans une pastille (bord doré, cliquable) ;
    //   sous la souris : trait doré plein. Un petit objet se vise aussi à côté (ReglagesRanch.margeClicPC) ;
    // - ce qui est déjà choisi : trait vert, nom dans une pastille verte ;
    // - le TRAJET de la tâche : les arrêts numérotés à la suite, chose après chose, et le geste de chacun ;
    // - une icône de stock sur chaque poulailler ou pâturage qui a un rangement dedans.
    // Les pastilles ne se chevauchent pas : déplacée, une pastille est reliée à sa chose par un trait. La caméra s'approche de ce qui compte
    // à l'étape ouverte (toute la propriété pour choisir la zone).
    // Chaque clic dans la vue s'écrit dans Logs/Tests/clics_pc.txt (éditeur) : ce que le rayon touche et ce qui est choisi.
    public class VueTachesPC : MonoBehaviour
    {
        const float LargeurPanneau = 390f;
        // Les étapes ouvertes : 1 la zone, 2 ce qu'il fait ; 10 + 2i : le rangement du travail i ; 11 + 2i : sa provision.
        const int EtapeZone = 1, EtapeQuoi = 2, EtapeTravaux = 10;
        const int TravauxMax = Employe.RemplirMax + 1;

        PosteDeGestion poste;
        RectTransform vue;
        TraceurUI traceur;
        RectTransform calqueEtiquettes;

        Employe employe;
        int tacheIndex;
        int etapeOuverte = 1;
        Component survolee;
        string formeCadrage;

        // le panneau
        GameObject panneau;
        (Image fond, Image photo, TMP_Text initiale) avatar;
        TMP_Text nom, loyaute, pret;
        Image fondPret;
        Button[] boutonsTache = new Button[2];
        TMP_Text[] libellesTache = new TMP_Text[2];
        Etape etapeZone, etapeQuoi;
        readonly (TMP_Text titre, Etape prise, Etape provision)[] blocs = new (TMP_Text, Etape, Etape)[TravauxMax];
        Button retirer, continuer;
        ScrollRect defilement;
        // l'étape montrée la dernière fois : quand une autre s'ouvre, le panneau défile jusqu'à elle
        int etapeMontree = -1;

        class Etape
        {
            public Button bouton;
            public Image filet, rond;
            public TMP_Text numero, libelle, valeur;
            public RectTransform liste;
            public readonly List<(Component chose, Button bouton, TMP_Text libelle)> choix = new List<(Component, Button, TMP_Text)>();
            public readonly List<GameObject> autres = new List<GameObject>();
            public string forme;
            public string chiffre;
        }

        public static VueTachesPC Creer(RectTransform contenu, PosteDeGestion poste)
        {
            var rect = FabriqueUI.Rect("VueTaches", contenu);
            FabriqueUI.Etirer(rect);
            var v = rect.gameObject.AddComponent<VueTachesPC>();
            v.poste = poste;
            v.vue = rect;
            v.Construire();
            rect.gameObject.SetActive(false);
            return v;
        }

        // ───── La construction ─────

        void Construire()
        {
            // les traits et les pastilles, sur la partie de la vue à gauche du panneau
            var calque = FabriqueUI.Rect("Calque", vue);
            FabriqueUI.Etirer(calque);
            calque.offsetMax = new Vector2(-LargeurPanneau, 0f);
            // ce qui sort de la vue (une armoire hors du cadre) est coupé à son bord, sans déborder sur le panneau ni la barre du haut
            calque.gameObject.AddComponent<RectMask2D>();
            traceur = TraceurUI.Creer(calque, "Traits");
            calqueEtiquettes = FabriqueUI.Rect("Etiquettes", calque);
            FabriqueUI.Etirer(calqueEtiquettes);

            // le panneau, à droite
            var fond = FabriqueUI.Panneau(vue, "Panneau", KitPC.Carte);
            fond.raycastTarget = true;
            panneau = fond.gameObject;
            var rp = fond.rectTransform;
            rp.anchorMin = new Vector2(1f, 0f);
            rp.anchorMax = Vector2.one;
            rp.pivot = new Vector2(1f, 0.5f);
            rp.offsetMin = new Vector2(-LargeurPanneau, 0f);
            rp.offsetMax = Vector2.zero;
            var bord = FabriqueUI.Panneau(fond.transform, "Bord", KitPC.Filet);
            bord.rectTransform.anchorMin = Vector2.zero;
            bord.rectTransform.anchorMax = new Vector2(0f, 1f);
            bord.rectTransform.sizeDelta = new Vector2(1.5f, 0f);

            var defile = FabriqueUI.Rect("Defile", fond.transform);
            FabriqueUI.Etirer(defile);
            defile.gameObject.AddComponent<RectMask2D>();
            defile.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.001f);
            var pile = KitPC.Pile(defile, "Pile", 12f, new RectOffset(20, 20, 20, 24));
            pile.anchorMin = new Vector2(0f, 1f);
            pile.anchorMax = Vector2.one;
            pile.pivot = new Vector2(0.5f, 1f);
            pile.sizeDelta = Vector2.zero;
            pile.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var scroll = defile.gameObject.AddComponent<ScrollRect>();
            defilement = scroll;
            scroll.viewport = defile;
            scroll.content = pile;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 35f;

            // le salarié
            var tete = KitPC.Rangee(pile, "Tete", 12f, 54f);
            avatar = KitPC.Avatar(tete, 54f);
            var noms = KitPC.Pile(tete, "Noms", 0f);
            KitPC.Taille(noms, -1f, -1f, true);
            nom = KitPC.Texte(noms, "Nom", "", 21f, KitPC.Encre, StyleRanch.Titre, TextAlignmentOptions.Left, 28f);
            loyaute = KitPC.Texte(noms, "Loyaute", "", 15f, KitPC.Or, StyleRanch.Grasse, TextAlignmentOptions.Left, 20f);

            // Tâche 1 / Tâche 2
            var choixTache = KitPC.Panneau(pile, "ChoixTache", KitPC.Beige, null, 2.4f);
            KitPC.Taille(choixTache, -1f, 44f);
            var rangee = KitPC.Rangee(choixTache.transform, "Rangee", 6f, -1f, true);
            FabriqueUI.Etirer(rangee);
            rangee.GetComponent<HorizontalLayoutGroup>().padding = new RectOffset(4, 4, 4, 4);
            rangee.GetComponent<HorizontalLayoutGroup>().childForceExpandHeight = true;
            for (int i = 0; i < 2; i++)
            {
                int index = i;
                var (b, l) = KitPC.Bouton(rangee, "Tache" + (i + 1), "", KitPC.Beige, 14.5f, 36f);
                b.onClick.AddListener(() => ChoisirTache(index));
                boutonsTache[i] = b;
                libellesTache[i] = l;
            }

            // 1. la zone ; 2. ce qu'il fait (cases à cocher)
            etapeZone = ConstruireEtape(pile, EtapeZone, "1");
            etapeQuoi = ConstruireEtape(pile, EtapeQuoi, "2");
            (continuer, _) = KitPC.Bouton(etapeQuoi.liste, "Continuer", "Continuer", KitPC.Carte, 14.5f, 36f);
            continuer.onClick.AddListener(() => etapeOuverte = Suivante());

            // pour chaque chose cochée : son titre, où il prend son objet, sa provision
            for (int i = 0; i < TravauxMax; i++)
            {
                // (2026-11-27, Benjamin : « c'est encore le bordel, faut que ça soit simple » : un titre court, sans numéros aux sous-étapes)
                var titre = KitPC.Texte(pile, "Travail" + (i + 1), "", 19f, KitPC.Encre, StyleRanch.Titre, TextAlignmentOptions.Left, 28f);
                blocs[i] = (titre, ConstruireEtape(pile, EtapeTravaux + 2 * i, ""), ConstruireEtape(pile, EtapeTravaux + 2 * i + 1, ""));
            }
            // (« Sa tournée » retirée le 2026-11-27 à la demande de Benjamin : « ça ne sert à rien »)

            // tâche prête, ou incomplète
            fondPret = StyleRanch.Arrondi(pile, "Pret", KitPC.VertClair, 2.4f);
            KitPC.Taille(fondPret, -1f, 42f);
            pret = KitPC.Texte(fondPret.transform, "Texte", "", 15.5f, KitPC.Vert, StyleRanch.Grasse);
            FabriqueUI.Etirer(pret.rectTransform);
            pret.margin = new Vector4(14f, 0f, 14f, 0f);

            (retirer, _) = KitPC.Bouton(pile, "Retirer", "Retirer cette tâche", KitPC.Carte, 15f, 38f);
            retirer.onClick.AddListener(RetirerTache);
            // (« Renvoyer » est sur la carte du salarié, onglet Salariés : 2026-11-22, Benjamin)
        }

        Etape ConstruireEtape(Transform pile, int code, string chiffre)
        {
            var e = new Etape { chiffre = chiffre };
            var bouton = FabriqueUI.Bouton(pile, "Etape" + code, "", 14, KitPC.Papier);
            KitPC.Taille(bouton, -1f, 74f);
            KitPC.Habiller(bouton, KitPC.Papier);
            e.bouton = bouton;
            e.filet = bouton.transform.Find("Filet").GetComponent<Image>();
            e.rond = FabriqueUI.Panneau(bouton.transform, "Rond", new Color(0.9f, 0.855f, 0.776f));
            e.rond.sprite = IconesDessinees.Cercle();
            FabriqueUI.Placer(e.rond.rectTransform, new Vector2(0f, 0.5f), new Vector2(12f, 0f), new Vector2(34f, 34f));
            e.numero = KitPC.Texte(e.rond.transform, "Numero", chiffre, 15f, KitPC.Brun, StyleRanch.Titre, TextAlignmentOptions.Center);
            FabriqueUI.Etirer(e.numero.rectTransform);
            // (2026-11-27, Benjamin : « grossis les titres, faut que ce soit plus visible » : 11,5 → 15, en brun foncé)
            // (puis « mets-les en gras noir »)
            e.libelle = KitPC.Texte(bouton.transform, "Etape", "", 15f, KitPC.Encre, StyleRanch.Grasse, TextAlignmentOptions.TopLeft);
            e.libelle.fontStyle = FontStyles.UpperCase | FontStyles.Bold;
            e.libelle.characterSpacing = 2f;
            FabriqueUI.Etirer(e.libelle.rectTransform);
            e.libelle.margin = new Vector4(58f, 11f, 10f, 0f);
            e.valeur = KitPC.Texte(bouton.transform, "Valeur", "", 16.5f, KitPC.Encre, StyleRanch.Grasse, TextAlignmentOptions.BottomLeft);
            FabriqueUI.Etirer(e.valeur.rectTransform);
            e.valeur.margin = new Vector4(58f, 0f, 10f, 12f);
            e.valeur.textWrappingMode = TextWrappingModes.NoWrap;
            e.valeur.overflowMode = TextOverflowModes.Ellipsis;
            bouton.onClick.AddListener(() => etapeOuverte = etapeOuverte == code ? 0 : code);
            e.liste = KitPC.Pile(pile, "Liste" + code, 6f, new RectOffset(44, 0, 0, 2));
            return e;
        }

        // ───── Montrer, cacher ─────

        public void Montrer(Employe e)
        {
            employe = e;
            survolee = null;
            etapeMontree = -1;
            formeCadrage = null;
            boites.Clear();
            // la première tâche pas prête (la 2e si la 1re l'est)
            tacheIndex = e.TacheComplete(0) && e.TachesMax > 1 && !e.TacheComplete(1) ? 1 : 0;
            etapeOuverte = Suivante();
            if (etapeOuverte == 0 && !Zone) etapeOuverte = EtapeZone;
            gameObject.SetActive(true);
        }

        public void Cacher()
        {
            employe = null;
            if (traceur) traceur.Vider();
            gameObject.SetActive(false);
        }

        // Échap : ferme d'abord la liste ouverte (vrai : c'est fait).
        public bool Echap()
        {
            if (etapeOuverte == 0) return false;
            etapeOuverte = 0;
            return true;
        }

        // Faux si ses morceaux ont été perdus (scripts recompilés pendant le Play) : voir EcranPC.Cassee.
        public bool Entiere => panneau && etapeZone != null && etapeZone.bouton && traceur;

        Component Zone => employe ? employe.ZoneDeTache(tacheIndex) : null;
        List<TacheEmploye> Travaux => employe ? employe.TravauxDe(tacheIndex) : new List<TacheEmploye>();

        // Le travail de l'étape ouverte (3 ou 4 d'une chose cochée ; null : une autre étape).
        TacheEmploye TravailDe(int etape)
        {
            if (etape < EtapeTravaux) return null;
            int i = (etape - EtapeTravaux) / 2;
            var travaux = Travaux;
            return i < travaux.Count ? travaux[i] : null;
        }
        static bool EstProvision(int etape) => etape >= EtapeTravaux && (etape - EtapeTravaux) % 2 == 1;

        // Le sens d'une étape pour les noms et les précisions : 1 zone, 3 ce qu'il fait, 2 le rangement, 4 la provision.
        static int Sens(int etape) => etape == EtapeZone ? 1 : etape == EtapeQuoi ? 3 : etape < EtapeTravaux ? 0 : EstProvision(etape) ? 4 : 2;

        // La prochaine étape à choisir (0 : tout est choisi).
        int Suivante()
        {
            if (!employe) return 0;
            if (!Zone) return EtapeZone;
            var travaux = Travaux;
            if (travaux.Count == 0) return EtapeQuoi;
            for (int i = 0; i < travaux.Count; i++)
            {
                var t = travaux[i];
                if (!t.Prise || !TacheEmploye.PriseConvient(t.type, t.Prise)) return EtapeTravaux + 2 * i;
                if ((t.AvecProvision && !t.Provision) || (t.AvecDepot && !t.Depot)) return EtapeTravaux + 2 * i + 1;
            }
            return 0;
        }

        void ChoisirTache(int index)
        {
            if (!employe || index >= employe.TachesMax) return;
            tacheIndex = index;
            etapeOuverte = Suivante();
        }

        void RetirerTache()
        {
            if (!employe) return;
            employe.RetirerGroupe(tacheIndex);
            etapeOuverte = EtapeZone;
        }

        // ───── Les choix ─────

        // (2026-12-03, Benjamin : « s'il est attribué à un terrain, il reste que sur ce terrain-là ») : seulement ce qui est sur le terrain
        // du salarié (Employe.SurSonTerrain)
        List<Component> Possibles(int etape)
        {
            List<Component> liste;
            if (etape == EtapeZone) liste = TacheEmploye.ZonesPossibles();
            else if (etape == EtapeQuoi) liste = TacheEmploye.LieuxDe(Zone);
            else
            {
                var t = TravailDe(etape);
                if (t == null) return new List<Component>();
                liste = EstProvision(etape) ? t.ProvisionsPossibles() : t.PrisesPossibles();
            }
            if (employe) liste.RemoveAll(c => !employe.SurSonTerrain(c));
            return liste;
        }

        static Component Valeur(TacheEmploye t, int etape) => t == null ? null : EstProvision(etape) ? t.Etape4 : t.Prise;

        bool Atteinte(int etape)
        {
            if (etape == EtapeZone) return true;
            if (etape == EtapeQuoi) return Zone;
            var t = TravailDe(etape);
            return t != null && (!EstProvision(etape) || t.AvecProvision || t.AvecDepot);
        }

        // On choisit cette chose pour l'étape ouverte ; puis l'étape suivante qui manque s'ouvre. « Ce qu'il fait » reste ouvert : on
        // coche, on décoche, puis « Continuer ».
        void Choisir(Component chose)
        {
            if (!employe || !chose || etapeOuverte == 0) return;
            bool fait;
            if (etapeOuverte == EtapeZone) fait = employe.ReglerZone(tacheIndex, chose);
            else if (etapeOuverte == EtapeQuoi) fait = employe.Cocher(tacheIndex, chose);
            else
            {
                var t = TravailDe(etapeOuverte);
                fait = t != null && (EstProvision(etapeOuverte) ? employe.ReglerProvision(t, chose) : employe.ReglerPrise(t, chose));
            }
            if (!fait) { SonsInterface.Sons.commun.refus.Jouer(); return; }
            SonsInterface.Sons.commun.clic.Jouer();
            // Chose après chose (2026-11-27, Benjamin : « quand je choisis la mangeoire, il faut qu'il choisisse où prendre la nourriture
            // pour remplir ») : cochée, sa première question s'ouvre tout de suite. Puis TOUJOURS DANS L'ORDRE, de haut en bas (« on passe à
            // l'étape 2 alors que les suivantes sont déjà validées : faut faire dans l'ordre 1 2 3 4 ») : la prochaine étape plus bas qui
            // manque ; plus rien : tout se referme.
            if (etapeOuverte == EtapeQuoi)
            {
                int i = Travaux.FindIndex(t => t.Lieu == chose);
                if (i >= 0) etapeOuverte = EtapeTravaux + 2 * i;
                return;
            }
            etapeOuverte = SuivanteApres(etapeOuverte);
        }

        // La prochaine étape à choisir plus bas que celle-ci (0 : plus rien en dessous).
        int SuivanteApres(int etape)
        {
            var travaux = Travaux;
            // la zone choisie : « Ce qu'il fait » s'ouvre (2026-11-27 : tout restait fermé, « il voit rien à sélectionner »)
            if (etape < EtapeQuoi && Zone && travaux.Count == 0) return EtapeQuoi;
            for (int i = 0; i < travaux.Count; i++)
            {
                var t = travaux[i];
                int prise = EtapeTravaux + 2 * i, provision = prise + 1;
                if (prise > etape && (!t.Prise || !TacheEmploye.PriseConvient(t.type, t.Prise))) return prise;
                if (provision > etape && ((t.AvecProvision && !t.Provision) || (t.AvecDepot && !t.Depot))) return provision;
            }
            return 0;
        }

        // La vue, sous la souris (le PC l'appelle à chaque image) : ce qu'on vise parmi les choix de l'étape ouverte ; un clic le choisit.
        // « sol » : le point touché par la souris. Rend son nom (affiché à côté de la souris), ou null.
        // Ce qui se clique dans la vue : les choix de l'étape ouverte, et TOUJOURS ce qu'il peut faire dans la zone (la mangeoire,
        // l'abreuvoir, les nids : 2026-11-27, Benjamin : « fais en sorte qu'il soit sélectionnable »).
        List<Component> Cliquables()
        {
            var liste = etapeOuverte != 0 ? Possibles(etapeOuverte) : new List<Component>();
            if (Zone && etapeOuverte != EtapeZone && etapeOuverte != EtapeQuoi)
                foreach (var c in TacheEmploye.LieuxDe(Zone)) if (!liste.Contains(c)) liste.Add(c);
            liste.RemoveAll(PriseParUnAutre);
            return liste;
        }

        // Une tâche, une seule personne (2026-12-29) : un autre salarié présent au ranch s'en occupe déjà.
        bool PriseParUnAutre(Component c) => employe && TacheEmploye.TypeDe(c, out _) && !Travaux.Exists(t => t.Lieu == c) && employe.PrisParUnAutre(c);

        // Un clic sur une chose de la vue (ou sa pastille) : un choix de l'étape ouverte se choisit ; une chose de la zone se coche (pas
        // encore prise) ou ouvre sa première question (déjà prise).
        void Cliquer(Component chose)
        {
            if (!employe || !chose) return;
            if (etapeOuverte != 0 && Possibles(etapeOuverte).Contains(chose)) { Choisir(chose); return; }
            if (!Zone || !TacheEmploye.LieuxDe(Zone).Contains(chose)) return;
            int i = Travaux.FindIndex(t => t.Lieu == chose);
            if (i >= 0) { SonsInterface.Sons.commun.clic.Jouer(); etapeOuverte = EtapeTravaux + 2 * i; return; }
            etapeOuverte = EtapeQuoi;
            Choisir(chose);
        }

        public string Viser(Collider collider, Vector3 sol, bool clic)
        {
            survolee = null;
            if (!employe) return null;
            var possibles = Cliquables();
            if (possibles.Count == 0) return null;
            // 1. l'objet que le rayon touche (une mangeoire dans un poulailler)
            if (collider)
                foreach (var c in possibles)
                    if (c && !EstZone(c) && collider.transform.IsChildOf(c.transform)) { survolee = c; break; }
            // 2. sinon le petit objet le plus proche, si la souris passe tout près (2026-11-27 : « ça marche mal quand on clique »)
            float marge = ReglagesRanch.Charges ? ReglagesRanch.Charges.margeClicPC : 0.8f, plusPres = marge;
            if (!survolee)
                foreach (var c in possibles)
                {
                    if (!c || EstZone(c) || !Visible(c)) continue;
                    float d = DistanceAuSol(c, sol);
                    if (d <= plusPres) { plusPres = d; survolee = c; }
                }
            // 3. sinon l'enclos (n'importe où dedans)
            if (!survolee)
                foreach (var c in possibles)
                    if (c && EstZone(c) && Employe.Contient(c, sol)) { survolee = c; break; }
            if (clic) NoterClic(collider, sol, possibles);
            var vise = survolee;
            if (clic && vise) Cliquer(vise);
            return vise ? NomDe(vise, EstUnLieu(vise) ? 3 : Sens(etapeOuverte)) : null;
        }

        // La distance au sol (m) entre un point et le bord d'un objet (0 : dessus).
        float DistanceAuSol(Component c, Vector3 point)
        {
            var f = BoiteDe(c);
            var t = c.transform;
            var local = t.InverseTransformPoint(point);
            var echelle = t.lossyScale;
            float dx = Mathf.Max(f.min.x - local.x, 0f, local.x - f.max.x) * Mathf.Abs(echelle.x);
            float dz = Mathf.Max(f.min.z - local.z, 0f, local.z - f.max.z) * Mathf.Abs(echelle.z);
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        // Le journal des clics (éditeur) : Logs/Tests/clics_pc.txt.
        void NoterClic(Collider collider, Vector3 sol, List<Component> possibles)
        {
#if UNITY_EDITOR
            try
            {
                var proches = new List<(float d, string nom)>();
                foreach (var c in possibles) if (c && !EstZone(c)) proches.Add((DistanceAuSol(c, sol), NomDe(c, Sens(etapeOuverte))));
                proches.Sort((a, b) => a.d.CompareTo(b.d));
                var ligne = new System.Text.StringBuilder();
                ligne.Append($"{System.DateTime.Now:HH:mm:ss} étape {etapeOuverte} · point {sol.x:0.0} {sol.y:0.0} {sol.z:0.0} · rayon sur « {(collider ? collider.name : "rien")} »");
                ligne.Append($" · choisi : {(survolee ? NomDe(survolee, Sens(etapeOuverte)) : "RIEN")}");
                for (int i = 0; i < proches.Count && i < 3; i++) ligne.Append($" · {proches[i].nom} à {proches[i].d:0.00} m");
                System.IO.Directory.CreateDirectory("Logs/Tests");
                System.IO.File.AppendAllText("Logs/Tests/clics_pc.txt", ligne + "\n");
            }
            catch (System.Exception erreur) { Debug.LogWarning("Ranch : journal des clics du PC : " + erreur.Message); }
#endif
        }

        static bool EstZone(Component c) => TacheEmploye.EstZone(c);

        // Une chose qu'il peut faire dans la zone (mangeoire, abreuvoir, nids), hors des étapes 1 et 2.
        bool EstUnLieu(Component c) => Zone && etapeOuverte != EtapeZone && etapeOuverte != EtapeQuoi && TacheEmploye.LieuxDe(Zone).Contains(c);

        // ───── Chaque image ─────

        public void Rafraichir()
        {
            if (!employe || !employe.Recrute) { poste.RevenirEcran(); return; }
            if (etapeOuverte != 0 && !Atteinte(etapeOuverte)) etapeOuverte = 0;
            var travaux = Travaux;
            RafraichirPanneau(travaux);
            Defiler();
            Cadrer(travaux);
            DessinerVue(travaux);
        }

        // Une autre étape s'ouvre : le panneau défile jusqu'à elle, sa question et sa liste (2026-11-27, Benjamin : « une fois un autre
        // objet sélectionné, les étapes ne s'ouvrent plus automatiquement » : elle s'ouvrait plus bas, hors du panneau).
        void Defiler()
        {
            if (etapeOuverte == etapeMontree) return;
            Journal($"étape ouverte : {etapeMontree} → {etapeOuverte}");
            etapeMontree = etapeOuverte;
            var e = EtapeUI(etapeOuverte);
            if (e == null || !defilement || !e.bouton.gameObject.activeInHierarchy) return;
            Canvas.ForceUpdateCanvases();
            var vue = defilement.viewport;
            var contenu = defilement.content;
            var coins = new Vector3[4];
            e.bouton.GetComponent<RectTransform>().GetWorldCorners(coins);
            float haut = vue.InverseTransformPoint(coins[1]).y;
            float bas = vue.InverseTransformPoint(coins[0]).y;
            if (e.liste.gameObject.activeInHierarchy)
            {
                e.liste.GetWorldCorners(coins);
                bas = Mathf.Min(bas, vue.InverseTransformPoint(coins[0]).y);
            }
            var r = vue.rect;
            float decale = 0f;
            if (bas < r.yMin + 16f) decale = r.yMin + 16f - bas;              // le bas caché : on monte
            decale = Mathf.Min(decale, r.yMax - 12f - haut);                  // sans cacher le haut de l'étape
            if (Mathf.Abs(decale) < 0.5f) return;
            float maxi = Mathf.Max(0f, contenu.rect.height - r.height);
            var p = contenu.anchoredPosition;
            p.y = Mathf.Clamp(p.y + decale, 0f, maxi);
            contenu.anchoredPosition = p;
            defilement.velocity = Vector2.zero;
        }

        Etape EtapeUI(int etape)
        {
            if (etape == EtapeZone) return etapeZone;
            if (etape == EtapeQuoi) return etapeQuoi;
            if (etape < EtapeTravaux) return null;
            int i = (etape - EtapeTravaux) / 2;
            if (i >= TravauxMax) return null;
            return EstProvision(etape) ? blocs[i].provision : blocs[i].prise;
        }

        // Le journal du PC (éditeur) : Logs/Tests/clics_pc.txt.
        static void Journal(string ligne)
        {
#if UNITY_EDITOR
            try
            {
                System.IO.Directory.CreateDirectory("Logs/Tests");
                System.IO.File.AppendAllText("Logs/Tests/clics_pc.txt", $"{System.DateTime.Now:HH:mm:ss} {ligne}\n");
            }
            catch (System.Exception) { }
#endif
        }

        void RafraichirPanneau(List<TacheEmploye> travaux)
        {
            KitPC.Avatar(avatar, employe);
            KitPC.Ecrire(nom, employe.Nom);
            KitPC.Ecrire(loyaute, employe.LoyauteVerrouillee ? $"Loyauté {employe.Loyaute:0} · loyal" : $"Loyauté {employe.Loyaute:0}");

            for (int i = 0; i < 2; i++)
            {
                KitPC.Montrer(boutonsTache[i], i < employe.TachesMax);
                KitPC.Ecrire(libellesTache[i], employe.TacheComplete(i) ? $"Tâche {i + 1} ✓" : $"Tâche {i + 1}");
                KitPC.Teinter(boutonsTache[i], i == tacheIndex ? KitPC.Carte : KitPC.Beige);
            }

            var zone = Zone;
            RafraichirEtape(etapeZone, EtapeZone, "Où il travaille", zone, zone ? NomDe(zone, 1) : null);
            KitPC.Montrer(etapeQuoi.bouton, zone);
            if (zone) RafraichirEtape(etapeQuoi, EtapeQuoi, $"Ce qu'il fait · {employe.RemplirDans(tacheIndex)} / {Employe.RemplirMax} à remplir", null,
                travaux.Count > 0 ? employe.NomDeTache(tacheIndex) : null, "À cocher");
            else KitPC.Montrer(etapeQuoi.liste, false);

            // les étapes de chaque chose, numérotées à la suite : 3, 4, 5… (« dans l'ordre 1 2 3 4 »)
            int chiffre = 3;
            for (int i = 0; i < TravauxMax; i++)
            {
                var (titre, prise, provision) = blocs[i];
                var t = i < travaux.Count ? travaux[i] : null;
                KitPC.Montrer(titre, t != null);
                KitPC.Montrer(prise.bouton, t != null);
                if (t == null)
                {
                    KitPC.Montrer(prise.liste, false);
                    KitPC.Montrer(provision.bouton, false);
                    KitPC.Montrer(provision.liste, false);
                    continue;
                }
                KitPC.Ecrire(titre, TacheEmploye.Travail(t.type));
                int code = EtapeTravaux + 2 * i;
                // des questions simples (2026-11-27 : « pour que ce soit plus compréhensible »)
                string libellePrise = t.type == TypeTache.Foin ? "Quelle brouette ?" : t.type == TypeTache.Oeufs ? "Où prendre un panier ?"
                    : t.type == TypeTache.Eau ? "Où prendre le seau ?" : "Où prendre les graines ?";
                prise.chiffre = (chiffre++).ToString();
                RafraichirEtape(prise, code, libellePrise, t.Prise, t.Prise ? NomDe(t.Prise, 2) : null);
                // la provision : la source (eau), la grange (foin), où ranger les paniers pleins (œufs) ; les graines n'en ont pas
                bool avecProvision = t.AvecProvision || t.AvecDepot;
                KitPC.Montrer(provision.bouton, avecProvision);
                if (!avecProvision) { KitPC.Montrer(provision.liste, false); continue; }
                string libelleProvision = t.AvecDepot ? "Où ranger les œufs ?" : t.type == TypeTache.Eau ? "Où remplir le seau ?" : "Où prendre le foin ?";
                var choix = t.Etape4;
                provision.chiffre = (chiffre++).ToString();
                RafraichirEtape(provision, code + 1, libelleProvision, choix, choix ? NomDe(choix, 4) : null);
            }

            bool prete = employe.TacheComplete(tacheIndex);
            KitPC.Ecrire(pret, prete ? "✓ Tâche prête" : "Tâche incomplète");
            var couleur = prete ? KitPC.Vert : KitPC.Orange;
            if (pret.color != couleur) pret.color = couleur;
            var fond = prete ? KitPC.VertClair : KitPC.OrangeClair;
            if (fondPret.color != fond) fondPret.color = fond;

            KitPC.Montrer(retirer, zone);
        }

        // Une étape : son bouton (libellé, valeur, rond) et sa liste juste dessous quand elle est ouverte.
        void RafraichirEtape(Etape e, int code, string libelle, Component chose, string valeur, string vide = "À choisir")
        {
            bool atteinte = Atteinte(code), ouverte = etapeOuverte == code;
            KitPC.Ecrire(e.libelle, libelle);
            bool faite = valeur != null;

            e.bouton.interactable = atteinte;
            KitPC.Teinter(e.bouton, ouverte ? new Color(1f, 0.957f, 0.875f) : KitPC.Papier);
            var filet = ouverte ? KitPC.Or : new Color(KitPC.Brun.r, KitPC.Brun.g, KitPC.Brun.b, 0.28f);
            if (e.filet.color != filet) e.filet.color = filet;
            var rond = ouverte ? KitPC.Or : faite ? KitPC.Vert : new Color(0.9f, 0.855f, 0.776f);
            if (e.rond.color != rond) e.rond.color = rond;
            bool coche = faite && !ouverte;
            // (Merriweather n'a pas le ✓ : il s'affichait en carré ; la coche passe en Source Sans 3)
            var police = coche ? StyleRanch.Grasse : StyleRanch.Titre;
            if (e.numero.font != police) e.numero.font = police;
            KitPC.Ecrire(e.numero, coche ? "✓" : e.chiffre);
            var couleurNumero = ouverte || faite ? Color.white : KitPC.Brun;
            if (e.numero.color != couleurNumero) e.numero.color = couleurNumero;
            KitPC.Ecrire(e.valeur, valeur ?? vide);
            var couleurValeur = valeur == null ? KitPC.Orange : KitPC.Encre;
            if (e.valeur.color != couleurValeur) e.valeur.color = couleurValeur;

            // sa liste, ouverte juste dessous ; les cases de « Ce qu'il fait » restent TOUJOURS visibles (2026-11-27, Benjamin : « quand on a
            // sélectionné une chose, on ne comprend pas qu'on peut en prendre une autre »)
            bool liste = (ouverte || code == EtapeQuoi) && atteinte;
            KitPC.Montrer(e.liste, liste);
            if (!liste) return;
            if (code == EtapeQuoi) { RafraichirCases(e); return; }
            var possibles = Possibles(code);
            var forme = new System.Text.StringBuilder();
            foreach (var c in possibles) forme.Append(c ? c.GetInstanceID() : 0).Append(',');
            if (forme.ToString() != e.forme)
            {
                e.forme = forme.ToString();
                foreach (var (_, b, _) in e.choix) Destroy(b.gameObject);
                e.choix.Clear();
                foreach (var c in possibles)
                {
                    var (b, l) = KitPC.Bouton(e.liste, "Choix", "", KitPC.Carte, 14.5f, 36f);
                    l.alignment = TextAlignmentOptions.Left;
                    var cible = c;
                    b.onClick.AddListener(() => Choisir(cible));
                    e.choix.Add((c, b, l));
                }
                if (possibles.Count == 0)
                {
                    var (b, l) = KitPC.Bouton(e.liste, "Rien", "Rien au ranch", KitPC.Carte, 14.5f, 36f);
                    b.interactable = false;
                    e.choix.Add((null, b, l));
                }
            }
            int sens = Sens(code);
            foreach (var (c, b, l) in e.choix)
            {
                if (!c) continue;
                bool choisi = c == chose;
                string precision = Precision(c, sens);
                KitPC.Ecrire(l, (choisi ? "✓ " : "") + NomDe(c, sens) + (precision != null ? $" <color={(choisi ? "#E3EDD8" : "#73492E")}>· {precision}</color>" : ""));
                KitPC.Teinter(b, choisi ? KitPC.Vert : c == survolee ? StyleRanch.Survol : KitPC.Carte);
            }
        }

        // « Ce qu'il fait » : des cases à cocher. « Remplir · 2 au plus » (abreuvoirs, mangeoires, râteliers), puis « Ramasser · en plus »
        // (les œufs : ne comptent pas dans les 2), puis « Continuer ». Une case qui ne peut plus se cocher est grisée.
        void RafraichirCases(Etape e)
        {
            var lieux = Possibles(EtapeQuoi);
            var remplir = new List<Component>();
            var ramasser = new List<Component>();
            foreach (var c in lieux)
                if (c && TacheEmploye.TypeDe(c, out var type)) (type == TypeTache.Oeufs ? ramasser : remplir).Add(c);
            var forme = new System.Text.StringBuilder();
            foreach (var c in remplir) forme.Append(c.GetInstanceID()).Append(',');
            forme.Append('|');
            foreach (var c in ramasser) forme.Append(c.GetInstanceID()).Append(',');
            if (forme.ToString() != e.forme)
            {
                e.forme = forme.ToString();
                foreach (var (_, b, _) in e.choix) Destroy(b.gameObject);
                foreach (var o in e.autres) Destroy(o);
                e.choix.Clear();
                e.autres.Clear();
                void Groupe(string titre, List<Component> choses)
                {
                    if (choses.Count == 0) return;
                    var rubrique = KitPC.Rubrique(e.liste, titre, 24f);
                    rubrique.fontSize = 14.5f;
                    rubrique.color = KitPC.Encre;
                    rubrique.fontStyle = FontStyles.UpperCase | FontStyles.Bold;
                    e.autres.Add(rubrique.gameObject);
                    foreach (var c in choses)
                    {
                        var (b, l) = KitPC.Bouton(e.liste, "Case", "", KitPC.Carte, 14.5f, 40f);
                        l.alignment = TextAlignmentOptions.Left;
                        var cible = c;
                        // une case se coche quelle que soit l'étape ouverte (la liste est toujours là)
                        b.onClick.AddListener(() => { etapeOuverte = EtapeQuoi; Choisir(cible); });
                        e.choix.Add((c, b, l));
                    }
                }
                Groupe($"Remplir · {Employe.RemplirMax} au plus", remplir);
                Groupe("Ramasser · en plus", ramasser);
                if (lieux.Count == 0)
                {
                    var (b, l) = KitPC.Bouton(e.liste, "Rien", "Rien à faire dans cette zone", KitPC.Carte, 14.5f, 36f);
                    b.interactable = false;
                    e.choix.Add((null, b, l));
                }
                continuer.transform.SetAsLastSibling();
            }
            var travaux = Travaux;
            foreach (var (c, b, l) in e.choix)
            {
                if (!c) continue;
                bool coche = travaux.Exists(t => t.Lieu == c);
                TacheEmploye.TypeDe(c, out var type);
                bool possible = coche || (employe.PeutPrendre(tacheIndex, type) && !PriseParUnAutre(c));
                string qui = Precision(c, 3);
                KitPC.Ecrire(l, $"{(coche ? "✓ " : "")}{TacheEmploye.Travail(type)} <size=85%><color={(coche ? "#E3EDD8" : "#73492E")}>· {NomDe(c, 3)}{(qui != null ? " · " + qui : "")}</color></size>");
                b.interactable = possible;
                KitPC.Teinter(b, coche ? KitPC.Vert : c == survolee && possible ? StyleRanch.Survol : KitPC.Carte);
            }
            // (« Continuer » n'a plus lieu d'être : une case cochée ouvre sa question, la liste reste visible)
            KitPC.Montrer(continuer, false);
        }

        // Ce qui aide à choisir : ce que contient un rangement, le salarié qui a déjà cette brouette ou cet endroit.
        string Precision(Component c, int sens)
        {
            if ((sens == 2 || sens == 4) && c is Stockage s) return TacheEmploye.Contenu(s);
            if (sens == 2 && c is Brouette b) { var e = Employe.AQuiEst(b); return e && e != employe ? e.Nom : null; }
            if (sens == 3) { var e = Employe.QuiSOccupeDe(c, out _); return e && e != employe ? e.Nom : null; }
            return null;
        }

        // ───── La caméra : toute la propriété pour choisir la zone ; ensuite, la zone et ce qui compte à l'étape ouverte ─────

        void Cadrer(List<TacheEmploye> travaux)
        {
            var zone = Zone;
            var forme = $"{employe.GetInstanceID()}|{tacheIndex}|{etapeOuverte}|{(zone ? zone.GetInstanceID() : 0)}";
            if (forme == formeCadrage) return;
            bool ouverture = formeCadrage == null;
            formeCadrage = forme;
            // à l'ouverture de « Gérer » et pour choisir la zone : tout le terrain (2026-11-22, Benjamin : « faut qu'on voie tout le terrain à
            // l'ouverture du Gérer ») ; la caméra ne s'approche qu'aux étapes suivantes
            if (ouverture || !zone || etapeOuverte == EtapeZone)
            {
                CadrerToutLeTerrain();
                return;
            }
            // la zone choisie, de près (2026-11-22, Benjamin : « faut vraiment avoir une bonne vue dessus pour voir tout de plus près ») ;
            // ce qui est choisi ou proposé n'élargit le cadre que s'il est tout près de la zone (un rangement de la maison n'éloigne pas la
            // caméra : son nom reste dans la liste)
            // TOUJOURS CENTRÉE sur la zone (2026-11-27, Benjamin : « faut qu'elle soit plus centrée sur ce qu'on clique, notamment le pâturage
            // sélectionné ») : ce qui est proposé tout près (à moins de 6 m) élargit le cadre autour d'elle, sans la décentrer.
            var coins = CoinsSol(zone);
            var boite = new Bounds(coins[0], Vector3.zero);
            foreach (var p in coins) boite.Encapsulate(p);
            Vector3 centre = boite.center;
            float demi = Mathf.Max(boite.extents.x, boite.extents.z);
            if (etapeOuverte > 0)
                foreach (var c in Possibles(etapeOuverte))
                    if (c && c != zone && PresDe(c, zone, 6f))
                        foreach (var p in CoinsSol(c)) demi = Mathf.Max(demi, Mathf.Abs(p.x - centre.x), Mathf.Abs(p.z - centre.z));
            // (2026-11-22 : « un plan plus proche » : marge 0,8 ; la zone remplit la vue libre)
            poste.CadrerSur(centre, Mathf.Max(demi * 2f, 3f) * 0.8f, PartCachee, LacetFace(zone));
        }

        // Le lacet d'une caméra placée EN FACE de la zone, du côté de son entrée (sa barrière), dans l'axe de l'enclos (2026-11-22,
        // Benjamin : « que la caméra soit en face du pâturage »). Sans barrière : face à l'avant de l'enclos.
        static float LacetFace(Component zone)
        {
            Barriere barriere = zone is Poulailler p ? p.Barriere : zone is Paturage pa ? pa.BarriereDeLaPorte : null;
            var t = zone.transform;
            Vector3 versEntree = barriere ? barriere.transform.position - t.position : t.forward;
            versEntree.y = 0f;
            if (versEntree.sqrMagnitude < 0.0001f) versEntree = t.forward;
            // dans l'axe de l'enclos : la direction de l'entrée ramenée au quart de tour le plus proche de ses axes
            float angleEntree = Mathf.Atan2(versEntree.x, versEntree.z) * Mathf.Rad2Deg;
            float axe = t.eulerAngles.y;
            angleEntree = axe + Mathf.Round(Mathf.DeltaAngle(axe, angleEntree) / 90f) * 90f;
            // la caméra est du côté de l'entrée et regarde vers l'enclos
            return angleEntree + 180f;
        }

        // Vrai si cette chose est à moins de « marge » mètres du bord de la zone (ou dedans).
        bool PresDe(Component c, Component zone, float marge)
        {
            var coins = CoinsSol(zone);
            var boite = new Bounds(coins[0], Vector3.zero);
            foreach (var p in coins) boite.Encapsulate(p);
            boite.Expand(new Vector3(marge * 2f, 100f, marge * 2f));
            return boite.Contains(new Vector3(c.transform.position.x, boite.center.y, c.transform.position.z));
        }

        // Toute la propriété du PC, et les enclos (ils peuvent en dépasser).
        void CadrerToutLeTerrain()
        {
            var propriete = poste.Zone;
            if (!propriete)
            {
                Englober(TacheEmploye.ZonesPossibles(), Vector3.zero);
                return;
            }
            var t = propriete.transform;
            float x = propriete.Taille.x / 2f, z = propriete.Taille.y / 2f;
            var boite = new Bounds(t.position, Vector3.zero);
            foreach (var coin in new[] { t.TransformPoint(-x, 0f, -z), t.TransformPoint(x, 0f, -z), t.TransformPoint(x, 0f, z), t.TransformPoint(-x, 0f, z) })
                boite.Encapsulate(coin);
            // les enclos posés sur la propriété (un poulailler loin sur la carte ne fait pas reculer la caméra)
            foreach (var zone in TacheEmploye.ZonesPossibles())
                if (propriete.Contient(zone.transform.position))
                    foreach (var p in CoinsSol(zone)) boite.Encapsulate(p);
            poste.CadrerSur(boite.center, Mathf.Max(boite.size.x, boite.size.z, 8f) * 1.15f, PartCachee, poste.LacetDeBase);
        }

        // La part de la vue cachée à droite par le panneau : ce qu'on cadre se met au milieu de ce qui reste visible.
        float PartCachee => vue.rect.width > 1f ? Mathf.Clamp01(LargeurPanneau / vue.rect.width) : 0f;

        void Englober(List<Component> choses, Vector3 parDefaut, float marge = 1.2f, float minimum = 8f, float? lacet = null)
        {
            bool premier = true;
            var boite = new Bounds(parDefaut, Vector3.zero);
            foreach (var c in choses)
            {
                if (!c) continue;
                foreach (var p in CoinsSol(c))
                {
                    if (premier) { boite = new Bounds(p, Vector3.zero); premier = false; }
                    else boite.Encapsulate(p);
                }
            }
            // le panneau cache la droite de l'écran : la vue est un peu plus large que ce qu'on cadre
            poste.CadrerSur(boite.center, Mathf.Max(boite.size.x, boite.size.z, minimum) * marge, PartCachee, lacet);
        }

        // ───── La vue : contours, trajet, pastilles ─────

        readonly Dictionary<Component, Bounds> boites = new Dictionary<Component, Bounds>();
        readonly List<Pastille> pastilles = new List<Pastille>();
        readonly List<(RectTransform rect, Image fond, Image bord, TMP_Text texte, Button bouton)> poolPastilles = new List<(RectTransform, Image, Image, TMP_Text, Button)>();
        readonly List<RectTransform> poolBadges = new List<RectTransform>();

        enum Sorte { Cible, Survolee, Pris, Geste }
        struct Pastille
        {
            public Vector2 point;
            public string texte;
            public Sorte sorte;
            public bool enBas;
            public Component chose;
        }

        static readonly Color Ombre = new Color(0.15f, 0.09f, 0.04f, 0.45f);

        void DessinerVue(List<TacheEmploye> travaux)
        {
            traceur.Vider();
            pastilles.Clear();
            var camera = poste.CameraVue;
            if (!camera) return;
            float temps = Time.unscaledTime;
            // SIMPLE (2026-11-27, Benjamin : « c'est encore le bordel visuellement, on ne comprend pas grand-chose ») : la vue ne montre que
            // l'étape ouverte : ce qu'on peut y choisir (pointillés, nom), ce qui y est déjà choisi (vert), et la chose dont on parle (aux
            // étapes 3 et 4 : l'abreuvoir, la mangeoire… en vert). La zone : un contour vert, sans nom. Plus de numéros ni de gestes.
            var choisies = new List<Component>();
            if (etapeOuverte == EtapeQuoi) foreach (var t in travaux) if (t.Lieu) choisies.Add(t.Lieu);
            var travail = TravailDe(etapeOuverte);
            if (travail != null && Valeur(travail, etapeOuverte)) choisies.Add(Valeur(travail, etapeOuverte));
            if (etapeOuverte == EtapeZone && Zone) choisies.Add(Zone);

            // ce qu'on peut choisir à l'étape ouverte
            int sens = Sens(etapeOuverte);
            var ouvertes = etapeOuverte != 0 ? Possibles(etapeOuverte) : new List<Component>();
            foreach (var c in ouvertes)
            {
                if (!Visible(c) || PriseParUnAutre(c)) continue;
                var pts = AEcran(camera, CoinsSol(c));
                if (pts == null) continue;
                if (c == survolee) traceur.Ligne(pts, true, KitPC.Or, 4f);
                else if (choisies.Contains(c)) traceur.Ligne(pts, true, KitPC.Vert, 3.5f);
                else
                {
                    traceur.Ligne(pts, true, Ombre, 4.5f, 8f, 5f, temps * 26f);
                    traceur.Ligne(pts, true, Color.white, 2.5f, 8f, 5f, temps * 26f);
                }
                if (Point(camera, Haut(c), out var p))
                    pastilles.Add(new Pastille { point = p, texte = NomDe(c, sens), sorte = c == survolee ? Sorte.Survolee : choisies.Contains(c) ? Sorte.Pris : Sorte.Cible, chose = c });
            }
            // la zone de la tâche : contour vert, sans nom (pas à l'étape 1 : elle est dans les choix)
            if (Zone && etapeOuverte != EtapeZone && Visible(Zone) && AEcran(camera, CoinsSol(Zone)) is { } bord)
                traceur.Ligne(bord, true, new Color(KitPC.Vert.r, KitPC.Vert.g, KitPC.Vert.b, 0.6f), 2.5f);
            // hors des étapes 1 et 2 : ce qu'il peut faire dans la zone, toujours cliquable (« fais en sorte qu'il soit sélectionnable ») :
            // pris = vert (celle dont on parle : « Remplir l'abreuvoir ») ; pas pris = pointillés, comme un choix ; sous la souris = doré
            if (Zone && etapeOuverte != EtapeZone && etapeOuverte != EtapeQuoi)
                foreach (var c in TacheEmploye.LieuxDe(Zone))
                {
                    if (ouvertes.Contains(c) || !Visible(c) || PriseParUnAutre(c) || AEcran(camera, CoinsSol(c)) is not { } lieu) continue;
                    var pris = Travaux.Find(t => t.Lieu == c);
                    if (c == survolee) traceur.Ligne(lieu, true, KitPC.Or, 4f);
                    else if (pris != null) traceur.Ligne(lieu, true, KitPC.Vert, 3.5f);
                    else
                    {
                        traceur.Ligne(lieu, true, Ombre, 4.5f, 8f, 5f, temps * 26f);
                        traceur.Ligne(lieu, true, Color.white, 2.5f, 8f, 5f, temps * 26f);
                    }
                    if (Point(camera, Haut(c), out var p))
                        pastilles.Add(new Pastille
                        {
                            point = p, chose = c,
                            texte = pris == travail && pris != null ? TacheEmploye.Travail(pris.type) : NomDe(c, 3),
                            sorte = c == survolee ? Sorte.Survolee : pris != null ? Sorte.Pris : Sorte.Cible,
                        });
                }

            // les icônes de stock : sur chaque enclos qui a un rangement dedans
            int badges = 0;
            foreach (var zone in TacheEmploye.ZonesPossibles())
            {
                bool rangement = false;
                foreach (var s in Stockage.Tous) if (s && s.isActiveAndEnabled && Employe.ZoneDe(s.transform.position) == zone) { rangement = true; break; }
                if (!rangement) continue;
                var coins = AEcran(camera, CoinsSol(zone));
                if (coins == null) continue;
                Vector2 haut = coins[0];
                foreach (var c in coins) if (c.y > haut.y) haut = c;
                Badge(badges++, haut + new Vector2(0f, 16f));
            }
            for (int i = badges; i < poolBadges.Count; i++) KitPC.Montrer(poolBadges[i], false);

            // (le trajet numéroté est retiré : 2026-11-27, « ça ne sert à rien »)

            PoserPastilles();
        }

        // Les pastilles, chacune à une place libre : vers le haut (vers le bas pour les gestes du trajet), sinon un peu à gauche ou à
        // droite ; déplacée, un trait la relie à son point.
        void PoserPastilles()
        {
            const float H = 26f;
            var places = new List<Rect>();
            // les choix et ce qui est choisi d'abord, du haut de l'écran vers le bas ; les gestes ensuite
            pastilles.Sort((a, b) =>
            {
                int gestes = (a.sorte == Sorte.Geste ? 1 : 0) - (b.sorte == Sorte.Geste ? 1 : 0);
                return gestes != 0 ? gestes : b.point.y.CompareTo(a.point.y);
            });
            for (int i = 0; i < pastilles.Count; i++)
            {
                var p = pastilles[i];
                var (rect, fond, bord, texte, bouton) = PastilleUI(i);
                KitPC.Ecrire(texte, p.texte);
                float w = texte.GetPreferredValues(texte.text, 600f, H).x + 26f;
                var r = new Rect(p.point.x - w / 2f, p.point.y + (p.enBas ? -H / 2f : 4f), w, H);
                for (int essai = 0; essai < 36 && !Libre(r, places); essai++)
                {
                    int cran = essai / 3 + 1, cote = essai % 3;
                    r.y = p.point.y + (p.enBas ? -H / 2f - cran * (H + 4f) : 4f + cran * (H + 4f) * (cote == 0 ? 1 : 0.5f));
                    r.x = p.point.x - w / 2f + (cote == 1 ? -w / 2f - 6f : cote == 2 ? w / 2f + 6f : 0f);
                }
                places.Add(r);
                rect.anchoredPosition = r.center;
                rect.sizeDelta = new Vector2(w, H);
                Vector2 accroche = new Vector2(r.center.x, p.enBas ? r.yMax : r.yMin);
                if ((accroche - p.point).sqrMagnitude > 64f) traceur.Segment(p.point, accroche, new Color(KitPC.Brun.r, KitPC.Brun.g, KitPC.Brun.b, 0.75f), 1.5f);

                Color f, b, c;
                switch (p.sorte)
                {
                    case Sorte.Pris: f = KitPC.Vert; b = KitPC.Vert; c = Color.white; break;
                    case Sorte.Survolee: f = StyleRanch.Survol; b = KitPC.Or; c = KitPC.Encre; break;
                    case Sorte.Geste: f = KitPC.Encre; b = Color.white; c = Color.white; break;
                    default: f = KitPC.Carte; b = KitPC.Or; c = KitPC.Encre; break;
                }
                if (fond.color != f) fond.color = f;
                if (bord.color != b) bord.color = b;
                if (texte.color != c) texte.color = c;
                // une pastille de choix se clique aussi
                bouton.onClick.RemoveAllListeners();
                bouton.interactable = p.sorte != Sorte.Geste && p.chose;
                var chose = p.chose;
                if (bouton.interactable) bouton.onClick.AddListener(() => Cliquer(chose));
            }
            for (int i = pastilles.Count; i < poolPastilles.Count; i++) KitPC.Montrer(poolPastilles[i].rect, false);
        }

        static bool Libre(Rect r, List<Rect> places)
        {
            foreach (var p in places)
                if (r.xMax + 3f > p.xMin && r.xMin - 3f < p.xMax && r.yMax + 3f > p.yMin && r.yMin - 3f < p.yMax) return false;
            return true;
        }

        (RectTransform, Image, Image, TMP_Text, Button) PastilleUI(int i)
        {
            while (poolPastilles.Count <= i)
            {
                var fond = StyleRanch.Arrondi(calqueEtiquettes, "Pastille", KitPC.Carte, 1.6f);
                fond.raycastTarget = true;
                var rect = fond.rectTransform;
                rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
                var bord = StyleRanch.Filet(fond.transform, "Bord", KitPC.Or, 1.6f);
                FabriqueUI.Etirer(bord.rectTransform);
                var texte = KitPC.Texte(fond.transform, "Texte", "", 13.5f, KitPC.Encre, StyleRanch.Grasse, TextAlignmentOptions.Center);
                FabriqueUI.Etirer(texte.rectTransform);
                texte.textWrappingMode = TextWrappingModes.NoWrap;
                var bouton = fond.gameObject.AddComponent<Button>();
                bouton.transition = Selectable.Transition.None;
                poolPastilles.Add((rect, fond, bord, texte, bouton));
            }
            var p = poolPastilles[i];
            KitPC.Montrer(p.rect, true);
            p.rect.SetAsLastSibling();
            return p;
        }

        void Badge(int i, Vector2 point)
        {
            while (poolBadges.Count <= i)
            {
                var fond = StyleRanch.Arrondi(calqueEtiquettes, "Stock", KitPC.Encre, 2f);
                fond.rectTransform.anchorMin = fond.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                fond.rectTransform.sizeDelta = new Vector2(32f, 28f);
                var bord = StyleRanch.Filet(fond.transform, "Bord", Color.white, 2f);
                FabriqueUI.Etirer(bord.rectTransform);
                var icone = FabriqueUI.Panneau(fond.transform, "Icone", new Color(0.95f, 0.85f, 0.66f));
                icone.sprite = IconesBoucher.Stock();
                icone.preserveAspect = true;
                FabriqueUI.Etirer(icone.rectTransform, 5f);
                poolBadges.Add(fond.rectTransform);
            }
            KitPC.Montrer(poolBadges[i], true);
            poolBadges[i].anchoredPosition = point;
        }

        // ───── Les formes des choses ─────

        static bool Visible(Component c) => c && c.gameObject.activeInHierarchy && !(c is Brouette b && b.PousseeParLeJoueur);

        Bounds BoiteDe(Component c)
        {
            if (!boites.TryGetValue(c, out var b)) boites[c] = b = Abreuvoir.BoiteDesMeshes(c.transform);
            return b;
        }

        // Le contour au sol : celui de l'enclos, ou la boîte de l'objet un peu agrandie.
        Vector3[] CoinsSol(Component c)
        {
            if (EstZone(c)) return Employe.Coins(c);
            var t = c.transform;
            var f = BoiteDe(c);
            float x0 = f.min.x - 0.2f, x1 = f.max.x + 0.2f, z0 = f.min.z - 0.2f, z1 = f.max.z + 0.2f, y = f.min.y;
            return new[] { t.TransformPoint(x0, y, z0), t.TransformPoint(x1, y, z0), t.TransformPoint(x1, y, z1), t.TransformPoint(x0, y, z1) };
        }

        // Le haut de la chose (où va son nom) et son pied (où passe le trajet).
        Vector3 Haut(Component c)
        {
            if (EstZone(c)) return c.transform.position;
            var f = BoiteDe(c);
            return c.transform.TransformPoint(f.center.x, f.max.y, f.center.z);
        }

        Vector3 Pied(Component c)
        {
            if (EstZone(c)) return c.transform.position;
            var f = BoiteDe(c);
            return c.transform.TransformPoint(f.center.x, f.min.y, f.center.z);
        }

        // Un point du monde, dans le calque (null / faux : derrière la caméra).
        bool Point(Camera camera, Vector3 monde, out Vector2 point)
        {
            point = default;
            // (la caméra de la vue dessine dans une image posée dans l'écran du moniteur : son point, décalé, est un point de l'écran du jeu)
            Vector3 ecran = camera.WorldToScreenPoint(monde) + (Vector3)poste.DecalageVue;
            if (ecran.z <= 0.1f) return false;
            return RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)calqueEtiquettes, ecran, null, out point);
        }

        Vector2[] AEcran(Camera camera, Vector3[] monde)
        {
            var pts = new Vector2[monde.Length];
            for (int i = 0; i < monde.Length; i++) if (!Point(camera, monde[i], out pts[i])) return null;
            return pts;
        }

        // ───── Les noms ─────

        // Le nom d'une chose : à l'étape 3, ce qu'on remplit sans sa zone (« Mangeoire », « Les œufs (nids) ») ; sinon son nom complet.
        public static string NomDe(Component c, int etape)
        {
            if (etape == 3) return c is Poulailler ? "Les œufs (nids)" : Employe.NomDeStock(c);
            switch (c)
            {
                case Poulailler or Paturage or BoxCheval: return Employe.NomDeZone(c);
                case Abreuvoir or Ratelier or Mangeoire: return Employe.NomDeStock(c, avecZone: true);
                case Brouette b: return NomDeBrouette(b);
                case Source s: return Numerote("Source", s, FindObjectsByType<Source>(FindObjectsSortMode.InstanceID));
                case Grange g: return Numerote("Grange", g, FindObjectsByType<Grange>(FindObjectsSortMode.InstanceID));
                case Armoire a: return Numerote("Armoire", a, FindObjectsByType<Armoire>(FindObjectsSortMode.InstanceID));
                case Stockage st:
                    // l'enclos où il est ; accroché dehors (clôture d'un pâturage, façade d'un box), l'enclos auquel il appartient
                    var zone = Employe.ZoneDe(st.transform.position);
                    for (var parent = st.transform.parent; !zone && parent; parent = parent.parent)
                        foreach (var c2 in parent.GetComponents<MonoBehaviour>()) if (TacheEmploye.EstZone(c2)) { zone = c2; break; }
                    return zone ? $"{st.Nom} · {Employe.NomDeZone(zone)}" : st.Nom;
                default: return c ? c.name : "";
            }
        }

        static string Numerote<T>(string nom, T chose, T[] toutes) where T : Component =>
            toutes.Length <= 1 ? nom : $"{nom} {System.Array.IndexOf(toutes, chose) + 1}";

        public static string NomDeBrouette(Brouette b)
        {
            int numero = 1;
            foreach (var autre in Brouette.Toutes)
            {
                if (autre == b) break;
                numero++;
            }
            return $"{(b.EstMoyenne ? "Brouette moyenne" : "Brouette")} {numero}";
        }
    }
}
