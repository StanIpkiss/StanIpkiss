using UnityEngine;
using Yarn.Unity;

namespace Ranch
{
    // Ce que les dialogues peuvent vérifier et faire avec un PNJ qu'on peut embaucher (cartes Si… / Faire… de « Ranch > Dialogues »,
    // catégorie « L'embauche » ; 2026-11-18, Benjamin : « le joueur passe par le dialogue, avec une branche “Est-ce que ça vous
    // intéresserait de travailler pour moi ?” »). Le PNJ est celui à qui l'on parle (PontYarn.PnjObjetEnCours) ; il doit porter un Employe.
    public static class DialoguesEmploye
    {
        static Employe EnCours => PontYarn.PnjObjetEnCours ? PontYarn.PnjObjetEnCours.GetComponentInParent<Employe>() : null;

        [YarnFunction("peut_embaucher"), ConditionDialogue("On peut l'embaucher (il cherche du travail, pas embauché, pas de refus aujourd'hui)", Categorie = "L'embauche")]
        public static bool PeutEmbaucher() => EnCours && !EnCours.Recrute && !EnCours.RefuseAujourdhui && RecrutementPnj.Recrutable(EnCours)
            && (!ForetRanch.Actuelle || ForetRanch.Actuelle.LitLibre);   // (« Le ranch qui grandit » : pas de lit pour lui, pas d'embauche)

        // ───── Le salaire et la négociation (2026-11-23, Benjamin : le prix dépend du statut social du joueur ; il peut négocier ; trop
        // peu, le PNJ refuse et on ne peut plus lui demander de la journée) ─────

        [YarnFunction("salaire_demande"), MotDialogue("SalaireDemande", "le salaire par jour que ce PNJ demande au joueur (selon sa Renommée)")]
        public static string SalaireDemande() => EnCours ? $"{EnCours.SalaireDemande} $" : "";

        // Les montants proposés dans la négociation (2026-11-23, Benjamin : « affiche plutôt le prix au lieu des pourcentages »).
        [YarnFunction("salaire_moins_10"), MotDialogue("SalaireMoins10", "le salaire demandé moins 10 % (l'offre du choix « Et pour … ? »)")]
        public static string SalaireMoins10() => EnCours ? $"{EnCours.SalairePropose(0.10f)} $" : "";

        [YarnFunction("salaire_moins_25"), MotDialogue("SalaireMoins25", "le salaire demandé moins 25 % (l'offre du choix « Et pour … ? »)")]
        public static string SalaireMoins25() => EnCours ? $"{EnCours.SalairePropose(0.25f)} $" : "";

        // Ce que risque chaque offre, à poser dans le texte des choix (2026-11-23, Benjamin : « il faut plus de feedback, là on ne sait
        // pas » ; choix validé : dans le texte des choix). Ex. « Et pour @SalaireMoins10 ? (@ChanceMoins10, loyauté @PerteMoins10) »
        // → « Et pour 58 $ ? (50 %, loyauté −15) ».
        [YarnFunction("chance_moins_10"), MotDialogue("ChanceMoins10", "la chance qu'il accepte l'offre à −10 % (ex. « 50 % »)")]
        public static string ChanceMoins10() => EnCours ? $"{Mathf.RoundToInt(EnCours.ChanceDAccepter(0.10f) * 100f)} %" : "";

        [YarnFunction("chance_moins_25"), MotDialogue("ChanceMoins25", "la chance qu'il accepte l'offre à −25 % (ex. « 15 % »)")]
        public static string ChanceMoins25() => EnCours ? $"{Mathf.RoundToInt(EnCours.ChanceDAccepter(0.25f) * 100f)} %" : "";

        [YarnFunction("perte_moins_10"), MotDialogue("PerteMoins10", "la loyauté de départ qu'il perd s'il accepte −10 % (ex. « −15 »)")]
        public static string PerteMoins10() => EnCours ? $"−{EnCours.PerteDeLoyaute(0.10f):0}" : "";

        [YarnFunction("perte_moins_25"), MotDialogue("PerteMoins25", "la loyauté de départ qu'il perd s'il accepte −25 % (ex. « −30 »)")]
        public static string PerteMoins25() => EnCours ? $"−{EnCours.PerteDeLoyaute(0.25f):0}" : "";

        // ───── Le BILAN de chaque choix (2026-11-23, Benjamin : « on ne sait pas les conséquences de nos choix : il faut que le joueur
        // comprenne ce qu'il gagne et ce qu'il perd ») : un mot par choix, en couleurs — le gain en vert (ce qu'il économise chaque jour),
        // la perte en rouge (la loyauté de départ, avant → après), et la chance qu'il accepte. Ex. :
        //   « D'accord. (@BilanPrix) »                 → « D'accord. (65 $/jour · loyauté 50) »
        //   « Et pour @SalaireMoins10 ? (@BilanMoins10) » → « Et pour 58 $ ? (économie 7 $/jour · loyauté 50 → 35 · 50 % de chances) » ─────

