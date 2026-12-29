using System;
using System.Linq;
using System.Threading;
using Yarn.Unity;

#nullable enable

namespace Ranch
{
    // Montre les dialogues Yarn dans le rectangle de dialogue du jeu (MenuDialogue : en bas, le nom, la réplique, les choix numérotés).
    // LE JEU LIBRE SANS CHOIX (2026-11-30, Benjamin : « quand le joueur ne peut pas choisir, qu'il puisse se déplacer, que ça ne bloque pas
    // le gameplay ; quand il y a des questions qu'il peut choisir, là on bloque ; s'il s'éloigne, le dialogue disparaît, quand il se
    // rapproche, il réapparaît » ; choisi : les répliques passent TOUTES SEULES ; trop loin, la conversation finit) :
    //  - une RÉPLIQUE SEULE (et des choix qui ne sont que « … ») : affichée SANS bloquer (le joueur marche, regarde, frappe), le temps de la
    //    lire (`lectureRepliqueSeule` au moins, puis selon sa longueur ; ou la durée de sa carte, #duree:<s>), puis la suite toute seule ;
    //    le joueur plus loin que `distanceZoneDialogue` de celui qui parle : cachée (le temps s'arrête), elle revient quand il revient ;
    //    plus loin que `distanceAbandonDialogue` : la conversation se termine. (Remplace le clic gauche des commerçants du 2026-11-11 et le
    //    « … » à cliquer des autres PNJ.)
    //  - des CHOIX : bloqué (souris libre, on clique) ; la réplique juste avant passe d'abord seule, sans bloquer ; « Choix tout de suite »
    //    (#direct) : la phrase et les choix ensemble ;
    //  - [E] ou Échap ferment la conversation quand elle bloque.
    // Le nom affiché vient TOUJOURS de la fiche de celui qui parle, lue au moment où il parle (2026-11-09, demande de Benjamin : on ne
    // change pas ce nom à la main, mais un personnage renommé l'est aussi dans ses dialogues) : l'éditeur écrit « #qui:<identifiant> »
    // sur chaque réplique ; « PNJ: » = le PNJ à qui l'on parle ; le nom écrit dans le .yarn ne sert que si la fiche est introuvable.
    // Le texte passe par Langue.T (MenuDialogue).
    public class PresentateurDialogueRanch : DialoguePresenterBase
    {
        public Mains? Mains;
        public string NomParDefaut = "";
        // Le nom écrit par l'éditeur de dialogues pour « le PNJ à qui l'on parle » : remplacé par son vrai nom.
        public const string NomDuPnj = "PNJ";
        // L'étiquette d'une réplique qui donne la fiche de celui qui parle (« #qui:<identifiant> »).
        public const string EtiquetteQui = "qui:";
        // La durée choisie dans la carte (« #duree:2.5 », secondes) : la réplique reste seule ce temps, puis les choix ou la suite.
        public const string EtiquetteDuree = "duree:";
        // « Choix tout de suite » sur la carte (2026-11-25) : les choix arrivent avec la phrase, sans attendre ; sans texte : les choix seuls.
        public const string EtiquetteDirect = "direct", EtiquetteSansTexte = "sans_texte";
        // Sur un choix : « #visible:f,g » = il n'est montré que si toutes ces fonctions sont vraies (sinon il n'a plus de sens : caché).
        public const string EtiquetteVisible = "visible:";
        string nom = "", replique = "";
        // La dernière réplique montrée (et qui la disait) : une action qui propose ses propres choix (« Lui dire sur quel terrain travailler »)
        // les affiche sous elle (2026-11-18).
        public static string DernierNom = "", DerniereReplique = "";
        readonly System.Collections.Generic.Dictionary<string, ProfilPnj> fiches = new System.Collections.Generic.Dictionary<string, ProfilPnj>();

        // Une action le demande (vente payée, 2026-12-20) : la prochaine réplique est la dernière, la conversation se ferme après elle, quelles que
        // soient les cartes qui suivent dans le graphe (« Autre chose ? »).
        public static bool FinirApresReplique;
        // Une action le demande (les bêtes livrées ont pris des coups, 2026-12-28) : la prochaine réplique est remplacée par celle-ci, une fois.
        public static string AutreReplique;

        async YarnTask DerniereRepliquePuisFin(float duree)
        {
            FinirApresReplique = false;
            if (!string.IsNullOrEmpty(replique) && !await RepliqueLibre(duree)) return;
            MenuDialogue.FermerMaintenant();
            Arreter();
        }

