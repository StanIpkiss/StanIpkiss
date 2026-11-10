using UnityEngine;
using Yarn.Unity;

namespace Ranch
{
    // Ce que les dialogues peuvent lire et faire (Docs/Pnj.md, « Architecture des dialogues »). Toujours pour le PNJ à qui le joueur
    // parle (PnjEnCours, posé par DialoguePnj). Yarn les trouve tout seul (attributs, à chaque compilation).
    // Les fonctions marquées ConditionDialogue / ActionDialogue (EtiquettesDialogue.cs) apparaissent dans les listes des cartes
    // Si… et Faire… de l'éditeur « Ranch > Dialogues » : en ajouter une ici suffit.
    //
    //   Fonctions (dans les conditions) :
    //     connait()                 il a déjà rencontré le joueur (souvenir « rencontre_joueur »)
    //     souvient("cle")           il se souvient de ça (pas encore oublié)
    //     fois("cle")               combien de fois (0 s'il a oublié)
    //     jours_depuis("cle")       jours de jeu depuis la dernière fois (-1 : jamais)
    //     confiance(), respect(), peur()   sa relation au joueur (-100 à 100) ; confiance_min(20)… : au moins
    //     heure()                   l'heure du jeu (0 à 24) ; heure_entre(8, 18)
    //     argent_min(50)            le joueur a au moins 50 $
    //   Commandes :
    //     <<retenir "cle" 0.5>>     il retient (importance 0 à 1 ; 1 = jamais oublié)
    //     <<oublier "cle">>
    //     <<relation confiance 5>>  (ou respect, peur) ; <<changer_confiance 5>>…
    //     <<donner_argent 20>>, <<prendre_argent 20>>
    //     <<essayage>>              ferme le dialogue et ouvre la cabine d'essayage de sa boutique (puis <<stop>>)
    public static class PontYarn
    {
        public static string PnjEnCours;
        public static Mains MainsEnCours;
        public static Transform CommerceEnCours;
        public static CataloguePiecesPnj CatalogueEnCours;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void RemettreAZero() { PnjEnCours = null; MainsEnCours = null; CommerceEnCours = null; CatalogueEnCours = null; ConnaissaitAuDebut = false; NomPnjEnCours = null; }

        // Ce que le PNJ sait du joueur, appris pour une raison (2026-11-09, demande de Benjamin : « que ce soit logique ») :
        //  - rencontre_joueur : il l'a déjà vu. Retenu TOUT SEUL au début de chaque conversation (DialoguePnj) ; « L'a déjà rencontré »
        //    regarde s'il le savait AVANT cette conversation ;
        //  - nom_joueur : il connaît son nom. Seulement si le joueur se présente (action « Il apprend le nom du joueur »), ou plus tard
        //    par les rumeurs. Jamais oublié.
        public const string Rencontre = "rencontre_joueur";
        public const string NomConnu = "nom_joueur";

        // ───── conditions (cartes Si…) ─────

        [YarnFunction("connait"), ConditionDialogue("L'a déjà rencontré")]
        public static bool Connait() => ConnaissaitAuDebut;

        [YarnFunction("connait_nom"), ConditionDialogue("Connaît le nom du joueur")]
        public static bool ConnaitNom() => MemoirePnj.Souvient(PnjEnCours, NomConnu);

        [YarnFunction("souvient"), ConditionDialogue("Se souvient de…")]
        public static bool Souvient(string souvenir) => MemoirePnj.Souvient(PnjEnCours, souvenir);

        [YarnFunction("fois_min"), ConditionDialogue("S'en souvient au moins … fois", "souvenir", "fois")]
        public static bool FoisMin(string souvenir, float fois) => MemoirePnj.Fois(PnjEnCours, souvenir) >= fois;

        [YarnFunction("confiance_min"), ConditionDialogue("Sa confiance est d'au moins…", "(-100 à 100)")]
        public static bool ConfianceMin(float valeur) => Confiance() >= valeur;

        [YarnFunction("respect_min"), ConditionDialogue("Son respect est d'au moins…", "(-100 à 100)")]
        public static bool RespectMin(float valeur) => Respect() >= valeur;

        [YarnFunction("peur_min"), ConditionDialogue("Sa peur est d'au moins…", "(-100 à 100)")]
        public static bool PeurMin(float valeur) => Peur() >= valeur;

        [YarnFunction("heure_entre"), ConditionDialogue("Il est entre … h et … h", "de", "à")]
        public static bool HeureEntre(float debut, float fin)
        {
            float h = Heure();
            return debut <= fin ? h >= debut && h < fin : h >= debut || h < fin;   // 22 h → 6 h : passe minuit
        }

        [YarnFunction("statut_min"), ConditionDialogue("Le statut social du joueur est d'au moins…", "(0 à 100)")]
        public static bool StatutMin(float valeur) => StatutSocial.ValeurDe(MainsEnCours) >= valeur;

        [YarnFunction("argent_min"), ConditionDialogue("Le joueur a au moins … $", "$")]
        public static bool ArgentMin(float montant) => Argent.Solde >= montant;

        // ───── valeurs (dans les dialogues écrits à la main) ─────

        [YarnFunction("fois")]
        public static int Fois(string cle) => MemoirePnj.Fois(PnjEnCours, cle);

