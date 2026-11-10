using System;
using System.Linq;
using System.Threading;
using Yarn.Unity;

#nullable enable

namespace Ranch
{
    // Montre les dialogues Yarn dans le rectangle de dialogue du jeu (MenuDialogue : en bas, le nom, la réplique, les choix numérotés).
    //  - une réplique seule : « … » pour continuer (clic ou touche 1) ;
    //  - la réplique juste avant des choix (Yarn la marque « lastline ») : affichée tout de suite avec les choix ;
    //  - une réplique marquée #auto (ex. « Au revoir ! #auto ») : reste dureeAuto secondes, puis le dialogue continue seul ;
    //  - [E] ou Échap ferment la conversation : le dialogue s'arrête.
    // Le nom affiché vient TOUJOURS de la fiche de celui qui parle, lue au moment où il parle (2026-11-09, demande de Benjamin : on ne
    // change pas ce nom à la main, mais un personnage renommé l'est aussi dans ses dialogues) : l'éditeur écrit « #qui:<identifiant> »
    // sur chaque réplique ; « PNJ: » = le PNJ à qui l'on parle ; le nom écrit dans le .yarn ne sert que si la fiche est introuvable.
    // Le texte passe par Langue.T (MenuDialogue).
    public class PresentateurDialogueRanch : DialoguePresenterBase
    {
        public Mains? Mains;
        public string NomParDefaut = "";
        public float dureeAuto = 2f;

        const string Continuer = "…";
        // Le nom écrit par l'éditeur de dialogues pour « le PNJ à qui l'on parle » : remplacé par son vrai nom.
        public const string NomDuPnj = "PNJ";
        // L'étiquette d'une réplique qui donne la fiche de celui qui parle (« #qui:<identifiant> »).
        public const string EtiquetteQui = "qui:";
        string nom = "", replique = "";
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

            if (tags.Contains("lastline"))   // les choix arrivent juste après : on montre la réplique, sans attendre
            {
                MenuDialogue.Afficher(Mains!, nom, replique, Array.Empty<string>(), null);
                return;
            }
            if (tags.Contains("auto"))
            {
                MenuDialogue.Afficher(Mains!, nom, replique, Array.Empty<string>(), null);
                float fin = UnityEngine.Time.unscaledTime + dureeAuto;
                await YarnTask.WaitUntil(() => UnityEngine.Time.unscaledTime >= fin || !MenuDialogue.Ouverte, CancellationToken.None);
                if (!MenuDialogue.Ouverte) Arreter();
                return;
            }

            bool suivant = false;
            MenuDialogue.Afficher(Mains!, nom, replique, new[] { Continuer }, _ => suivant = true);
            await YarnTask.WaitUntil(() => suivant || !MenuDialogue.Ouverte || token.NextContentToken.IsCancellationRequested, CancellationToken.None);
            if (!MenuDialogue.Ouverte) Arreter();
        }

        public override async YarnTask<DialogueOption?> RunOptionsAsync(DialogueOption[] options, LineCancellationToken token)
        {
            if (!Mains) return null;
            var dispo = options.Where(o => o.IsAvailable).ToArray();
            int choisi = -1;
            MenuDialogue.Afficher(Mains!, nom, replique, dispo.Select(o => o.Line.TextWithoutCharacterName.Text).ToArray(), i => choisi = i);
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