        public override YarnTask OnDialogueStartedAsync()
        {
            FinirApresReplique = false;
            AutreReplique = null;
            // les fiches chargées (celles des PNJ de la scène et celles de leurs dialogues), relues à chaque conversation
            fiches.Clear();
            foreach (var f in UnityEngine.Resources.FindObjectsOfTypeAll<ProfilPnj>())
                if (f && !string.IsNullOrEmpty(f.identifiant)) fiches[f.identifiant] = f;
            return YarnTask.CompletedTask;
        }

        string NomDe(LocalizedLine line, string[] tags)
        {
            foreach (var t in tags)
                if (t.StartsWith(EtiquetteQui) && fiches.TryGetValue(t.Substring(EtiquetteQui.Length), out var f) && f) return f.nom;
            return string.IsNullOrEmpty(line.CharacterName) || line.CharacterName == NomDuPnj ? NomParDefaut : line.CharacterName!;
        }

        static float DureeDe(string[] tags)
        {
            foreach (var t in tags)
                if (t.StartsWith(EtiquetteDuree) && float.TryParse(t.Substring(EtiquetteDuree.Length), System.Globalization.NumberStyles.Float,
                        System.Globalization.CultureInfo.InvariantCulture, out float s))
                    return s;
            // un .yarn écrit avant le 2026-11-13 (« 2 s puis la suite ») : 2 s, jusqu'à ce que l'éditeur le réécrive
            return tags.Contains("auto") ? 2f : 0f;
        }

        public override YarnTask OnDialogueCompleteAsync()
        {
            if (MenuDialogue.Ouverte) MenuDialogue.FermerMaintenant();
            return YarnTask.CompletedTask;
        }

        public override async YarnTask RunLineAsync(LocalizedLine line, LineCancellationToken token)
        {
            if (!Mains) return;
            var tags = line.Metadata ?? Array.Empty<string>();
            nom = NomDe(line, tags);
            replique = line.TextWithoutCharacterName.Text;
            if (!string.IsNullOrEmpty(AutreReplique)) replique = AutreReplique;
            AutreReplique = null;
            DernierNom = nom;
            DerniereReplique = replique;

            // CHOIX TOUT DE SUITE : rien ici, RunOptionsAsync montre la phrase et les choix ensemble (passe avant la durée et le commerçant)
            if (tags.Contains(EtiquetteDirect))
            {
                if (tags.Contains(EtiquetteSansTexte)) DerniereReplique = replique = "";
                return;
            }

            // LA RÉPLIQUE JUSTE AVANT DES CHOIX (« lastline ») : rien ici, elle arrive EN MÊME TEMPS que les réponses (RunOptionsAsync)
            // (2026-11-30, Benjamin : « quand le joueur doit répondre, il faut que la phrase soit en même temps que les réponses, direct ; pas
            // la phrase, puis attendre, puis les questions »)
            if (tags.Contains("lastline")) return;

            // UNE RÉPLIQUE SEULE : affichée sans bloquer, le temps de la lire (ou la durée de sa carte), puis la suite toute seule ([E] la passe)
            float duree = DureeDe(tags);
            if (duree <= 0f) duree = TempsRepliqueSeule(replique);
            if (FinirApresReplique) await DerniereRepliquePuisFin(duree);
            else await RepliqueLibre(duree);
        }

        // La réplique à l'écran sans bloquer pendant « duree » secondes de jeu où le joueur est dans la zone ; loin : cachée (le temps
        // s'arrête) ; trop loin : la conversation finit. Faux : elle s'est arrêtée (fermée, ou le joueur est parti).
        async YarnTask<bool> RepliqueLibre(float duree)
        {
            MenuDialogue.Afficher(Mains!, nom, replique, Array.Empty<string>(), null);
            MenuDialogue.MontrerSuite(true);   // « [E] Suivant » (2026-11-30)
            float reste = duree;
            bool parti = false;
            await YarnTask.WaitUntil(() =>
            {
                if (!MenuDialogue.Ouverte) return true;
                float distance = DistanceInterlocuteur();
                var r = ReglagesRanch.Charges;
                if (distance > (r ? r.distanceAbandonDialogue : 20f)) { parti = true; return true; }
                bool loin = distance > DialoguePnj.LimiteZone;
                MenuDialogue.Pause(loin);
                if (!loin && MenuDialogue.SuiteDemandee()) return true;   // [E] : la suite tout de suite
                if (!loin) reste -= UnityEngine.Time.deltaTime;
                return reste <= 0f;
            }, CancellationToken.None);
            MenuDialogue.MontrerSuite(false);
            if (parti || !MenuDialogue.Ouverte)
            {
                if (parti) UnityEngine.Debug.Log($"Ranch : dialogue : le joueur est parti loin de {NomParDefaut} : la conversation se termine.");
                MenuDialogue.FermerMaintenant();
                Arreter();
                return false;
            }
            return true;
        }