        const string CouleurGain = "#8EE07A", CouleurPerte = "#FF7A6A";

        [YarnFunction("bilan_prix"), MotDialogue("BilanPrix", "le bilan de « D'accord » : son salaire par jour et sa loyauté de départ (son caractère et la Renommée du joueur)")]
        public static string BilanPrix()
        {
            var e = EnCours;
            return e ? $"{e.SalaireDemande} $/jour · loyauté {e.LoyauteDepart:0}" : "";
        }

        [YarnFunction("bilan_moins_10"), MotDialogue("BilanMoins10", "le bilan de l'offre à −10 % : l'argent économisé par jour (vert), la loyauté avant → après (rouge), la chance qu'il accepte")]
        public static string BilanMoins10() => Bilan(0.10f);

        [YarnFunction("bilan_moins_25"), MotDialogue("BilanMoins25", "le bilan de l'offre à −25 % : l'argent économisé par jour (vert), la loyauté avant → après (rouge), la chance qu'il accepte")]
        public static string BilanMoins25() => Bilan(0.25f);

        static string Bilan(float baisse)
        {
            var e = EnCours;
            if (!e) return "";
            // (« économie … $/jour » retirée le 2026-11-23 : « il y a trop de mots »)
            float avant = e.LoyauteDepart, apres = Mathf.Max(0f, avant - e.PerteDeLoyaute(baisse));
            int chance = Mathf.RoundToInt(e.ChanceDAccepter(baisse) * 100f);
            return $"<color={CouleurPerte}>loyauté {avant:0} → {apres:0}</color> · {chance} % de chances";
        }

        [YarnFunction("a_refuse_aujourdhui"), ConditionDialogue("Il a refusé une offre du joueur aujourd'hui", Categorie = "L'embauche")]
        public static bool ARefuseAujourdhui() => EnCours && !EnCours.Recrute && EnCours.RefuseAujourdhui;

        [YarnFunction("offre_acceptee"), ConditionDialogue("Il a accepté l'offre que le joueur vient de faire", Categorie = "L'embauche")]
        public static bool OffreAcceptee() => EnCours && EnCours.OffreAcceptee;

        // La barre de RENOMMÉE du joueur au moment de la négociation (2026-11-23, Benjamin : « affiche le statut social du joueur ;
        // « ce n'est pas le statut social ça ? » : c'est la Renommée, 0 à 100, qui fixe le prix ; nom de commande gardé, déjà dans le dialogue)
        // au moment de la négo ») : le statut qui fixe le prix (le clan du territoire du PNJ ; en terre neutre, le meilleur).
        [YarnCommand("montrer_statut_social"), ActionDialogue("Montrer la barre de Renommée du joueur (elle fixe le salaire demandé)", Categorie = "L'embauche")]
        public static void MontrerStatutSocial()
        {
            var e = EnCours;
            if (!e) return;
            BarreRenommee.MontrerPendantUnDialogue(e.RenommeeDuJoueur);
            // et la loyauté du PNJ, à côté (2026-11-24, Benjamin : « il faut l'afficher au moment de la négociation »)
            BarreLoyaute.Montrer(e, e.LoyauteDepart, e.LoyauteDepart, true);
            UnityEngine.Debug.Log($"Ranch : négociation avec {e.Nom} : Renommée du joueur {e.RenommeeDuJoueur:0} → il demande {e.SalaireDemande} $/jour.");
        }

        [YarnCommand("embaucher_au_prix"), ActionDialogue("L'embaucher au salaire qu'il demande", Categorie = "L'embauche",
            Possible = "peut_embaucher", Visible = "peut_embaucher")]
        public static void EmbaucherAuPrix()
        {
            var e = EnCours;
            if (e) e.EmbaucherAuPrixDemande();
        }

        [YarnCommand("proposer_moins_10"), ActionDialogue("Lui proposer 10 % de moins (il accepte ou refuse selon le statut du joueur)", Categorie = "L'embauche",
            Possible = "peut_embaucher", Visible = "peut_embaucher")]
        public static void ProposerMoins10()
        {
            var e = EnCours;
            if (e) e.Proposer(0.10f);
        }

        [YarnCommand("proposer_moins_25"), ActionDialogue("Lui proposer 25 % de moins (il accepte ou refuse selon le statut du joueur)", Categorie = "L'embauche",
            Possible = "peut_embaucher", Visible = "peut_embaucher")]
        public static void ProposerMoins25()
        {
            var e = EnCours;
            if (e) e.Proposer(0.25f);
        }

