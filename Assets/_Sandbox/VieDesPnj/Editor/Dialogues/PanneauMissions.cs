using System.Collections.Generic;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Ranch.Editeur
{
    // L'ACCUEIL d'un personnage dans la fenêtre des dialogues (2026-11-14, Benjamin : « au début c'est juste des blocs ! on doit pas voir
    // des cartes reliées. Il y a la catégorie Missions, et dialogue de base. Et ensuite selon sur quoi on clique, LÀ on voit les dialogues
    // reliés ») :
    //  - ACCUEIL : deux catégories de BLOCS : « Dialogue de base » (son rôle, ce qui ne bouge pas : un clic → son graphe) et « Missions »
    //    (un bloc par mission, avec ses étapes ; un clic → la mission ; « + Nouvelle mission ») ;
    //  - une MISSION : son nom, « Où en est-elle ? » (une situation : les fonctions des cartes « Selon… »), puis un bloc par étape (rien,
    //    « passe en premier », « choix au menu » + la phrase du joueur) ; « Ouvrir ▸ » → le graphe de cette étape ;
    //  - un GRAPHE : les cartes reliées ; « ← Accueil » (en haut à gauche) ramène aux blocs.
    // Une mission (Docs/Missions.md) : chaque étape est un sous-dialogue ; sa sortie « Dialogue normal » ramène au dialogue habituel du PNJ.
    public partial class FenetreDialogues
    {
        enum Niveau { Accueil, Mission, Graphe }
        Niveau niveau = Niveau.Accueil;
        string missionOuverte;
        VisualElement accueil;
        ScrollView contenuAccueil;

        static readonly List<string> Moments = new List<string> { "Rien", "Passe en premier", "Choix au menu" };
        static readonly Color CouleurBase = new Color(0.27f, 0.43f, 0.6f), CouleurMission = new Color(0.78f, 0.52f, 0.24f),
            CouleurMenu = new Color(0.36f, 0.55f, 0.3f), CouleurRien = new Color(0.36f, 0.35f, 0.33f),
            FondBloc = new Color(0.24f, 0.23f, 0.22f), BordBloc = new Color(0.4f, 0.38f, 0.35f), BordSurvol = new Color(0.94f, 0.77f, 0.46f),
            FondAccueil = new Color(0.16f, 0.15f, 0.14f), TexteDoux = new Color(0.8f, 0.78f, 0.72f);

        // Posé par-dessus la vue du graphe (dans la même zone).
        VisualElement ConstruireAccueil()
        {
            accueil = new VisualElement { style = { position = Position.Absolute, left = 0, right = 0, top = 0, bottom = 0, backgroundColor = FondAccueil } };
            contenuAccueil = new ScrollView { style = { flexGrow = 1 } };
            var dedans = contenuAccueil.contentContainer.style;
            dedans.paddingLeft = 24; dedans.paddingRight = 24; dedans.paddingTop = 18; dedans.paddingBottom = 24;
            accueil.Add(contenuAccueil);
            // « ← Accueil » dans le graphe : retour aux blocs (à la mission si on venait d'une de ses étapes)
            vue.RetourAccueil = () =>
            {
                niveau = string.IsNullOrEmpty(missionOuverte) ? Niveau.Accueil : Niveau.Mission;
                RemplirMissions();
            };
            return accueil;
        }

        // Retour aux blocs du personnage (un autre personnage choisi, un dialogue chargé).
        void MontrerAccueil()
        {
            niveau = Niveau.Accueil;
            missionOuverte = null;
            RemplirMissions();
        }

        // Remet à jour ce qu'on voit : les blocs (accueil, mission) ou le graphe.
        void RemplirMissions()
        {
            if (accueil == null) return;
            bool blocs = graphe && niveau != Niveau.Graphe;
            accueil.style.display = blocs ? DisplayStyle.Flex : DisplayStyle.None;
            vue.style.display = blocs ? DisplayStyle.None : DisplayStyle.Flex;
            if (!blocs) return;
            contenuAccueil.Clear();
            var m = niveau == Niveau.Mission ? graphe.missions.Find(x => x.id == missionOuverte) : null;
            if (m == null)
            {
                niveau = Niveau.Accueil;
                missionOuverte = null;
                RemplirAccueil();
            }
            else RemplirMission(m);
        }

        // ───── l'accueil : Dialogue de base, Missions ─────

        void RemplirAccueil()
        {
            contenuAccueil.Add(GrandTitre(graphe.personnage ? graphe.personnage.nom : NomSysteme(graphe)));
            if (!graphe.personnage)
            {
                contenuAccueil.Add(Section("Dans la liste"));
                contenuAccueil.Add(BlocDansLaListe());
            }

            contenuAccueil.Add(Section("Dialogue de base"));
            var rangeeBase = Rangee();
            var (blocBase, corpsBase) = Bloc("Dialogue de base", CouleurBase);
            foreach (var (texte, choix) in ResumeBase()) corpsBase.Add(Petit(choix ? "• " + texte : $"« {texte} »", !choix));
            Cliquable(blocBase, OuvrirBase);
            rangeeBase.Add(blocBase);
            contenuAccueil.Add(rangeeBase);

            contenuAccueil.Add(Section("Missions"));
            var rangeeMissions = Rangee();
            foreach (var m in graphe.missions.ToArray())
            {
                var (bloc, corps) = Bloc(m.nom, CouleurMission);
                var situation = CatalogueDialogue.TrouverSelon(m.selon);
                corps.Add(Petit(situation != null ? situation.libelle : "(situation à choisir)", true));
                if (situation != null)
                    foreach (var (valeur, libelle) in situation.cas)
                    {
                        var e = m.EtapeDe(valeur);
                        if (e == null || e.moment == GrapheDialogue.Moment.Rien) continue;
                        corps.Add(Petit($"• {libelle} : {Moments[(int)e.moment].ToLowerInvariant()}"));
                    }
                var mission = m;
                Cliquable(bloc, () => { niveau = Niveau.Mission; missionOuverte = mission.id; RemplirMissions(); });
                rangeeMissions.Add(bloc);
            }
            var (nouveau, _) = Bloc("+ Nouvelle mission", CouleurRien);
            nouveau.style.minHeight = 50;
            Cliquable(nouveau, () =>
            {
                Undo.RecordObject(graphe, "Nouvelle mission");
                var m = graphe.NouvelleMission($"Mission {graphe.missions.Count + 1}");
                Modifie();
                niveau = Niveau.Mission;
                missionOuverte = m.id;
                RemplirMissions();
            });
            rangeeMissions.Add(nouveau);
            contenuAccueil.Add(rangeeMissions);
        }

        // Ce que dit le dialogue de base, en bref : la réplique du menu de sujets et ses choix ; sinon sa première réplique.
        List<(string texte, bool choix)> ResumeBase()
        {
            var l = new List<(string, bool)>();
            var menu = graphe.cartes.Find(c => c.type == GrapheDialogue.TypeCarte.Replique && c.menu && GrapheDialogue.Dans(c, ""));
            var replique = menu ?? graphe.cartes.Find(c => c.type == GrapheDialogue.TypeCarte.Replique && GrapheDialogue.Dans(c, ""));
            if (replique == null) { l.Add(("(vide)", true)); return l; }
            l.Add((Court(replique.texte), false));
            foreach (var ch in replique.choix) l.Add((Court(ch.texte), true));
            return l;
        }

        void OuvrirBase()
        {
            niveau = Niveau.Graphe;
            missionOuverte = null;
            RemplirMissions();
            vue.OuvrirDepuisAccueil("");
        }

        // ───── une mission : ses réglages, puis un bloc par étape ─────

        void RemplirMission(GrapheDialogue.Mission m)
        {
            var haut = new VisualElement { style = { flexDirection = FlexDirection.Row, alignItems = Align.Center } };
            haut.Add(new Button(MontrerAccueil) { text = "← Accueil" });
            var titre = GrandTitre(m.nom);
            titre.style.marginLeft = 10;
            haut.Add(titre);
            contenuAccueil.Add(haut);

            var reglages = new VisualElement { style = { maxWidth = 560, marginTop = 10 } };
            var nom = new TextField("Nom") { value = m.nom, isDelayed = true };
            nom.labelElement.style.minWidth = 120;
            nom.RegisterValueChangedCallback(e =>
            {
                if (string.IsNullOrWhiteSpace(e.newValue)) return;
                Undo.RecordObject(graphe, "Nom de la mission");
                m.nom = e.newValue.Trim();
                // ses graphes suivent (le nom qu'on voit en haut quand on est dedans)
                foreach (var et in m.etapes) { var gr = graphe.TrouverGroupe(et.groupe); if (gr != null) gr.nom = $"{m.nom} · {et.valeur}"; }
                Modifie();
                RemplirMissions();
            });
            reglages.Add(nom);

            // où en est-elle : une situation (Selon…)
            var selons = CatalogueDialogue.Selons;
            var libelles = new List<string> { "(choisir)" };
            foreach (var s in selons) libelles.Add(s.libelle);
            var actuelle = CatalogueDialogue.TrouverSelon(m.selon);
            var choixSelon = new PopupField<string>("Où en est-elle ?", libelles, actuelle != null ? actuelle.libelle : "(choisir)");
            choixSelon.labelElement.style.minWidth = 120;
            choixSelon.RegisterValueChangedCallback(e =>
            {
                var s = selons.Find(x => x.libelle == e.newValue);
                Undo.RecordObject(graphe, "Situation de la mission");
                m.selon = s?.fonction;
                Modifie();
                RemplirMissions();
            });
            reglages.Add(choixSelon);
            contenuAccueil.Add(reglages);

            contenuAccueil.Add(Section("Étapes"));
            var rangee = Rangee();
            if (actuelle != null)
                foreach (var (valeur, libelle) in actuelle.cas) rangee.Add(BlocEtape(m, valeur, libelle));
            else rangee.Add(Petit("Choisir « Où en est-elle ? » pour voir ses étapes.", true));
            contenuAccueil.Add(rangee);

            var supprimer = new Button(() =>
            {
                if (!EditorUtility.DisplayDialog("Supprimer la mission", $"Supprimer « {m.nom} » et les graphes de ses étapes ?", "Supprimer", "Annuler")) return;
                Undo.RecordObject(graphe, "Supprimer une mission");
                foreach (var et in m.etapes)
                {
                    if (string.IsNullOrEmpty(et.groupe)) continue;
                    graphe.cartes.RemoveAll(c => c.groupe == et.groupe);
                    graphe.groupes.RemoveAll(gr => gr.id == et.groupe);
                }
                graphe.missions.Remove(m);
                Modifie();
                vue.Recharger();
                MontrerAccueil();
            }) { text = "Supprimer la mission" };
            supprimer.style.alignSelf = Align.FlexStart;
            supprimer.style.marginTop = 16;
            contenuAccueil.Add(supprimer);
        }

        // Le bloc d'une étape : quand elle se joue (rien, en premier, au menu + la phrase du joueur), un aperçu, « Ouvrir ▸ ».
        VisualElement BlocEtape(GrapheDialogue.Mission m, string valeur, string libelle)
        {
            var etape = m.EtapeDe(valeur);
            var moment = etape != null ? etape.moment : GrapheDialogue.Moment.Rien;
            var couleur = moment == GrapheDialogue.Moment.EnPremier ? CouleurMission : moment == GrapheDialogue.Moment.AuMenu ? CouleurMenu : CouleurRien;
            var (bloc, corps) = Bloc(libelle, couleur);

            var choixMoment = new PopupField<string>(Moments, Moments[(int)moment]);
            choixMoment.RegisterValueChangedCallback(e =>
            {
                Undo.RecordObject(graphe, "Étape de mission");
                var et = m.EtapeDe(valeur);
                if (et == null) { et = new GrapheDialogue.Etape { valeur = valeur }; m.etapes.Add(et); }
                et.moment = (GrapheDialogue.Moment)Moments.IndexOf(e.newValue);
                if (et.moment != GrapheDialogue.Moment.Rien) graphe.GroupeDe(m, et);   // son graphe, créé la première fois
                Modifie();
                vue.Recharger();
                RemplirMissions();
            });
            corps.Add(choixMoment);

            if (etape != null && moment == GrapheDialogue.Moment.AuMenu)
            {
                corps.Add(Petit("Le joueur dit :", true));
                var phrase = new TextField { value = etape.choix, isDelayed = true, multiline = true };
                phrase.style.whiteSpace = WhiteSpace.Normal;
                phrase.RegisterValueChangedCallback(e =>
                {
                    Undo.RecordObject(graphe, "Phrase du joueur");
                    etape.choix = e.newValue;
                    Modifie();
                });
                corps.Add(phrase);
            }

            if (etape != null && moment != GrapheDialogue.Moment.Rien)
            {
                // un aperçu : sa première réplique
                var premiere = graphe.cartes.Find(c => c.type == GrapheDialogue.TypeCarte.Replique && c.groupe == etape.groupe);
                if (premiere != null) corps.Add(Petit($"« {Court(premiere.texte)} »", true));
                var ouvrir = new Button(() => OuvrirEtape(m, etape)) { text = "Ouvrir ▸" };
                ouvrir.style.marginTop = 6;
                ouvrir.style.alignSelf = Align.FlexEnd;
                corps.Add(ouvrir);
            }
            return bloc;
        }

        void OuvrirEtape(GrapheDialogue.Mission m, GrapheDialogue.Etape etape)
        {
            Undo.RecordObject(graphe, "Ouvrir une étape");
            var gr = graphe.GroupeDe(m, etape);
            Modifie();
            niveau = Niveau.Graphe;
            missionOuverte = m.id;
            RemplirMissions();
            vue.OuvrirDepuisAccueil(gr.id);
        }

        // ───── briques ─────

        static (VisualElement bloc, VisualElement corps) Bloc(string titre, Color couleur)
        {
            var bloc = new VisualElement { style = { width = 280, minHeight = 110, marginRight = 14, marginBottom = 14, backgroundColor = FondBloc, overflow = Overflow.Hidden } };
            Arrondir(bloc, 8f);
            Border(bloc, BordBloc);
            var tete = new Label(titre) { style = { backgroundColor = couleur, color = Color.white, unityFontStyleAndWeight = FontStyle.Bold, fontSize = 14,
                paddingLeft = 10, paddingRight = 10, paddingTop = 7, paddingBottom = 7, whiteSpace = WhiteSpace.Normal } };
            bloc.Add(tete);
            var corps = new VisualElement { style = { paddingLeft = 10, paddingRight = 10, paddingTop = 8, paddingBottom = 10 } };
            bloc.Add(corps);
            return (bloc, corps);
        }

        // Tout le bloc se clique ; il s'entoure d'or sous la souris.
        static void Cliquable(VisualElement bloc, System.Action clic)
        {
            bloc.RegisterCallback<MouseEnterEvent>(_ => Border(bloc, BordSurvol));
            bloc.RegisterCallback<MouseLeaveEvent>(_ => Border(bloc, BordBloc));
            bloc.RegisterCallback<MouseDownEvent>(e => { if (e.button == 0) { e.StopPropagation(); clic(); } });
        }

        static void Border(VisualElement v, Color c)
        {
            v.style.borderLeftWidth = v.style.borderRightWidth = v.style.borderTopWidth = v.style.borderBottomWidth = 1.5f;
            v.style.borderLeftColor = v.style.borderRightColor = v.style.borderTopColor = v.style.borderBottomColor = c;
        }

        static void Arrondir(VisualElement v, float r)
        {
            v.style.borderTopLeftRadius = v.style.borderTopRightRadius = v.style.borderBottomLeftRadius = v.style.borderBottomRightRadius = r;
        }

        static VisualElement Rangee() => new VisualElement { style = { flexDirection = FlexDirection.Row, flexWrap = Wrap.Wrap, alignItems = Align.FlexStart } };

        static Label GrandTitre(string texte) =>
            new Label(texte) { style = { fontSize = 20, unityFontStyleAndWeight = FontStyle.Bold, color = new Color(0.95f, 0.9f, 0.8f) } };

        static Label Section(string texte) =>
            new Label(texte.ToUpperInvariant()) { style = { fontSize = 12, unityFontStyleAndWeight = FontStyle.Bold, color = TexteDoux, marginTop = 20, marginBottom = 8, letterSpacing = 2 } };

        static Label Petit(string texte, bool doux = false) =>
            new Label(texte) { style = { whiteSpace = WhiteSpace.Normal, fontSize = 12, marginBottom = 2, color = doux ? TexteDoux : new Color(0.93f, 0.92f, 0.9f) } };

        static string Court(string texte)
        {
            if (string.IsNullOrWhiteSpace(texte)) return "…";
            texte = texte.Replace("\n", " ").Trim();
            return texte.Length <= 80 ? texte : texte.Substring(0, 77) + "…";
        }
    }
}