        // La distance (à plat) du joueur à celui à qui il parle (0 : inconnue).
        static float DistanceInterlocuteur()
        {
            var mains = PontYarn.MainsEnCours;
            var pnj = PontYarn.PnjObjetEnCours;
            if (!mains || !pnj) return 0f;
            var joueur = mains.Joueur ? mains.Joueur.transform.position : mains.transform.position;
            return UnityEngine.Vector3.ProjectOnPlane(joueur - DialoguePnj.RacineDe(pnj).position, UnityEngine.Vector3.up).magnitude;
        }

        // Le PNJ à qui l'on parle est-il un commerçant (posé par DialoguePnj à chaque conversation) ? (Plus de différence depuis le
        // 2026-11-30 : toutes les répliques seules passent toutes seules.)
        public bool Commercant;
        const string Continuer = "…";

        // Le temps de lire une réplique (ReglagesRanch, section Dialogues) : le minimum + une seconde par « lettres par seconde » lettres, au
        // plus le maximum.
        float TempsDeLecture(string texte)
        {
            var r = ReglagesRanch.Charges;
            float min = r ? r.lectureMinDialogue : 0.8f, max = r ? r.lectureMaxDialogue : 4f, vitesse = r ? r.lettresParSecondeDialogue : 25f;
            int lettres = string.IsNullOrEmpty(texte) ? 0 : texte.Length;
            return UnityEngine.Mathf.Clamp(min + lettres / UnityEngine.Mathf.Max(1f, vitesse), min, UnityEngine.Mathf.Max(min, max));
        }

        // Une réplique seule (qui passe toute seule) : au moins `lectureRepliqueSeule`.
        float TempsRepliqueSeule(string texte)
        {
            var r = ReglagesRanch.Charges;
            return UnityEngine.Mathf.Max(r ? r.lectureRepliqueSeule : 1.8f, TempsDeLecture(texte));
        }

        public override async YarnTask<DialogueOption?> RunOptionsAsync(DialogueOption[] options, LineCancellationToken token)
        {
            if (!Mains) return null;
            if (FinirApresReplique) { await DerniereRepliquePuisFin(TempsRepliqueSeule(replique)); return null; }
            // un choix qui n'a plus de sens (#visible faux : dette déjà payée…) est CACHÉ ; un choix impossible pour l'instant (sa condition
            // est fausse : pas assez d'argent) reste montré, GRISÉ (2026-11-13, Benjamin)
            var dispo = options.Where(o => PontYarn.Visible(o.Line.Metadata)).ToArray();
            if (dispo.Length == 0)
            {
                // plus aucun choix qui ait un sens : la réplique (pas encore montrée, « lastline »), puis la conversation s'arrête
                if (!string.IsNullOrEmpty(replique)) await RepliqueLibre(TempsRepliqueSeule(replique));
                Arreter();
                return null;
            }
            // des choix qui ne sont que « … » (fermer une réplique) : ce n'est pas un vrai choix : la réplique seule (RunLineAsync ne l'a pas
            // montrée : « lastline »), le temps de la lire ou [E], puis la suite
            if (dispo.All(o => o.Line.TextWithoutCharacterName.Text.Trim() == Continuer))
            {
                if (string.IsNullOrEmpty(replique)) return dispo[0];
                return await RepliqueLibre(TempsRepliqueSeule(replique)) ? dispo[0] : null;
            }
            int choisi = -1;
            MenuDialogue.Afficher(Mains!, nom, replique, dispo.Select(o => o.Line.TextWithoutCharacterName.Text).ToArray(), i => choisi = i,
                dispo.Select(o => o.IsAvailable).ToArray());
            // le jeu reste libre ([1]…[9] choisissent) : loin, caché ; trop loin, la conversation finit (2026-11-30)
            bool parti = false;
            await YarnTask.WaitUntil(() =>
            {
                if (choisi >= 0 || !MenuDialogue.Ouverte || token.NextContentToken.IsCancellationRequested) return true;
                float distance = DistanceInterlocuteur();
                var r = ReglagesRanch.Charges;
                if (distance > (r ? r.distanceAbandonDialogue : 20f)) { parti = true; return true; }
                MenuDialogue.Pause(distance > DialoguePnj.LimiteZone);
                return false;
            }, CancellationToken.None);
            if (parti || choisi < 0 || choisi >= dispo.Length)
            {
                MenuDialogue.FermerMaintenant();
                Arreter();
                return null;
            }
            return dispo[choisi];
        }

        void Arreter()
        {
            var runner = GetComponent<DialogueRunner>();
            if (runner && runner.IsDialogueRunning) _ = runner.Stop();
        }
    }
}
