using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // L'ESSAI DE LA PROGRESSION (2026-12-07, Benjamin : « je veux tester, voir l'évolution de chaque étape ; il faut du concret ») :
    // [F8] > Progression (ou le TOUT LANCER « la progression »). Cinq boutons, un par palier de renommée (Inconnu, Un nom, Quelqu'un,
    // Une figure, Le boss) ; un clic met la partie EN COURS dans l'état de cette étape :
    //  - la renommée au milieu du palier (5, 25, 45, 65, 85), le plafond ignoré pendant l'essai (Renommee.IgnorerPlafond) ;
    //  - l'argent qu'on a à peu près à cette étape (au moins `Argents`) ;
    //  - les permis que la renommée permet (achetés), les autres retirés ;
    //  - 8 h si on est hors des heures des commandes ; les offres refaites tout de suite (œufs et bêtes) : le téléphone sonne avec
    //    les clients de cette étape.
    // Puis la liste, en clair, de ce qui est OUVERT et FERMÉ (et pourquoi) : à qui on vend les œufs, les bêtes, les permis, le plafond.
    // La sauvegarde est bloquée jusqu'à la fin du Play (DebugJeu.MarquerUtilise). Journal : Logs/Tests/progression.txt.
    public static class EssaiProgression
    {
        static readonly float[] Renommees = { 5f, 25f, 45f, 65f, 85f };
        static readonly int[] Argents = { 500, 3000, 10000, 30000, 80000 };

        public static int Etape { get; private set; } = -1;
        // Les permis de l'étape donnés avec elle (sinon : les acheter soi-même au bureau du comté ; ceux qu'on a sont gardés)
        public static bool DonnerLesPermis = true;

        static readonly List<(string texte, bool ouvert)> lignesOeufs = new List<(string, bool)>();
        static bool lignesAJour;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Oublier()
        {
            Etape = -1;
            DonnerLesPermis = true;
            lignesOeufs.Clear();
            lignesAJour = false;
        }

        static ReglagesRanch Reglages => ReglagesRanch.Charges;

        public static void Appliquer(int etape)
        {
            var r = Reglages;
            var joueur = Joueur.Actuel;
            if (!r || !joueur) { Debug.LogWarning("Ranch : essai de la progression : pas de joueur ou pas de réglages (lancer la carte principale)."); return; }
            etape = Mathf.Clamp(etape, 0, Renommees.Length - 1);
            Etape = etape;
            DebugJeu.MarquerUtilise($"progression : étape {etape + 1}");

            // la renommée (le plafond ignoré : on essaie l'étape sans tout acheter)
            Renommee.IgnorerPlafond = true;
            var renommee = Renommee.De(joueur);
            float valeur = Renommees[etape];
            if (renommee) renommee.Poser(valeur);
            // l'argent : au moins celui de l'étape
            int manque = Argents[etape] - Argent.Solde;
            if (manque > 0) Argent.Ajouter(manque);
            // les permis : ceux que la renommée permet (achetés), les autres retirés (option)
            if (r.permisVente != null && DonnerLesPermis)
                foreach (var p in r.permisVente)
                {
                    if (p == null) continue;
                    if (valeur >= p.renommeeRequise) { if (!BureauDuComte.A(p.nom)) BureauDuComte.Delivrer(p.nom); }
                    else BureauDuComte.Retirer(p.nom);
                }
            // l'heure : dans les heures des commandes
            var temps = Object.FindAnyObjectByType<Temps>();
            if (temps && (temps.Heure < r.heuresCommandes.x || temps.Heure >= r.heuresCommandes.y - 2f))
                temps.Restaurer(temps.Jour + (temps.Heure >= r.heuresCommandes.y - 2f ? 1 : 0), 8f);
            // les commandes de bêtes (2026-12-07 : ouvertes par le premier pâturage acheté) : fermées à l'étape 1, pour essayer
            // l'ouverture (bouton « Comme si j'achetais un pâturage ») ; ouvertes ensuite (passer 20 demande déjà de posséder des terres)
            if (etape == 0) CommandesBetes.FermerPourEssai();
            else CommandesBetes.OuvrirPourEssai($"essai : étape {etape + 1}");
            // les offres : celles de cette étape, tout de suite
            CommandesOeufs.RefaireLesOffres();
            CommandesBetes.RefaireLesOffres();
            CommandesBetes.OffresDeChaqueNiveau();
            lignesAJour = false;

            Noter($"ÉTAPE {etape + 1} « {Renommee.NomPalier(Renommee.PalierDe(valeur))} » : renommée {valeur:0}, argent {Argent.Solde} $, " +
                  $"permis : {(BureauDuComte.Obtenus.Count > 0 ? string.Join(", ", BureauDuComte.Obtenus) : "aucun")}");
            CalculerLignesOeufs();
            var ouverts = new List<string>();
            var fermes = new List<string>();
            foreach (var (texte, ouvert) in lignesOeufs) (ouvert ? ouverts : fermes).Add(texte.Trim());
            Noter($"   œufs OUVERTS : {string.Join(" ; ", ouverts)}");
            Noter($"   œufs FERMÉS : {string.Join(" ; ", fermes)}");
            var betes = new List<string>();
            if (r.clientsBetes != null) foreach (var c in r.clientsBetes) if (c != null) betes.Add(LigneBetes(c, valeur, out _).Trim());
            Noter($"   bêtes : {string.Join(" ; ", betes)}");
        }

        // ───── ce qui est ouvert, et pourquoi pas ─────

        // Les clients des œufs (chacun cherche son lieu dans toute la carte : calculé une fois par étape, pas à chaque image).
        static void CalculerLignesOeufs()
        {
            lignesOeufs.Clear();
            lignesAJour = true;
            var r = Reglages;
            if (!r || r.clientsOeufs == null) return;
            float renommee = Renommee.ValeurDe(null);
            foreach (var c in r.clientsOeufs)
            {
                if (c == null) continue;
                var pourquoi = new List<string>();
                if (renommee < c.renommeeRequise) pourquoi.Add($"renommée {c.renommeeRequise:0}");
                if (!string.IsNullOrEmpty(c.permisRequis) && !BureauDuComte.A(c.permisRequis)) pourquoi.Add(c.permisRequis);
                string ou;
                if (c.lieu == "@quartier") ou = "les maisons";
                else if (!CommandesOeufs.OuLivrer(c, out _, out _)) { ou = "?"; pourquoi.Add("PAS SUR LA CARTE"); }
                else
                {
                    float d = CommandesOeufs.DistanceDuRanch(c);
                    ou = $"{d:0} m";
                }
                bool ouvert = pourquoi.Count == 0;
                lignesOeufs.Add(($"   {(ouvert ? "OUVERT" : "fermé")}  {c.nom} ({ou}){(ouvert ? "" : " — " + string.Join(", ", pourquoi))}", ouvert));
            }
        }

        static string LigneBetes(ReglagesRanch.ClientBetes c, float renommee, out bool ouvert)
        {
            var pourquoi = new List<string>();
            if (!CommandesBetes.Ouvertes) pourquoi.Add("pas de pâturage acheté");
            if (renommee < c.renommeeRequise) pourquoi.Add($"renommée {c.renommeeRequise:0}");
            if (!string.IsNullOrEmpty(c.permisRequis) && !BureauDuComte.A(c.permisRequis)) pourquoi.Add(c.permisRequis);
            float d = CommandesBetes.DistanceDuRanch(c);
            if (d < 0f) pourquoi.Add("PAS SUR LA CARTE");
            else if (!CommandesBetes.PeutAcheter(c)) pourquoi.Add("personne pour acheter");
            var niveaux = new List<string>();
            if (c.demandes != null) foreach (var dm in c.demandes) if (dm != null) niveaux.Add($"{dm.etoiles}★ {dm.nomPlusieurs}");
            ouvert = pourquoi.Count == 0;
            return $"   {(ouvert ? "OUVERT" : "fermé")}  {c.nom} ({(d >= 0f ? $"{d:0} m" : "?")} : {string.Join(", ", niveaux)}){(ouvert ? "" : " — " + string.Join(", ", pourquoi))}";
        }

        // ───── [F8] > Progression ─────

        // ───── [F8] > Vendre (réorganisé le 2026-12-08, Benjamin : « beaucoup trop de boutons, pas lisible ») ─────

        // Les 5 étapes : un bouton chacune (celle en cours en or) et le choix de donner leurs permis.
        public static void DessinerEtapes()
        {
            if (!Reglages || !Joueur.Actuel) { GUILayout.Label("Lancer la carte principale (Play)."); return; }
            GUILayout.BeginHorizontal();
            for (int i = 0; i < Renommees.Length; i++)
            {
                var avant = GUI.color;
                if (i == Etape) GUI.color = new Color(1f, 0.85f, 0.4f);
                if (GUILayout.Button($"{i + 1}. {Renommee.NomPalier(Renommee.PalierDe(Renommees[i]))}")) Appliquer(i);
                GUI.color = avant;
            }
            GUILayout.EndHorizontal();
            DonnerLesPermis = GUILayout.Toggle(DonnerLesPermis, " avec les permis de l'étape (décoché : tu les achètes toi-même, plus bas)");
        }

        // Qui t'achète (vert) et qui pas encore (rouge, et pourquoi) ; le plafond de renommée.
        public static void DessinerOuvertures()
        {
            var r = Reglages;
            if (!r || !Joueur.Actuel) return;
            float renommee = Renommee.ValeurDe(null);
            // (2026-12-08, PaliersMissions) chaque palier atteint donne ses missions, s'il est coché dans le téléphone
            var paliers = new List<string>();
            for (int p = 0; p <= PaliersMissions.DuJoueur && p < PaliersMissions.Nombre; p++)
                paliers.Add($"{Renommee.NomPalier(p)} {(PaliersMissions.Coche(p) ? (PaliersMissions.Sans1Etoile(p) ? "2★ 3★" : "1★ 2★ 3★") : "COUPÉ")}");
            GUILayout.Label($"Missions par palier : {string.Join("   ·   ", paliers)}");
            GUILayout.BeginHorizontal();
            DebugJeu.SousTitre("ŒUFS");
            if (GUILayout.Button("Recalculer (gèle le jeu une seconde)", GUILayout.Width(260f))) lignesAJour = false;
            GUILayout.EndHorizontal();
            if (Event.current.type == EventType.Layout && !lignesAJour) CalculerLignesOeufs();
            foreach (var (texte, ouvert) in lignesOeufs) Ligne(texte, ouvert);
            DebugJeu.SousTitre(CommandesBetes.Ouvertes ? "BÊTES" : "BÊTES : FERMÉES (pas de pâturage acheté)");
            if (r.clientsBetes != null)
                foreach (var c in r.clientsBetes)
                    if (c != null) { string t = LigneBetes(c, renommee, out bool ouvert); Ligne(t, ouvert); }
            DebugJeu.SousTitre($"PLAFOND DE RENOMMÉE (ce que tu possèdes) : {PlafondRenommee.Valeur:0}{(Renommee.IgnorerPlafond ? " (ignoré pendant l'essai)" : "")}");
            foreach (var part in PlafondRenommee.Parts) DebugJeu.Note($"   +{part.valeur:0}  {part.quoi}");
        }

        // Chaque panier de la scène plein (ceux qu'on porte et les autres).
        public static void RemplirPaniers()
        {
            DebugJeu.MarquerUtilise("progression : paniers remplis");
            int n = 0;
            foreach (var p in Panier.Tous)
                if (p && p.Oeufs < p.Contenance) { p.RestaurerOeufs(p.Contenance); n++; }
            Noter($"paniers remplis : {n}");
        }

        // Les bêtes qui restent à livrer, pour chaque commande de bêtes acceptée (créées à côté de John, réglées pour convenir).
        public static void DonnerBetes()
        {
            int n = 0;
            foreach (var c in new List<CommandesBetes.Commande>(CommandesBetes.Commandes))
                if (c != null && c.acceptee)
                {
                    n++;
                    string pourquoi = CommandesBetes.DonnerBetes(c);
                    Noter($"bêtes de la commande de {c.client} : {pourquoi ?? "créées à côté de John"}");
                }
            if (n == 0) Noter("aucune commande de bêtes acceptée : en accepter une dans le téléphone (appli Commandes)");
        }

        static void Ligne(string texte, bool ouvert) => DebugJeu.Ligne(texte, ouvert);

        // ───── Journal (éditeur) : Logs/Tests/progression.txt ─────

#if UNITY_EDITOR
        static bool journalOuvert;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void RouvrirJournal() => journalOuvert = false;
#endif

        static void Noter(string quoi)
        {
            Debug.Log("Ranch : progression : " + quoi);
#if UNITY_EDITOR
            try
            {
                const string chemin = "Logs/Tests/progression.txt";
                System.IO.Directory.CreateDirectory("Logs/Tests");
                if (!journalOuvert)
                {
                    journalOuvert = true;
                    System.IO.File.WriteAllText(chemin, $"Essai de la progression — {System.DateTime.Now:yyyy-MM-dd HH:mm:ss}\n");
                }
                System.IO.File.AppendAllText(chemin, $"[{Time.timeSinceLevelLoad:0.0} s] {quoi}\n");
            }
            catch (System.Exception) { }
#endif
        }
    }
}
