using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Ranch
{
    // Les tâches d'un salarié, sur la vue iso du PC (2026-11-22, maquette validée par Benjamin « PC du ranch » ; Docs/Employes.md).
    // À droite, un panneau : le salarié, « Tâche 1 / Tâche 2 », le travail, puis les 4 étapes dans l'ordre (1. ce qu'il entretient,
    // 2. le rangement où il prend ses objets, 3. ce qu'il remplit, 4. les provisions). Un clic sur une étape ouvre sa liste juste dessous
    // (le choix fait en vert, avec ✓) ; on choisit dans la liste ou en cliquant dans la vue, et l'étape suivante s'ouvre.
    // Sur la vue :
    // - ce qu'on peut choisir à l'étape ouverte : entouré de pointillés blancs qui tournent, son nom dans une pastille (bord doré) ;
    //   sous la souris : trait doré plein ;
    // - ce qui est déjà choisi : trait vert, nom dans une pastille verte ;
    // - le TRAJET de la tâche : pointillés blancs qui avancent dans le sens de la marche (le retour à côté de l'aller), les arrêts
    //   numérotés et le geste de chacun ; l'autre tâche du salarié, plus pâle ;
    // - une icône de stock sur chaque poulailler ou pâturage qui a un rangement dedans.
    // Les pastilles ne se chevauchent pas : déplacée, une pastille est reliée à sa chose par un trait. La caméra s'approche de ce qui compte
    // à l'étape ouverte (toute la propriété pour choisir la zone).
    public class VueTachesPC : MonoBehaviour
    {
        const float LargeurPanneau = 390f;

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
        TMP_Text nom, loyaute, travail, avecObjet, trajet, pret;
        Image fondPret;
        GameObject blocTravail, blocTrajet;
        Button[] boutonsTache = new Button[2];
        TMP_Text[] libellesTache = new TMP_Text[2];
        readonly Etape[] etapes = new Etape[4];
        Button retirer;

        class Etape
        {
            public Button bouton;
            public Image filet, rond;
            public TMP_Text numero, libelle, valeur;
            public RectTransform liste;
            public readonly List<(Component chose, Button bouton, TMP_Text libelle)> choix = new List<(Component, Button, TMP_Text)>();
            public string forme;
        }

        static readonly string[] NomsEtapes = { "Entretient", "Rangement (prend ses objets)", "Remplit", "Provisions" };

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

            // le travail (une fois connu)
            var blocT = KitPC.Pile(pile, "Travail", 0f);
            blocTravail = blocT.gameObject;
            travail = KitPC.Texte(blocT, "Nom", "", 18.5f, KitPC.Encre, StyleRanch.Titre, TextAlignmentOptions.Left, 26f);
            avecObjet = KitPC.Texte(blocT, "Objet", "", 14f, KitPC.Brun, StyleRanch.Grasse, TextAlignmentOptions.Left, 20f);

            // les 4 étapes, chacune suivie de sa liste
            for (int i = 0; i < 4; i++) etapes[i] = ConstruireEtape(pile, i + 1);

            // le trajet
            var blocTr = KitPC.Panneau(pile, "Trajet", KitPC.Papier, KitPC.Filet);
            blocTrajet = blocTr.gameObject;
            var pileTr = KitPC.Pile(blocTr.transform, "Pile", 4f, new RectOffset(14, 14, 10, 12));
            blocTr.gameObject.AddComponent<VerticalLayoutGroup>().childControlHeight = true;
            var groupe = blocTr.GetComponent<VerticalLayoutGroup>();
            groupe.childControlWidth = true;
            groupe.childForceExpandHeight = false;
            KitPC.Rubrique(pileTr, "Trajet");
            trajet = KitPC.Texte(pileTr, "Lignes", "", 14.5f, KitPC.Encre, StyleRanch.Grasse);
            trajet.lineSpacing = 12f;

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

        Etape ConstruireEtape(Transform pile, int numero)
        {
            var e = new Etape();
            var bouton = FabriqueUI.Bouton(pile, "Etape" + numero, "", 14, KitPC.Papier);
            KitPC.Taille(bouton, -1f, 64f);
            KitPC.Habiller(bouton, KitPC.Papier);
            e.bouton = bouton;
            e.filet = bouton.transform.Find("Filet").GetComponent<Image>();
            e.rond = FabriqueUI.Panneau(bouton.transform, "Rond", new Color(0.9f, 0.855f, 0.776f));
            e.rond.sprite = IconesDessinees.Cercle();
            FabriqueUI.Placer(e.rond.rectTransform, new Vector2(0f, 0.5f), new Vector2(12f, 0f), new Vector2(34f, 34f));
            e.numero = KitPC.Texte(e.rond.transform, "Numero", numero.ToString(), 15f, KitPC.Brun, StyleRanch.Titre, TextAlignmentOptions.Center);
            FabriqueUI.Etirer(e.numero.rectTransform);
            e.libelle = KitPC.Texte(bouton.transform, "Etape", NomsEtapes[numero - 1], 11.5f, KitPC.Brun, StyleRanch.Grasse, TextAlignmentOptions.TopLeft);
            e.libelle.fontStyle = FontStyles.UpperCase;
            e.libelle.characterSpacing = 5f;
            FabriqueUI.Etirer(e.libelle.rectTransform);
            e.libelle.margin = new Vector4(58f, 12f, 10f, 0f);
            e.valeur = KitPC.Texte(bouton.transform, "Valeur", "", 16f, KitPC.Encre, StyleRanch.Grasse, TextAlignmentOptions.BottomLeft);
            FabriqueUI.Etirer(e.valeur.rectTransform);
            e.valeur.margin = new Vector4(58f, 0f, 10f, 11f);
            e.valeur.textWrappingMode = TextWrappingModes.NoWrap;
            e.valeur.overflowMode = TextOverflowModes.Ellipsis;
            int n = numero;
            bouton.onClick.AddListener(() => etapeOuverte = etapeOuverte == n ? 0 : n);
            e.liste = KitPC.Pile(pile, "Liste" + numero, 6f, new RectOffset(44, 0, 0, 2));
            return e;
        }

        // ───── Montrer, cacher ─────

        public void Montrer(Employe e)
        {
            employe = e;
            survolee = null;
            formeCadrage = null;
            boites.Clear();
            var taches = e.Taches;
            tacheIndex = taches.Count > 0 && taches[0].Complete && (taches.Count < 2 || !taches[1].Complete) && e.TachesMax > 1 ? Mathf.Min(1, taches.Count) : 0;
            if (tacheIndex >= e.TachesMax) tacheIndex = 0;
            var t = Tache;
            etapeOuverte = t == null ? 1 : t.EtapeSuivante;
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
        public bool Entiere => panneau && etapes[0] != null && etapes[0].bouton && traceur;

        TacheEmploye Tache =>employe && tacheIndex < employe.Taches.Count ? employe.Taches[tacheIndex] : null;

        void ChoisirTache(int index)
        {
            if (!employe || index > employe.Taches.Count || index >= employe.TachesMax) return;
            tacheIndex = index;
            var t = Tache;
            etapeOuverte = t == null ? 1 : t.EtapeSuivante;
        }

        void RetirerTache()
        {
            var t = Tache;
            if (t == null) return;
            employe.RetirerTache(t);
            tacheIndex = Mathf.Min(tacheIndex, employe.Taches.Count);
            etapeOuverte = Tache == null ? 1 : Tache.EtapeSuivante;
        }

        // ───── Les choix ─────

        List<Component> Possibles(int etape)
        {
            var t = Tache;
            switch (etape)
            {
                case 1: return TacheEmploye.ZonesPossibles();
                case 2: return t != null ? t.PrisesPossibles() : new List<Component>();
                case 3: return t != null ? TacheEmploye.LieuxDe(t.Zone) : new List<Component>();
                case 4: return t != null ? t.ProvisionsPossibles() : new List<Component>();
                default: return new List<Component>();
            }
        }

        static Component Valeur(TacheEmploye t, int etape) => t == null ? null : etape switch
        {
            1 => t.Zone,
            2 => t.Prise,
            3 => t.Lieu,
            4 => t.Etape4,
            _ => null,
        };

        bool Atteinte(int etape)
        {
            var t = Tache;
            return etape == 1 || (t != null && t.Zone && (etape < 4 || t.AvecProvision || t.AvecDepot));
        }

        // On choisit cette chose pour l'étape ouverte ; puis l'étape suivante qui manque s'ouvre (aucune : tout est choisi).
        void Choisir(Component chose)
        {
            if (!employe || !chose || etapeOuverte == 0) return;
            var t = Tache;
            if (t == null)
            {
                if (etapeOuverte != 1) return;
                t = employe.AjouterTache();
                if (t == null) return;
                tacheIndex = employe.Taches.Count - 1;
            }
            bool fait = etapeOuverte switch
            {
                1 => employe.ReglerZone(t, chose),
                2 => employe.ReglerPrise(t, chose),
                3 => employe.ReglerLieu(t, chose),
                _ => employe.ReglerProvision(t, chose),
            };
            if (!fait) { SonsInterface.Sons.commun.refus.Jouer(); return; }
            SonsInterface.Sons.commun.clic.Jouer();
            etapeOuverte = t.EtapeSuivante;
        }

        // La vue, sous la souris (le PC l'appelle à chaque image) : ce qu'on vise parmi les choix de l'étape ouverte ; un clic le choisit.
        // Rend son nom (affiché à côté de la souris), ou null.
        public string Viser(Collider collider, Vector3 sol, bool clic)
        {
            survolee = null;
            if (!employe || etapeOuverte == 0) return null;
            var possibles = Possibles(etapeOuverte);
            // d'abord les objets (une mangeoire dans un poulailler), puis les enclos (n'importe où dedans)
            if (collider)
                foreach (var c in possibles)
                    if (c && !EstZone(c) && collider.transform.IsChildOf(c.transform)) { survolee = c; break; }
            if (!survolee)
                foreach (var c in possibles)
                    if (c && EstZone(c) && Employe.Contient(c, sol)) { survolee = c; break; }
            if (clic && survolee) Choisir(survolee);
            return survolee ? NomDe(survolee, etapeOuverte) : null;
        }

        static bool EstZone(Component c) => TacheEmploye.EstZone(c);

        // ───── Chaque image ─────

        public void Rafraichir()
        {
            if (!employe || !employe.Recrute) { poste.RevenirEcran(); return; }
            var t = Tache;
            if (etapeOuverte != 0 && !Atteinte(etapeOuverte)) etapeOuverte = 0;
            RafraichirPanneau(t);
            Cadrer(t);
            DessinerVue(t);
        }

        void RafraichirPanneau(TacheEmploye t)
        {
            KitPC.Avatar(avatar, employe);
            KitPC.Ecrire(nom, employe.Nom);
            KitPC.Ecrire(loyaute, employe.LoyauteVerrouillee ? $"Loyauté {employe.Loyaute:0} · loyal" : $"Loyauté {employe.Loyaute:0}");

            for (int i = 0; i < 2; i++)
            {
                bool existe = i < employe.TachesMax;
                KitPC.Montrer(boutonsTache[i], existe);
                bool complete = i < employe.Taches.Count && employe.Taches[i].Complete;
                KitPC.Ecrire(libellesTache[i], complete ? $"Tâche {i + 1} ✓" : $"Tâche {i + 1}");
                boutonsTache[i].interactable = i <= employe.Taches.Count;
                KitPC.Teinter(boutonsTache[i], i == tacheIndex ? KitPC.Carte : KitPC.Beige);
            }

            bool connu = t != null && t.TypeConnu;
            KitPC.Montrer(blocTravail, connu);
            if (connu)
            {
                KitPC.Ecrire(travail, TacheEmploye.Travail(t.type));
                KitPC.Ecrire(avecObjet, $"avec : {TacheEmploye.Objet(t.type)}");
            }

            for (int i = 0; i < 4; i++) RafraichirEtape(etapes[i], i + 1, t);

            var arrets = t != null ? t.Trajet() : null;
            bool avecTrajet = arrets != null && arrets.Count > 1;
            KitPC.Montrer(blocTrajet, avecTrajet);
            if (avecTrajet)
            {
                var lignes = new System.Text.StringBuilder();
                for (int i = 0; i < arrets.Count; i++)
                {
                    var (chose, geste, retour) = arrets[i];
                    if (i > 0) lignes.Append('\n');
                    lignes.Append($"{i + 1}. {(retour ? "Retour" : NomDe(chose, 0))}");
                    if (geste != null) lignes.Append($" <color=#73492E>· {geste}</color>");
                }
                KitPC.Ecrire(trajet, lignes.ToString());
            }

            bool prete = t != null && t.Complete;
            KitPC.Ecrire(pret, prete ? "✓ Tâche prête" : "Tâche incomplète");
            var couleur = prete ? KitPC.Vert : KitPC.Orange;
            if (pret.color != couleur) pret.color = couleur;
            var fond = prete ? KitPC.VertClair : KitPC.OrangeClair;
            if (fondPret.color != fond) fondPret.color = fond;

                        KitPC.Montrer(retirer, t != null);
        }

        void RafraichirEtape(Etape e, int numero, TacheEmploye t)
        {
            bool atteinte = Atteinte(numero), ouverte = etapeOuverte == numero;
            var chose = Valeur(t, numero);
            string valeur = chose ? NomDe(chose, numero) + (numero == 2 && chose is Stockage s ? $" · {TacheEmploye.Contenu(s)}" : "") : null;
            // la 4e étape sans choix : les graines sont dans le rangement, les œufs n'ont pas de provision
            bool sansChoix = numero == 4 && t != null && t.TypeConnu && !t.AvecProvision && !t.AvecDepot;
            if (sansChoix) valeur = t.type == TypeTache.Graines ? "Sac de graines (rangement)" : "Aucune";
            // l'étape 4 d'une tâche qui produit : où il range (les œufs : les paniers pleins), avec ce que contient ce rangement
            if (numero == 4 && t != null && t.AvecDepot && t.Depot) valeur = $"{NomDe(t.Depot, 4)} · {TacheEmploye.Contenu(t.Depot)}";
            KitPC.Ecrire(e.libelle, numero == 4 && t != null && t.AvecDepot ? "Range les œufs dans" : NomsEtapes[numero - 1]);
            bool faite = valeur != null;

            e.bouton.interactable = atteinte && !sansChoix;
            KitPC.Teinter(e.bouton, ouverte ? new Color(1f, 0.957f, 0.875f) : KitPC.Papier);
            var filet = ouverte ? KitPC.Or : new Color(KitPC.Brun.r, KitPC.Brun.g, KitPC.Brun.b, 0.28f);
            if (e.filet.color != filet) e.filet.color = filet;
            var rond = ouverte ? KitPC.Or : faite ? KitPC.Vert : new Color(0.9f, 0.855f, 0.776f);
            if (e.rond.color != rond) e.rond.color = rond;
            bool coche = faite && !ouverte;
            // (Merriweather n'a pas le ✓ : il s'affichait en carré ; la coche passe en Source Sans 3)
            var police = coche ? StyleRanch.Grasse : StyleRanch.Titre;
            if (e.numero.font != police) e.numero.font = police;
            KitPC.Ecrire(e.numero, coche ? "✓" : numero.ToString());
            var couleurNumero = ouverte || faite ? Color.white : KitPC.Brun;
            if (e.numero.color != couleurNumero) e.numero.color = couleurNumero;
            KitPC.Ecrire(e.valeur, valeur ?? "À choisir");
            var couleurValeur = valeur == null ? KitPC.Orange : KitPC.Encre;
            if (e.valeur.color != couleurValeur) e.valeur.color = couleurValeur;

            // sa liste, ouverte juste dessous
            bool liste = ouverte && atteinte && !sansChoix;
            KitPC.Montrer(e.liste, liste);
            if (!liste) return;
            var possibles = Possibles(numero);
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
            foreach (var (c, b, l) in e.choix)
            {
                if (!c) continue;
                bool choisi = c == chose;
                string precision = Precision(c, numero);
                KitPC.Ecrire(l, (choisi ? "✓ " : "") + NomDe(c, numero) + (precision != null ? $" <color={(choisi ? "#E3EDD8" : "#73492E")}>· {precision}</color>" : ""));
                KitPC.Teinter(b, choisi ? KitPC.Vert : c == survolee ? StyleRanch.Survol : KitPC.Carte);
            }
        }

        // Ce qui aide à choisir : ce que contient un rangement, le salarié qui a déjà cette brouette ou cet endroit.
        string Precision(Component c, int etape)
        {
            if ((etape == 2 || etape == 4) && c is Stockage s) return TacheEmploye.Contenu(s);
            if (etape == 2 && c is Brouette b) { var e = Employe.AQuiEst(b); return e && e != employe ? e.Nom : null; }
            if (etape == 3) { var e = Employe.QuiSOccupeDe(c, out _); return e && e != employe ? e.Nom : null; }
            return null;
        }

        // ───── La caméra : toute la propriété pour choisir la zone ; ensuite, la zone et ce qui compte à l'étape ouverte ─────

        void Cadrer(TacheEmploye t)
        {
            var forme = $"{employe.GetInstanceID()}|{tacheIndex}|{etapeOuverte}|{(t != null && t.Zone ? t.Zone.GetInstanceID() : 0)}";
            if (forme == formeCadrage) return;
            bool ouverture = formeCadrage == null;
            formeCadrage = forme;
            // à l'ouverture de « Gérer » et pour choisir la zone : tout le terrain (2026-11-22, Benjamin : « faut qu'on voie tout le terrain à
            // l'ouverture du Gérer ») ; la caméra ne s'approche qu'aux étapes suivantes
            if (ouverture || t == null || !t.Zone || etapeOuverte == 1)
            {
                CadrerToutLeTerrain();
                return;
            }
            // la zone choisie, de près (2026-11-22, Benjamin : « faut vraiment avoir une bonne vue dessus pour voir tout de plus près ») ;
            // ce qui est choisi ou proposé n'élargit le cadre que s'il est tout près de la zone (un rangement de la maison n'éloigne pas la
            // caméra : son nom reste dans la liste)
            var choses = new List<Component> { t.Zone };
            var proches = new List<Component> { t.Prise, t.Lieu, t.Provision };
            if (etapeOuverte > 0) proches.AddRange(Possibles(etapeOuverte));
            foreach (var c in proches)
                if (c && !choses.Contains(c) && PresDe(c, t.Zone, 6f)) choses.Add(c);
            // (2026-11-22 : « un plan plus proche » : 1,05 → 0,8 ; la zone remplit la vue libre)
            Englober(choses, t.Zone.transform.position, 0.8f, 3f, LacetFace(t.Zone));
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
        readonly List<(RectTransform rect, TMP_Text texte)> poolNumeros = new List<(RectTransform, TMP_Text)>();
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

        void DessinerVue(TacheEmploye t)
        {
            traceur.Vider();
            pastilles.Clear();
            var camera = poste.CameraVue;
            if (!camera) return;
            float temps = Time.unscaledTime;
            var choisies = new List<Component>();
            if (t != null) foreach (var c in new[] { t.Zone, t.Prise, t.Lieu, t.Provision }) if (c) choisies.Add(c);

            // ce qu'on peut choisir à l'étape ouverte
            if (etapeOuverte != 0)
                foreach (var c in Possibles(etapeOuverte))
                {
                    if (!Visible(c)) continue;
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
                        pastilles.Add(new Pastille { point = p, texte = NomDe(c, etapeOuverte), sorte = c == survolee ? Sorte.Survolee : choisies.Contains(c) ? Sorte.Pris : Sorte.Cible, chose = c });
                }
            // ce qui est déjà choisi (et pas dans la liste ouverte)
            var ouvertes = etapeOuverte != 0 ? Possibles(etapeOuverte) : new List<Component>();
            for (int i = 0; i < choisies.Count; i++)
            {
                var c = choisies[i];
                if (ouvertes.Contains(c) || !Visible(c)) continue;
                var pts = AEcran(camera, CoinsSol(c));
                if (pts == null) continue;
                traceur.Ligne(pts, true, KitPC.Vert, 3.5f);
                if (Point(camera, Haut(c), out var p))
                    pastilles.Add(new Pastille { point = p, texte = NomDe(c, c == t.Lieu ? 3 : 0), sorte = Sorte.Pris, chose = c });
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

            // les trajets : l'autre tâche pâle, celle-ci en blanc vif, avec ses arrêts
            int numeros = 0;
            for (int i = 0; i < employe.Taches.Count; i++)
                if (employe.Taches[i] != t) DessinerTrajet(camera, employe.Taches[i], true, ref numeros, temps);
            if (t != null) DessinerTrajet(camera, t, false, ref numeros, temps);
            for (int i = numeros; i < poolNumeros.Count; i++) KitPC.Montrer(poolNumeros[i].rect, false);

            PoserPastilles();
        }

        void DessinerTrajet(Camera camera, TacheEmploye t, bool pale, ref int numeros, float temps)
        {
            var arrets = t.Trajet();
            if (arrets.Count < 2) return;
            var points = new List<Vector2>();
            foreach (var (chose, _, _) in arrets)
            {
                if (!chose || !Point(camera, Pied(chose), out var p)) return;
                points.Add(p);
            }
            // (plus de pointillés entre les arrêts : retirés le 2026-11-22 à la demande de Benjamin ; restent les numéros et les gestes)
            if (pale) return;
            for (int i = 0; i < arrets.Count; i++)
            {
                var (_, geste, retour) = arrets[i];
                if (retour) continue;
                Numero(numeros++, points[i], i + 1);
                if (geste != null)
                {
                    bool range = i == 0 && arrets[arrets.Count - 1].retour;
                    pastilles.Add(new Pastille { point = points[i] + new Vector2(0f, -26f), texte = $"{i + 1}. {geste}{(range ? " · y range" : "")}", sorte = Sorte.Geste, enBas = true });
                }
            }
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
                bouton.interactable = p.sorte != Sorte.Geste && p.chose && etapeOuverte != 0;
                var chose = p.chose;
                if (bouton.interactable) bouton.onClick.AddListener(() => Choisir(chose));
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

        void Numero(int i, Vector2 point, int numero)
        {
            while (poolNumeros.Count <= i)
            {
                var anneau = FabriqueUI.Panneau(calqueEtiquettes, "Numero", Color.white);
                anneau.sprite = IconesDessinees.Cercle();
                anneau.rectTransform.anchorMin = anneau.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                anneau.rectTransform.sizeDelta = new Vector2(28f, 28f);
                var disque = FabriqueUI.Panneau(anneau.transform, "Disque", KitPC.Encre);
                disque.sprite = IconesDessinees.Cercle();
                FabriqueUI.Etirer(disque.rectTransform, 2.5f);
                var texte = KitPC.Texte(anneau.transform, "Texte", "", 14f, Color.white, StyleRanch.Titre, TextAlignmentOptions.Center);
                FabriqueUI.Etirer(texte.rectTransform);
                poolNumeros.Add((anneau.rectTransform, texte));
            }
            var (rect, t) = poolNumeros[i];
            KitPC.Montrer(rect, true);
            rect.anchoredPosition = point;
            KitPC.Ecrire(t, numero.ToString());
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
