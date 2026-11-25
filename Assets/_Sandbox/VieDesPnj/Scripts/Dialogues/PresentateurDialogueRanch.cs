using System;
using System.Linq;
using System.Threading;
using Yarn.Unity;

#nullable enable

namespace Ranch
{
    // Montre les dialogues Yarn dans le rectangle de dialogue du jeu (MenuDialogue : en bas, le nom, la réplique, les choix numérotés).
    //  - un COMMERÇANT (2026-11-11) : toute réplique reste seule à l'écran jusqu'au clic gauche, aucun temps ; avant des choix, le clic les
    //    fait apparaître ;
    //  - les autres PNJ : une réplique seule : « … » pour continuer (clic) ; juste avant des choix (« lastline ») : seule le temps de la
    //    lire, puis les choix ;
    //  - une durée choisie dans la carte (#duree:<s>) passe avant tout : la réplique reste seule ce temps, puis les choix ou la suite ;
    //  - [E] ou Échap ferment la conversation : le dialogue s'arrête.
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

        public override YarnTask OnDialogueStartedAsync()
        {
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
            DernierNom = nom;
            DerniereReplique = replique;

            // CHOIX TOUT DE SUITE : rien ici, RunOptionsAsync montre la phrase et les choix ensemble (passe avant la durée et le commerçant)
            if (tags.Contains(EtiquetteDirect))
            {
                if (tags.Contains(EtiquetteSansTexte)) DerniereReplique = replique = "";
                return;
            }

            // UNE DURÉE CHOISIE dans la carte (2026-11-13, Benjamin) : pour tout PNJ, commerçant compris, elle passe avant le reste.
            float duree = DureeDe(tags);
            if (duree > 0f)
            {
                MenuDialogue.Afficher(Mains!, nom, replique, Array.Empty<string>(), null);
                float fin = UnityEngine.Time.unscaledTime + duree;
                await YarnTask.WaitUntil(() => UnityEngine.Time.unscaledTime >= fin || !MenuDialogue.Ouverte, CancellationToken.None);
                if (!MenuDialogue.Ouverte) Arreter();
                return;
            }

            // UN COMMERÇANT : plus aucun temps (2026-11-11, Benjamin : « pour les commerçants, il n'y a plus de secondes : quand il parle, le
            // dialogue reste à l'écran tant que le joueur ne fait pas clic gauche pour passer ») : toute réplique sans durée (avant des choix ou non)
            // reste seule, avec le signe de la suite (MenuDialogue.SigneSuite), jusqu'au clic gauche ; avant des choix, le clic les fait apparaître.
            if (Commercant)
            {
                MenuDialogue.Afficher(Mains!, nom, replique, Array.Empty<string>(), null);
                MenuDialogue.SigneSuite(true);
                int image = UnityEngine.Time.frameCount;
                await YarnTask.WaitUntil(() => !MenuDialogue.Ouverte || token.NextContentToken.IsCancellationRequested
                                               || (UnityEngine.Time.frameCount > image + 1 && ClicGauche()), CancellationToken.None);
                MenuDialogue.SigneSuite(false);
                if (!MenuDialogue.Ouverte) Arreter();
                return;
            }

            // LES AUTRES PNJ (comme avant) :
            // les choix arrivent juste après (2026-11-10, « d'abord le PNJ parle, ensuite il donne le choix au joueur ») : la réplique seule, le
            // temps de la lire (selon sa longueur), puis les choix s'ajoutent sous elle (RunOptionsAsync).
            if (tags.Contains("lastline"))
            {
                MenuDialogue.Afficher(Mains!, nom, replique, Array.Empty<string>(), null);
                float fin = UnityEngine.Time.unscaledTime + TempsDeLecture(replique);
                await YarnTask.WaitUntil(() => UnityEngine.Time.unscaledTime >= fin || !MenuDialogue.Ouverte, CancellationToken.None);
                if (!MenuDialogue.Ouverte) Arreter();
                return;
            }
            bool suivant = false;
            MenuDialogue.Afficher(Mains!, nom, replique, new[] { Continuer }, _ => suivant = true);
            await YarnTask.WaitUntil(() => suivant || !MenuDialogue.Ouverte || token.NextContentToken.IsCancellationRequested, CancellationToken.None);
            if (!MenuDialogue.Ouverte) Arreter();
        }

        // Le PNJ à qui l'on parle est-il un commerçant (posé par DialoguePnj à chaque conversation) ?
        public bool Commercant;
        const string Continuer = "…";

        // Le temps de lire une réplique avant que les choix du joueur apparaissent (ReglagesRanch, section Dialogues) : le minimum + une
        // seconde par « lettres par seconde » lettres, au plus le maximum (une phrase courte ≈ 1,5 s, une longue ≈ 3,5 s). Pas les commerçants.
        float TempsDeLecture(string texte)
        {
            var r = ReglagesRanch.Charges;
            float min = r ? r.lectureMinDialogue : 0.8f, max = r ? r.lectureMaxDialogue : 4f, vitesse = r ? r.lettresParSecondeDialogue : 25f;
            int lettres = string.IsNullOrEmpty(texte) ? 0 : texte.Length;
            return UnityEngine.Mathf.Clamp(min + lettres / UnityEngine.Mathf.Max(1f, vitesse), min, UnityEngine.Mathf.Max(min, max));
        }

        static bool ClicGauche()
        {
            var souris = UnityEngine.InputSystem.Mouse.current;
            return souris != null && souris.leftButton.wasPressedThisFrame;
        }

        public override async YarnTask<DialogueOption?> RunOptionsAsync(DialogueOption[] options, LineCancellationToken token)
        {
            if (!Mains) return null;
            // un choix qui n'a plus de sens (#visible faux : dette déjà payée…) est CACHÉ ; un choix impossible pour l'instant (sa condition
            // est fausse : pas assez d'argent) reste montré, GRISÉ (2026-11-13, Benjamin)
            var dispo = options.Where(o => PontYarn.Visible(o.Line.Metadata)).ToArray();
            if (dispo.Length == 0) { Arreter(); return null; }   // plus aucun choix qui ait un sens : la conversation s'arrête
            int choisi = -1;
            MenuDialogue.Afficher(Mains!, nom, replique, dispo.Select(o => o.Line.TextWithoutCharacterName.Text).ToArray(), i => choisi = i,
                dispo.Select(o => o.IsAvailable).ToArray());
            await YarnTask.WaitUntil(() => choisi >= 0 || !MenuDialogue.Ouverte || token.NextContentToken.IsCancellationRequested, CancellationToken.None);
            if (choisi < 0 || choisi >= dispo.Length)
            {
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