        [YarnFunction("jours_depuis")]
        public static int JoursDepuis(string cle) => MemoirePnj.JoursDepuis(PnjEnCours, cle);

        [YarnFunction("confiance")]
        public static float Confiance() => MemoirePnj.Relation(PnjEnCours, MemoirePnj.Sentiment.Confiance);

        [YarnFunction("respect")]
        public static float Respect() => MemoirePnj.Relation(PnjEnCours, MemoirePnj.Sentiment.Respect);

        [YarnFunction("peur")]
        public static float Peur() => MemoirePnj.Relation(PnjEnCours, MemoirePnj.Sentiment.Peur);

        // ───── mots (@… dans le texte d'une réplique ou d'un choix) ─────

        // @NomJoueur dit par le PNJ : le nom du joueur s'il le connaît (il s'est présenté), sinon son appellation (« monsieur »).
        // Dans un choix du joueur, @NomJoueur est toujours son vrai nom (il connaît son nom !) : l'éditeur y écrit nom_joueur_vrai.
        public static bool ConnaissaitAuDebut;
        public static string NomPnjEnCours;

        [YarnFunction("nom_joueur"), MotDialogue("NomJoueur", "le nom du joueur (le PNJ dit « monsieur » tant qu'il ne le connaît pas)")]
        public static string NomJoueur() => ConnaitNom() ? IdentiteJoueur.NomDe(MainsEnCours) : IdentiteJoueur.AppellationDe(MainsEnCours);

        public const string FonctionVraiNom = "nom_joueur_vrai";

        [YarnFunction(FonctionVraiNom)]
        public static string NomJoueurVrai() => IdentiteJoueur.NomDe(MainsEnCours);

        [YarnFunction("nom_pnj"), MotDialogue("NomPnj", "le nom du PNJ à qui l'on parle")]
        public static string NomPnj() => string.IsNullOrEmpty(NomPnjEnCours) ? "" : NomPnjEnCours;

        [YarnFunction("argent_joueur"), MotDialogue("ArgentJoueur", "l'argent du joueur (un nombre)")]
        public static int ArgentJoueur() => Argent.Solde;

        [YarnFunction("heure")]
        public static float Heure()
        {
            var temps = Object.FindAnyObjectByType<Temps>();
            return temps ? temps.Heure : 12f;
        }

        // ───── actions (cartes Faire…) ─────

        [YarnCommand("retenir"), ActionDialogue("Retenir…", "souvenir", "importance (0 à 1)")]
        public static void Retenir(string souvenir, float importance = 0.5f) => MemoirePnj.Retenir(PnjEnCours, souvenir, importance);

        [YarnCommand("apprendre_nom"), ActionDialogue("Il apprend le nom du joueur")]
        public static void ApprendreNom() => MemoirePnj.Retenir(PnjEnCours, NomConnu, 1f);

        [YarnCommand("oublier"), ActionDialogue("Oublier…")]
        public static void Oublier(string souvenir) => MemoirePnj.Oublier(PnjEnCours, souvenir);

        [YarnCommand("changer_confiance"), ActionDialogue("Changer sa confiance de…", "(+ ou -)")]
        public static void ChangerConfiance(float ecart) => MemoirePnj.ChangerRelation(PnjEnCours, MemoirePnj.Sentiment.Confiance, ecart);

        [YarnCommand("changer_respect"), ActionDialogue("Changer son respect de…", "(+ ou -)")]
        public static void ChangerRespect(float ecart) => MemoirePnj.ChangerRelation(PnjEnCours, MemoirePnj.Sentiment.Respect, ecart);

        [YarnCommand("changer_peur"), ActionDialogue("Changer sa peur de…", "(+ ou -)")]
        public static void ChangerPeur(float ecart) => MemoirePnj.ChangerRelation(PnjEnCours, MemoirePnj.Sentiment.Peur, ecart);

        [YarnCommand("changer_statut"), ActionDialogue("Changer le statut social du joueur de…", "(+ ou -)")]
        public static void ChangerStatut(float ecart) => StatutSocial.Changer(MainsEnCours, ecart);

        [YarnCommand("donner_argent"), ActionDialogue("Donner … $ au joueur", "$")]
        public static void DonnerArgent(float montant) => Argent.Ajouter(Mathf.RoundToInt(montant));

        [YarnCommand("prendre_argent"), ActionDialogue("Prendre … $ au joueur", "$")]
        public static void PrendreArgent(float montant) => Argent.Depenser(Mathf.RoundToInt(montant));

        [YarnCommand("essayage"), ActionDialogue("Ouvrir la cabine d'essayage", Termine = true)]
        public static void Essayage()
        {
            MenuDialogue.FermerMaintenant();
            CabineEssayage.Ouvrir(MainsEnCours, CommerceEnCours, CatalogueEnCours);
        }

        [YarnCommand("relation")]
        public static void Relation(string quoi, float ecart)
        {
            switch (quoi)
            {
                case "confiance": ChangerConfiance(ecart); break;
                case "respect": ChangerRespect(ecart); break;
                case "peur": ChangerPeur(ecart); break;
                default: Debug.LogWarning($"Yarn : <<relation {quoi} …>> inconnu (confiance, respect ou peur)."); break;
            }
        }
    }
}