        [YarnFunction("est_employe"), ConditionDialogue("Il travaille pour le joueur", Categorie = "L'embauche")]
        public static bool EstEmploye() => EnCours && EnCours.Recrute;

        [YarnFunction("loyaute_min"), ConditionDialogue("Sa loyauté envers le joueur est d'au moins…", "(0 à 100)", Categorie = "L'embauche")]
        public static bool LoyauteMin(float valeur) => EnCours && EnCours.Recrute && EnCours.Loyaute >= valeur;

        [YarnFunction("peut_donner_prime"), ConditionDialogue("Le joueur peut lui donner une prime (embauché, assez d'argent)", Categorie = "L'embauche")]
        public static bool PeutDonnerPrime() => EnCours && EnCours.PeutRecevoirPrime;

        [YarnCommand("embaucher"), ActionDialogue("L'embaucher (il travaillera pour le joueur ; tout se règle ensuite au PC)", Categorie = "L'embauche",
            Possible = "peut_embaucher", Visible = "peut_embaucher")]
        public static void Embaucher()
        {
            var e = EnCours;
            if (e) e.Embaucher();
        }

        // Le joueur lui dit sur quel terrain travailler (2026-11-18, Benjamin) : ses terrains (les propriétés, ZoneRanch, une par nom)
        // s'affichent comme choix de réponse, sous la dernière réplique du PNJ ; la conversation attend le choix, puis continue.
        [YarnCommand("choisir_terrain"), ActionDialogue("Lui dire sur quel terrain travailler (le joueur choisit parmi ses terrains)", Categorie = "L'embauche",
            Visible = "est_employe")]
        public static async YarnTask ChoisirTerrain()
        {
            var e = EnCours;
            var mains = PontYarn.MainsEnCours;
            if (!e || !mains) return;
            var terrains = new System.Collections.Generic.List<ZoneRanch>();
            var noms = new System.Collections.Generic.List<string>();
            foreach (var z in ZoneRanch.Toutes)
            {
                if (!z || noms.Contains(z.Nom) || !ZoneRanch.EstAuJoueur(z)) continue;   // seulement ce qui est à lui (pas le ranch de son père)
                var vraie = ZoneRanch.Principale(z.name);
                if (vraie && vraie != z) continue;   // (les doublons d'une même propriété : une seule ligne)
                terrains.Add(z);
                noms.Add(z.Nom);
            }
            if (terrains.Count == 0)
            {
                // (ne devrait pas arriver : Ton terrain est à lui) son terrain par défaut, sans choix
                var defaut = ZoneRanch.DuJoueur();
                Debug.LogWarning($"Ranch : choix du terrain : aucun terrain du joueur trouvé ; {e.Nom} va sur « {(defaut ? defaut.Nom : "aucun")} ».", e);
                if (defaut) e.Affecter(defaut);
                return;
            }
            // (même un seul terrain s'affiche en choix : 2026-11-27, Benjamin : « on ne voit aucun terrain du joueur au moment du recrutement »)
            int choisi = -1;
            MenuDialogue.Afficher(mains, PresentateurDialogueRanch.DernierNom, PresentateurDialogueRanch.DerniereReplique, noms.ToArray(), i => choisi = i);
            await YarnTask.WaitUntil(() => choisi >= 0 || !MenuDialogue.Ouverte, System.Threading.CancellationToken.None);
            if (choisi >= 0 && choisi < terrains.Count) e.Affecter(terrains[choisi]);
        }

        // Le joueur l'emmène à son terrain en voiture (2026-11-27, Benjamin : « on peut proposer à l'employé de l'emmener au terrain »).
        [YarnFunction("peut_etre_emmene"), ConditionDialogue("Le joueur peut l'emmener à son terrain (une voiture avec une place passager tout près)", Categorie = "L'embauche")]
        public static bool PeutEtreEmmene() => EnCours && EnCours.PeutEtreEmmene;

        [YarnCommand("emmener_au_terrain"), ActionDialogue("L'emmener à son terrain en voiture (il monte côté passager, descend près du terrain)", Categorie = "L'embauche",
            Possible = "peut_etre_emmene", Visible = "est_employe")]
        public static void EmmenerAuTerrain()
        {
            var e = EnCours;
            if (e) e.SeFaireEmmener();
        }

        [YarnCommand("donner_prime"), ActionDialogue("Lui donner une prime (ReglagesRanch > Employés : montant, loyauté gagnée)", Categorie = "L'embauche",
            Possible = "peut_donner_prime", Visible = "est_employe")]
        public static void DonnerPrime()
        {
            var e = EnCours;
            if (e) e.DonnerPrime();
        }
    }
}
