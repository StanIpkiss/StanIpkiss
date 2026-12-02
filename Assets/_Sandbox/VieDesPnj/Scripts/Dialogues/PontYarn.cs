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
        static void RemettreAZero() { PnjEnCours = null; MainsEnCours = null; CommerceEnCours = null; CatalogueEnCours = null; ConnaissaitAuDebut = false; NomPnjEnCours = null; PnjObjetEnCours = null; cartesVues.Clear(); appels.Clear(); }

        // L'objet du PNJ à qui l'on parle (pour trouver son rôle : le boucher qui achète…).
        public static Transform PnjObjetEnCours;

        static Acheteur AcheteurEnCours => PnjObjetEnCours ? PnjObjetEnCours.GetComponentInParent<Acheteur>() : null;

        // Ce que le PNJ sait du joueur, appris pour une raison (2026-11-09, demande de Benjamin : « que ce soit logique ») :
        //  - rencontre_joueur : il lui a parlé. Retenu TOUT SEUL au début de chaque conversation (DialoguePnj) ; « L'a déjà rencontré
        //    aujourd'hui » regarde s'il lui avait déjà parlé ce jour-là, AVANT cette conversation (le lendemain : non) ;
        //  - nom_joueur : il connaît son nom. Seulement si le joueur se présente (action « Il apprend le nom du joueur »), ou plus tard
        //    par les rumeurs. Jamais oublié.
        public const string Rencontre = "rencontre_joueur";
        public const string NomConnu = "nom_joueur";

        // ───── conditions (cartes Si…) ─────

        // une RENCONTRE, pas une connaissance : vrai s'il a déjà parlé avec le joueur aujourd'hui (le lendemain : non) ; ce qu'il SAIT du
        // joueur passe par ses souvenirs (Se souvient de…, Connaît le nom du joueur)
        [YarnFunction("connait"), ConditionDialogue("L'a déjà rencontré aujourd'hui", Categorie = "Le joueur")]
        public static bool Connait() => ConnaissaitAuDebut;

        [YarnFunction("connait_nom"), ConditionDialogue("Connaît le nom du joueur", Categorie = "Le joueur")]
        public static bool ConnaitNom() => MemoirePnj.Souvient(PnjEnCours, NomConnu);

        [YarnFunction("souvient"), ConditionDialogue("Se souvient de…", Categorie = "Sa mémoire")]
        public static bool Souvient(string souvenir) => MemoirePnj.Souvient(PnjEnCours, souvenir);

        [YarnFunction("fois_min"), ConditionDialogue("S'en souvient au moins … fois", "souvenir", "fois", Categorie = "Sa mémoire")]
        public static bool FoisMin(string souvenir, float fois) => MemoirePnj.Fois(PnjEnCours, souvenir) >= fois;

        [YarnFunction("confiance_min"), ConditionDialogue("Sa confiance est d'au moins…", "(-100 à 100)", Categorie = "Ses sentiments")]
        public static bool ConfianceMin(float valeur) => Confiance() >= valeur;

        [YarnFunction("respect_min"), ConditionDialogue("Son respect est d'au moins…", "(-100 à 100)", Categorie = "Ses sentiments")]
        public static bool RespectMin(float valeur) => Respect() >= valeur;

        [YarnFunction("peur_min"), ConditionDialogue("Sa peur est d'au moins…", "(-100 à 100)", Categorie = "Ses sentiments")]
        public static bool PeurMin(float valeur) => Peur() >= valeur;

        [YarnFunction("heure_entre"), ConditionDialogue("Il est entre … h et … h", "de", "à", Categorie = "Le moment")]
        public static bool HeureEntre(float debut, float fin)
        {
            float h = Heure();
            return debut <= fin ? h >= debut && h < fin : h >= debut || h < fin;   // 22 h → 6 h : passe minuit
        }

        // Le statut social est PAR CLAN depuis le 2026-11-12 (-100 détesté, 0 inconnu, +100 respecté) : « ici » = le clan du territoire où
        // est le PNJ (terre neutre : 0) ; ou un clan précis.
        static Clan ClanIci => StatutSocial.ClanIci(PnjObjetEnCours ? (Component)PnjObjetEnCours : MainsEnCours);

        [YarnFunction("statut_min"), ConditionDialogue("Le statut du joueur ici (clan du territoire) est d'au moins…", "(-100 à 100)", Categorie = "Le joueur")]
        public static bool StatutMin(float valeur) => StatutSocial.ValeurDe(MainsEnCours, ClanIci) >= valeur;

        [YarnFunction("statut_hill_min"), ConditionDialogue("Le statut du joueur chez les Hill est d'au moins…", "(-100 à 100)", Categorie = "Le joueur")]
        public static bool StatutHillMin(float valeur) => StatutSocial.ValeurDe(MainsEnCours, Clan.Hill) >= valeur;

        [YarnFunction("statut_reed_min"), ConditionDialogue("Le statut du joueur chez les Reed est d'au moins…", "(-100 à 100)", Categorie = "Le joueur")]
        public static bool StatutReedMin(float valeur) => StatutSocial.ValeurDe(MainsEnCours, Clan.Reed) >= valeur;

        [YarnFunction("statut_fox_min"), ConditionDialogue("Le statut du joueur chez les Fox est d'au moins…", "(-100 à 100)", Categorie = "Le joueur")]
        public static bool StatutFoxMin(float valeur) => StatutSocial.ValeurDe(MainsEnCours, Clan.Fox) >= valeur;

        // ───── un TÉMOIN qui vient parler au joueur (Docs/Loi.md, 2026-11-14 : réaction « confronter ») ─────
        [YarnFunction("vient_de_voir_delit"), ConditionDialogue("Il vient de voir le joueur commettre un délit", Categorie = "Les témoins")]
        public static bool VientDeVoirDelit() => MemoirePnj.Souvient(PnjEnCours, TemoinPnj.SouvenirDelit) && MemoirePnj.JoursDepuis(PnjEnCours, TemoinPnj.SouvenirDelit) == 0;

        [YarnCommand("temoin_appelle"), ActionDialogue("Il appelle pour dénoncer ce qu'il a vu", Termine = true, Categorie = "Les témoins", Visible = "vient_de_voir_delit")]
        public static void TemoinAppelle()
        {
            var temoin = TemoinPnj.De(PnjObjetEnCours);
            if (temoin) temoin.AppelerDepuisDialogue();
        }

        [YarnCommand("temoin_oublie"), ActionDialogue("Il oublie ce qu'il a vu (il ne dénoncera pas)", Categorie = "Les témoins", Visible = "vient_de_voir_delit")]
        public static void TemoinOublie()
        {
            var temoin = TemoinPnj.De(PnjObjetEnCours);
            if (temoin) temoin.Oublier();
            else MemoirePnj.Oublier(PnjEnCours, TemoinPnj.SouvenirDelit);
        }

        // la RENOMMÉE (Docs/Renommee.md, 2026-11-14) : toute la ville, pas un clan
        [YarnFunction("renommee_min"), ConditionDialogue("La renommée du joueur est d'au moins…", "(0 à 100)", Categorie = "Le joueur")]
        public static bool RenommeeMin(float valeur) => Renommee.ValeurDe(MainsEnCours) >= valeur;

        [YarnCommand("changer_renommee"), ActionDialogue("Changer la renommée du joueur de…", "(+ ou -)", Categorie = "Le joueur")]
        public static void ChangerRenommee(float ecart) => Renommee.Changer(MainsEnCours, ecart);

        // avec un enclos de vente (EnclosVente) : des bêtes déposées dedans ; sans enclos : une bête menée (ou la remorque) à portée
        [YarnFunction("bete_amenee"), ConditionDialogue("Des bêtes à vendre lui sont amenées (son enclos, au licol ou en remorque)", Categorie = "Commerce")]
        public static bool BeteAmenee() => AcheteurEnCours && MainsEnCours && AcheteurEnCours.BeteApportee(MainsEnCours);

        [YarnFunction("argent_min"), ConditionDialogue("Le joueur a au moins … $", "$", Categorie = "Le joueur")]
        public static bool ArgentMin(float montant) => Argent.Solde >= montant;

        // La dette envers les Hill (Docs/Dette.md, 2026-11-13) : pour le dialogue du banquier.
        // La carte « Selon la dette… » : une sortie par situation (la première qui s'applique, dans cet ordre).
        [YarnFunction("etat_dette"), SelonDialogue("Selon la dette…", "finie=Dette remboursée", "rachetee=Rachetée par les Fox", "retard=En retard",
            "due=Échéance de la semaine due", "payee=Échéance payée", "effacee=Effacée par les Reed")]
        public static string EtatDette() => Dette.Rachetee ? "rachetee" : Dette.EffaceeParReed ? "effacee" : Dette.Finie ? "finie" : Dette.EcheancePayee ? "payee" : Dette.EnRetard ? "retard" : "due";

        // ───── les Reed effacent la dette contre une voiture volée (Docs/VolReed.md, 2026-11-14) : dans le dialogue du CHEF des Reed ─────
        // (le contexte d'abord : le chef parle de la voiture avant tout ; 2026-11-14, Benjamin : « il me dit tu veux quoi ? alors que la
        // mission c'est de lui ramener la voiture »)
        [YarnFunction("etat_vol_reed"), SelonDialogue("Selon le vol pour les Reed…", "aucun=Rien demandé", "encours=Voiture à voler",
            "aramener=Voiture volée, pas encore ramenée", "livree=Voiture garée devant le chef", "reussi=Dette effacée (voiture prise)")]
        public static string EtatVolReed()
        {
            switch (VolReed.EtatActuel)
            {
                case VolReed.Etat.AVoler: return "encours";
                case VolReed.Etat.ARamener: return "aramener";
                case VolReed.Etat.Livree: return "livree";
                case VolReed.Etat.Reussi: return "reussi";
                default: return "aucun";
            }
        }

        [YarnFunction("voiture_livree_reed"), ConditionDialogue("La voiture volée est garée devant le chef des Reed", Categorie = "Les Reed")]
        public static bool VoitureLivreeReed() => VolReed.Livree;

        [YarnCommand("reed_prennent_voiture"), ActionDialogue("Les Reed prennent la voiture (un service du contrat)", Categorie = "Les Reed", Visible = "voiture_livree_reed")]
        public static void ReedPrennentVoiture() => VolReed.PrendreVoiture();

        // (2026-11-29 : le CONTRAT des Reed, 3 services, la dette effacée à la fin ; un seul contrat à la fois) : l'offre se montre s'il a
        // une dette envers les Hill et pas de contrat Reed en cours ; un contrat chez les Fox la GRISE (« Possible »)
        [YarnFunction("vol_reed_possible"), ConditionDialogue("Les Reed peuvent proposer leur contrat (dette envers les Hill)", Categorie = "Les Reed")]
        public static bool VolReedPossible() => ContratReed.PeutProposer;

        [YarnCommand("reed_confient_vol"), ActionDialogue("Les Reed confient leur contrat (3 services ; dette effacée à la fin)", Categorie = "Les Reed",
            Visible = "vol_reed_possible", Possible = "contrat_clan_libre")]
        public static void ReedConfientVol() => ContratReed.Accepter();

        [YarnFunction("contrat_reed_en_cours"), ConditionDialogue("Le joueur doit encore des services aux Reed", Categorie = "Les Reed")]
        public static bool ContratReedEnCours() => ContratReed.EnCours;

        [YarnCommand("annuler_contrat_reed"), ActionDialogue("Annuler le contrat des Reed (statut perdu, services perdus)", Categorie = "Les Reed", Visible = "contrat_reed_en_cours")]
        public static void AnnulerContratReed() => ContratReed.Annuler();

        // l'acheteur des armes (son dialogue de base)
        [YarnFunction("armes_reed_livrees"), ConditionDialogue("Les caisses d'armes des Reed sont livrées", Categorie = "Les Reed")]
        public static bool ArmesReedLivrees() => ContratReed.Fait(ServiceReed.Armes);

        [YarnFunction("services_reed_restants"), MotDialogue("ServicesReedRestants", "les services qu'il reste à rendre aux Reed")]
        public static int ServicesReedRestants() => ContratReed.Restants;

        // ───── les contrats des clans : un seul à la fois (2026-11-29) ─────
        [YarnFunction("contrat_clan_libre"), ConditionDialogue("Le joueur n'a aucun contrat en cours (ni Fox, ni Reed)", Categorie = "Les clans")]
        public static bool ContratClanLibre() => ContratsDesClans.Libre;

        // ───── le contrat des Fox (rachat de la dette contre des services ; Docs/ContratFox.md) ─────
        [YarnFunction("etat_contrat_fox"), SelonDialogue("Selon le contrat des Fox…", "aucun=Pas de contrat", "encours=Services en cours",
            "rempli=Contrat rempli", "rate=Contrat raté (date passée)")]
        public static string EtatContratFox()
        {
            switch (ContratFox.EtatActuel)
            {
                case ContratFox.Etat.EnCours: return "encours";
                case ContratFox.Etat.Rempli: return "rempli";
                case ContratFox.Etat.Rate: return "rate";
                default: return "aucun";
            }
        }

        // Le rendez-vous avec le patron (validé le 2026-11-13) : mal vu → non ; inconnu → seulement s'il y a une affaire (sa dette, pas
        // encore rachetée) ; apprécié → toujours. Seuils dans ReglagesRanch > Contrat des Fox.
        [YarnFunction("patron_fox_recoit"), ConditionDialogue("Le patron des Fox accepte de le recevoir", Categorie = "Les Fox")]
        public static bool PatronFoxRecoit()
        {
            var r = ReglagesRanch.Charges;
            float statut = StatutSocial.ValeurDe(MainsEnCours, Clan.Fox);
            if (statut >= (r ? r.statutRendezVousToujours : 20f)) return true;
            if (statut < (r ? r.statutRendezVousRefuse : -20f)) return false;
            return ContratFox.PeutRacheter || ContratFox.ArgentARemettre;   // une affaire : sa dette, ou l'argent des habitants à remettre
        }

        // La secrétaire (le PNJ à qui l'on parle) emmène le joueur au bureau du patron le plus proche ; il la suit ; une fois entré, elle
        // retourne à son poste et le patron parle (BureauPatron).
        [YarnCommand("accompagner_patron_fox"), ActionDialogue("Accompagner le joueur chez le patron des Fox", Termine = true, Categorie = "Les Fox")]
        public static void AccompagnerPatronFox()
        {
            if (!MainsEnCours || !PnjObjetEnCours) return;
            var pnj = PnjObjetEnCours.GetComponentInParent<VendeurMenu>() ? PnjObjetEnCours.GetComponentInParent<VendeurMenu>().transform : PnjObjetEnCours;
            var bureau = BureauPatron.PlusProche(pnj.position, Clan.Fox);
            if (bureau) bureau.Accompagner(pnj, MainsEnCours);
            else Debug.LogWarning("Ranch : pas de bureau du patron des Fox dans la scène (poser le prefab InterieurAgenceFox).");
        }

        // (2026-11-29 : l'offre se montre sans contrat Fox en cours, avec une dette envers les Hill ; un contrat chez les Reed la GRISE)
        [YarnFunction("rachat_possible")]
        public static bool RachatPossible() => ContratFox.PeutProposer;

        [YarnFunction("contrat_fox_en_cours"), ConditionDialogue("Le joueur doit encore des services aux Fox", Categorie = "Les Fox")]
        public static bool ContratFoxEnCours() => ContratFox.EnCours;

        // (2026-11-29 : le CONTRAT commun : accepté ici, la dette rachetée à la fin, quand tous les services sont faits)
        [YarnCommand("fox_rachetent_dette"), ActionDialogue("Les Fox acceptent le contrat (dette rachetée à la fin des services)", Categorie = "Les Fox",
            Visible = "rachat_possible", Possible = "contrat_clan_libre")]
        public static void FoxRachetentDette() => ContratFox.Racheter();

        [YarnCommand("annuler_contrat_fox"), ActionDialogue("Annuler le contrat des Fox (statut perdu, services perdus)", Categorie = "Les Fox", Visible = "contrat_fox_en_cours")]
        public static void AnnulerContratFox() => ContratFox.Annuler();

        // La secrétaire donne les services (2026-11-13, Benjamin) : chacun devient un objectif avec son nom. Le choix disparaît une fois
        // donnés (ou sans contrat).
        [YarnFunction("services_fox_a_donner")]
        public static bool ServicesFoxADonner() => ContratFox.PeutDonner;

        [YarnFunction("services_fox_donnes"), ConditionDialogue("La secrétaire a déjà donné les services des Fox", Categorie = "Les Fox")]
        public static bool ServicesFoxDonnes() => ContratFox.Donnes;

        [YarnCommand("donner_services_fox"), ActionDialogue("Donner les services des Fox au joueur", Categorie = "Les Fox", Visible = "services_fox_a_donner")]
        public static void DonnerServicesFox() => ContratFox.DonnerServices();

        [YarnFunction("service_fox_a_faire")]
        public static bool ServiceFoxAFaire() => ContratFox.EnCours && ContratFox.Donnes;

        // (le premier service pas encore fait ; les livraisons compteront le leur toutes seules quand elles existeront)
        [YarnCommand("service_fox_reussi"), ActionDialogue("Service des Fox : réussi", Categorie = "Les Fox", Visible = "service_fox_a_faire")]
        public static void ServiceFoxReussi() => ContratFox.ServiceReussi();

        // ───── Faire payer un habitant (DebiteurFox ; 2026-11-13, Benjamin : « il récupère la somme et doit l'emmener au patron ; il ne
        // peut pas garder les sous ») : dans le dialogue de l'HABITANT, puis la remise dans celui du PATRON ─────

        static DebiteurFox DebiteurEnCours => DebiteurFox.De(PnjObjetEnCours);

        [YarnFunction("doit_aux_fox"), ConditionDialogue("Il doit de l'argent aux Fox (pas encore payé)", Categorie = "Les Fox")]
        public static bool DoitAuxFox() { var d = DebiteurEnCours; return d && d.Doit; }

        [YarnFunction("a_paye_fox"), ConditionDialogue("Il a déjà payé les Fox", Categorie = "Les Fox")]
        public static bool APayeFox() { var d = DebiteurEnCours; return d && d.APaye; }

        // le choix qui fait payer n'a un sens que s'il doit encore ET qu'il reste un habitant à faire payer dans le contrat
        [YarnFunction("habitant_peut_payer_fox")]
        public static bool HabitantPeutPayerFox() => DoitAuxFox() && ContratFox.PeutEncaisser;

        [YarnCommand("habitant_paie_fox"), ActionDialogue("Il paie ce qu'il doit aux Fox (le joueur porte l'argent au patron)", Categorie = "Les Fox", Visible = "habitant_peut_payer_fox")]
        public static void HabitantPaieFox() => ContratFox.Encaisser(DebiteurEnCours);

        [YarnFunction("somme_due_fox"), MotDialogue("SommeDueFox", "ce que ce PNJ doit aux Fox ($)")]
        public static string SommeDueFox() => DebiteurEnCours ? Dette.Montant(DebiteurEnCours.Somme) : Dette.Montant(0);

        // ───── Livrer des œufs à un habitant (ClientOeufsFox ; 2026-11-28, Benjamin : on donne les ŒUFS, pas le panier) : dans le dialogue
        // de l'HABITANT ; le service compte tout de suite ─────

        static ClientOeufsFox ClientOeufsEnCours => ClientOeufsFox.De(PnjObjetEnCours);

        [YarnFunction("attend_oeufs_fox"), ConditionDialogue("Il attend des œufs des Fox (pas encore livrés)", Categorie = "Les Fox")]
        public static bool AttendOeufsFox() { var c = ClientOeufsEnCours; return c && c.Attend; }

        [YarnFunction("a_recu_oeufs_fox"), ConditionDialogue("Il a déjà reçu ses œufs des Fox", Categorie = "Les Fox")]
        public static bool ARecuOeufsFox() { var c = ClientOeufsEnCours; return c && c.ALivraison; }

        [YarnFunction("joueur_a_oeufs_fox"), ConditionDialogue("Le joueur a assez d'œufs dans ses paniers pour la livraison des Fox", Categorie = "Les Fox")]
        public static bool JoueurAOeufsFox() => ContratFox.OeufsDuJoueur(MainsEnCours) >= ContratFox.OeufsDemandes;

        // le choix n'a un sens que s'il attend encore ET qu'il reste une livraison dans le contrat
        [YarnFunction("oeufs_fox_a_livrer")]
        public static bool OeufsFoxALivrer() => AttendOeufsFox() && ContratFox.PeutLivrer;

        [YarnCommand("livrer_oeufs_fox"), ActionDialogue("Il prend les œufs des Fox (sortis des paniers du joueur ; service réussi)", Categorie = "Les Fox",
            Visible = "oeufs_fox_a_livrer", Possible = "joueur_a_oeufs_fox")]
        public static void LivrerOeufsFox() => ContratFox.Livrer(ClientOeufsEnCours, MainsEnCours);

        [YarnFunction("oeufs_fox_demandes"), MotDialogue("OeufsFox", "combien d'œufs la livraison des Fox demande")]
        public static int OeufsFoxDemandes() => ContratFox.OeufsDemandes;

        // ───── Le déménagement d'un locataire des Fox (DemenagementFox, 2026-11-28) ─────
        [YarnFunction("demenagement_fini"), ConditionDialogue("Le déménagement du locataire est fait (tout est dans la maison)", Categorie = "Les Fox")]
        public static bool DemenagementFini() => DemenagementFox.Finie;

        [YarnFunction("demenagement_restants"), MotDialogue("AffairesRestantes", "les affaires du locataire pas encore dans la maison")]
        public static int DemenagementRestants() => DemenagementFox.Actuel ? DemenagementFox.Actuel.Total - DemenagementFox.Actuel.Dedans : 0;

        [YarnFunction("argent_fox_a_remettre"), ConditionDialogue("Le joueur rapporte l'argent des habitants aux Fox", Categorie = "Les Fox")]
        public static bool ArgentFoxARemettre() => ContratFox.EnCours && ContratFox.ArgentARemettre;

        [YarnCommand("remettre_argent_fox"), ActionDialogue("Le joueur remet l'argent des habitants au patron (services réussis)", Categorie = "Les Fox", Visible = "argent_fox_a_remettre")]
        public static void RemettreArgentFox() => ContratFox.RemettreArgent();

        [YarnFunction("argent_fox_porte"), MotDialogue("ArgentFox", "l'argent des habitants que le joueur porte pour les Fox ($)")]
        public static string ArgentFoxPorte() => Dette.Montant(ContratFox.ArgentPorte);

        [YarnFunction("services_fox_restants"), MotDialogue("ServicesRestants", "les services qu'il reste à rendre aux Fox")]
        public static int ServicesFoxRestants() => ContratFox.ServicesRestants;

        [YarnFunction("services_fox_faits"), MotDialogue("ServicesFaits", "les services déjà rendus aux Fox")]
        public static int ServicesFoxFaits() => ContratFox.ServicesFaits;

        [YarnFunction("services_fox_dus"), MotDialogue("ServicesDus", "le nombre de services dus aux Fox")]
        public static int ServicesFoxDus() => ContratFox.ServicesDus;

        [YarnFunction("jour_limite_fox"), MotDialogue("JourLimiteFox", "le dernier jour pour faire les services des Fox")]
        public static int JourLimiteFox() => ContratFox.JourLimite;

        // Ce qui donne un sens aux paiements (Visible des actions) : faux = le choix qui y mène est caché.
        [YarnFunction("dette_a_payer")]
        public static bool DetteAPayer() => Dette.Existe && !Dette.Finie;

        [YarnFunction("echeance_a_payer")]
        public static bool EcheanceAPayer() => Dette.ResteCetteSemaine > 0;

        [YarnFunction("dette_finie"), ConditionDialogue("La dette des Hill est remboursée", Categorie = "La dette")]
        public static bool DetteFinie() => Dette.Finie;

        [YarnFunction("echeance_payee"), ConditionDialogue("L'échéance de la semaine est payée", Categorie = "La dette")]
        public static bool EcheancePayee() => Dette.EcheancePayee;

        [YarnFunction("peut_payer_echeance"), ConditionDialogue("Le joueur a de quoi payer l'échéance", Categorie = "La dette")]
        public static bool PeutPayerEcheance() => Dette.ResteCetteSemaine > 0 && Argent.Solde >= Dette.ResteCetteSemaine;

        [YarnFunction("peut_rembourser"), ConditionDialogue("Le joueur a de quoi rembourser … $ de la dette", "$", Categorie = "La dette")]
        public static bool PeutRembourser(float montant) => Dette.Restant > 0 && Argent.Solde >= Mathf.Min(Mathf.RoundToInt(montant), Dette.Restant);

        [YarnFunction("peut_tout_rembourser"), ConditionDialogue("Le joueur a de quoi rembourser toute la dette", Categorie = "La dette")]
        public static bool PeutToutRembourser() => Dette.Restant > 0 && Argent.Solde >= Dette.Restant;

        [YarnFunction("echeance_manquee"), ConditionDialogue("Le joueur a déjà manqué une échéance", Categorie = "La dette")]
        public static bool EcheanceManquee() => Dette.Retards > 0;

        [YarnFunction("dette_restante"), MotDialogue("DetteRestante", "ce qui reste de la dette des Hill ($)")]
        public static string DetteRestante() => Dette.Montant(Dette.Restant);

        [YarnFunction("echeance_semaine"), MotDialogue("Echeance", "ce qui reste à payer cette semaine à la banque ($)")]
        public static string EcheanceSemaine() => Dette.Montant(Dette.ResteCetteSemaine);

        [YarnFunction("jour_limite"), MotDialogue("JourLimite", "le dernier jour pour payer l'échéance de la semaine")]
        public static int JourLimite() => Dette.JourLimite;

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

        [YarnCommand("retenir"), ActionDialogue("Retenir…", "souvenir", "importance (0 à 1)", Categorie = "Sa mémoire")]
        public static void Retenir(string souvenir, float importance = 0.5f) => MemoirePnj.Retenir(PnjEnCours, souvenir, importance);

        [YarnCommand("apprendre_nom"), ActionDialogue("Il apprend le nom du joueur", Categorie = "Sa mémoire")]
        public static void ApprendreNom() => MemoirePnj.Retenir(PnjEnCours, NomConnu, 1f);

        [YarnCommand("oublier"), ActionDialogue("Oublier…", Categorie = "Sa mémoire")]
        public static void Oublier(string souvenir) => MemoirePnj.Oublier(PnjEnCours, souvenir);

        [YarnCommand("changer_confiance"), ActionDialogue("Changer sa confiance de…", "(+ ou -)", Categorie = "Ses sentiments")]
        public static void ChangerConfiance(float ecart) => MemoirePnj.ChangerRelation(PnjEnCours, MemoirePnj.Sentiment.Confiance, ecart);

        [YarnCommand("changer_respect"), ActionDialogue("Changer son respect de…", "(+ ou -)", Categorie = "Ses sentiments")]
        public static void ChangerRespect(float ecart) => MemoirePnj.ChangerRelation(PnjEnCours, MemoirePnj.Sentiment.Respect, ecart);

        [YarnCommand("changer_peur"), ActionDialogue("Changer sa peur de…", "(+ ou -)", Categorie = "Ses sentiments")]
        public static void ChangerPeur(float ecart) => MemoirePnj.ChangerRelation(PnjEnCours, MemoirePnj.Sentiment.Peur, ecart);

        [YarnCommand("changer_statut"), ActionDialogue("Changer le statut du joueur ici (clan du territoire) de…", "(+ ou -)", Categorie = "Le joueur")]
        public static void ChangerStatut(float ecart) => StatutSocial.Changer(MainsEnCours, ClanIci, ecart);

        [YarnCommand("changer_statut_hill"), ActionDialogue("Changer le statut du joueur chez les Hill de…", "(+ ou -)", Categorie = "Le joueur")]
        public static void ChangerStatutHill(float ecart) => StatutSocial.Changer(MainsEnCours, Clan.Hill, ecart);

        [YarnCommand("changer_statut_reed"), ActionDialogue("Changer le statut du joueur chez les Reed de…", "(+ ou -)", Categorie = "Le joueur")]
        public static void ChangerStatutReed(float ecart) => StatutSocial.Changer(MainsEnCours, Clan.Reed, ecart);

        [YarnCommand("changer_statut_fox"), ActionDialogue("Changer le statut du joueur chez les Fox de…", "(+ ou -)", Categorie = "Le joueur")]
        public static void ChangerStatutFox(float ecart) => StatutSocial.Changer(MainsEnCours, Clan.Fox, ecart);

        [YarnCommand("donner_argent"), ActionDialogue("Donner … $ au joueur", "$", Categorie = "Le joueur")]
        public static void DonnerArgent(float montant) => Argent.Ajouter(Mathf.RoundToInt(montant));

        [YarnCommand("prendre_argent"), ActionDialogue("Prendre … $ au joueur", "$", Categorie = "Le joueur", Possible = "argent_min")]
        public static void PrendreArgent(float montant) => Argent.Depenser(Mathf.RoundToInt(montant));

        // Le commerçant est un habitant (2026-11-17) : on peut lui parler partout, mais l'essayage n'est possible que s'il tient sa
        // boutique (à son comptoir, pendant ses heures) ; sinon le choix est grisé (règle « choix impossibles grisés »).
        [YarnFunction("commercant_en_service"), ConditionDialogue("Il tient sa boutique (au comptoir, pendant ses heures)", Categorie = "Commerce")]
        public static bool CommercantEnService()
        {
            var routine = PnjObjetEnCours ? PnjObjetEnCours.GetComponentInParent<RoutineCommercant>() : null;
            return routine && routine.EnService && CommerceEnCours;
        }

        [YarnCommand("essayage"), ActionDialogue("Ouvrir la cabine d'essayage", Termine = true, Categorie = "Commerce", Possible = "commercant_en_service")]
        public static void Essayage()
        {
            if (!CommercantEnService()) return;   // garde-fou : un vieux dialogue exporté sans la condition ne l'ouvre pas à distance
            MenuDialogue.FermerMaintenant();
            CabineEssayage.Ouvrir(MainsEnCours, CommerceEnCours, CatalogueEnCours);
        }

        // Le menu de vente de ce PNJ (le boucher : son menu à lui) ; rien s'il n'achète pas ou si aucune bête n'est amenée.
        // plus dans la liste de l'éditeur (2026-11-11 : « Ouvrir sa boutique » fait les deux ; les cartes « vente » y sont converties) ;
        // gardée pour les .yarn pas encore réécrits
        [YarnCommand("vente")]
        public static void Vente()
        {
            MenuDialogue.FermerMaintenant();
            var acheteur = AcheteurEnCours;
            if (acheteur && MainsEnCours) acheteur.OuvrirVente(MainsEnCours);
        }

        // La boutique de ce PNJ (un marchand : VendeurMenu, 2026-11-11 ; son menu dans l'interface des commerces) ; rien s'il ne vend rien.
        // « Ouvrir sa boutique » (2026-11-11, Benjamin : « au lieu de mettre ouvrir son menu boucher etc., juste ouvrir sa boutique ») :
        // la boutique du PNJ, quel qu'il soit : un marchand (VendeurMenu) → ce qu'il vend ; un acheteur de bêtes (boucher, abattoir) →
        // son menu de vente (rien sans bête amenée).
        // ───── Acheter un commerce (CommerceAVendre, 2026-11-29 : prototype « Acheter un commerce ») : dans le dialogue de l'AGENT DES FOX
        // qui le vend, devant le commerce ─────
        static CommerceAVendre CommerceEnVente => PnjObjetEnCours ? CommerceAVendre.DeAgent(PnjObjetEnCours) : null;

        [YarnFunction("commerce_a_vendre"), ConditionDialogue("Son commerce est encore à vendre", Categorie = "Commerce")]
        public static bool CommerceAVendreEncore() => CommerceEnVente && !CommerceEnVente.Achete && !CommerceEnVente.AchatEnCours;

        [YarnFunction("peut_acheter_commerce"), ConditionDialogue("Le joueur a de quoi acheter son commerce", Categorie = "Commerce")]
        public static bool PeutAcheterCommerce() => CommerceEnVente && MainsEnCours && CommerceEnVente.PeutAcheter(MainsEnCours);

        [YarnCommand("acheter_commerce"), ActionDialogue("Le joueur achète son commerce (signature, puis son nom sur la façade)", Termine = true, Categorie = "Commerce",
            Visible = "commerce_a_vendre", Possible = "peut_acheter_commerce")]
        public static void AcheterCommerce()
        {
            MenuDialogue.FermerMaintenant();
            var commerce = CommerceEnVente;
            if (!commerce || !MainsEnCours) return;
            // (2026-12-01, Benjamin : « quand on s'adresse à l'agent des Fox, il y a direct le menu où on choisit ce qu'on veut faire de notre
            // local ; un seul prix ») : un local vide → le choix « Que devient ce local ? », chaque choix à son prix, puis la signature
            if (commerce.localVide) ChoixAmenagement.Ouvrir(MainsEnCours, commerce);
            else commerce.LancerAchat(MainsEnCours);
        }

        // (2026-12-01, Benjamin : « change le dialogue et propose une option pour voir les marchés ») : l'agent d'un local vide montre ce
        // qu'il peut devenir, chacun à son prix (on l'achète de là) ; toujours possible (les prix trop chers sont grisés dans le choix)
        [YarnCommand("voir_commerces_possibles"), ActionDialogue("Voir ce que le local vide peut devenir, chacun à son prix (et l'acheter)", Termine = true, Categorie = "Commerce",
            Visible = "commerce_a_vendre")]
        public static void VoirCommercesPossibles()
        {
            MenuDialogue.FermerMaintenant();
            var commerce = CommerceEnVente;
            if (commerce && MainsEnCours) ChoixAmenagement.Ouvrir(MainsEnCours, commerce);
        }

        // (2026-11-29, Benjamin : « c'est l'agent des Fox qui demande, pas une boîte ») : le local vide acheté, l'agent demande ce qu'il devient
        [YarnFunction("local_a_amenager"), ConditionDialogue("Son local vide est acheté, pas encore aménagé", Categorie = "Commerce")]
        public static bool LocalAAmenager() => CommerceEnVente && CommerceEnVente.AAmenager;

        [YarnCommand("choisir_amenagement"), ActionDialogue("Ouvrir le choix « Que devient ce local ? »", Termine = true, Categorie = "Commerce", Visible = "local_a_amenager")]
        public static void ChoisirAmenagement()
        {
            MenuDialogue.FermerMaintenant();
            var commerce = CommerceEnVente;
            if (commerce && MainsEnCours && commerce.AAmenager) ChoixAmenagement.Ouvrir(MainsEnCours, commerce);
        }

        // ───── Le RACKET d'une boutique (RacketClan, 2026-11-29) : dans le dialogue du chef des hommes du clan ─────
        static RacketClan RacketEnCours => RacketClan.De(PnjObjetEnCours);

        [YarnFunction("racket_demande"), ConditionDialogue("Il vient réclamer sa part au joueur (racket)", Categorie = "Le racket")]
        public static bool RacketDemande() => RacketEnCours && RacketEnCours.Demande;

        [YarnFunction("racket_peut_payer"), ConditionDialogue("Le joueur a de quoi payer la part du racket", Categorie = "Le racket")]
        public static bool RacketPeutPayer() => RacketEnCours && RacketEnCours.PeutPayer;

        [YarnCommand("racket_payer"), ActionDialogue("Le joueur paie sa part (racket)", Categorie = "Le racket", Visible = "racket_demande", Possible = "racket_peut_payer")]
        public static void RacketPayer() => RacketEnCours?.Payer();

        [YarnCommand("racket_refuser"), ActionDialogue("Le joueur refuse sèchement (la bagarre)", Categorie = "Le racket", Visible = "racket_demande")]
        public static void RacketRefuser() => RacketEnCours?.Refuser();

        [YarnCommand("racket_tenir_tete"), ActionDialogue("Le joueur leur tient tête (connu ou employé armé : ils reculent ; sinon ça explose)", Categorie = "Le racket", Visible = "racket_demande")]
        public static void RacketTenirTete() => RacketEnCours?.TenirTete();

        [YarnFunction("racket_recule"), ConditionDialogue("Il recule devant le joueur (« on reviendra »)", Categorie = "Le racket")]
        public static bool RacketRecule() => RacketEnCours && RacketEnCours.ARepliquer == RacketClan.Replique.Recule;

        [YarnFunction("racket_enerve"), ConditionDialogue("Le joueur l'a refusé ou défié : ça va exploser", Categorie = "Le racket")]
        public static bool RacketEnerve() => RacketEnCours && RacketEnCours.ARepliquer == RacketClan.Replique.Enerve;

        [YarnFunction("racket_recule_arme"), ConditionDialogue("Il recule devant l'employé armé", Categorie = "Le racket")]
        public static bool RacketReculeArme() => RacketEnCours && RacketEnCours.ARepliquer == RacketClan.Replique.ReculeArme;

        // (les fonctions du « racket des Fox » sont retirées le 2026-11-29 : les Fox ne rackettent pas les boutiques)

        [YarnFunction("part_racket"), MotDialogue("PartRacket", "la part réclamée par semaine ($)")]
        public static string PartRacket() => RacketEnCours ? Dette.Montant(RacketEnCours.partParSemaine) : "?";

        // (2026-11-29) le COMMERÇANT d'un commerce racheté : il travaille pour le joueur
        [YarnFunction("commerce_au_joueur"), ConditionDialogue("Son commerce est au joueur (il travaille pour lui)", Categorie = "Commerce")]
        public static bool CommerceAuJoueur() => CommerceEnVente && CommerceEnVente.Achete;

        [YarnFunction("salaire_commercant"), MotDialogue("SalaireCommercant", "le salaire par semaine du commerçant de ce commerce ($)")]
        public static string SalaireCommercant()
        {
            var e = CommerceEnVente ? CommerceEnVente.EmployeDe(PnjObjetEnCours) : null;
            return e != null ? Dette.Montant(e.salaire) : CommerceEnVente ? Dette.Montant(CommerceEnVente.salaireParSemaine) : "?";
        }

        [YarnFunction("prix_commerce"), MotDialogue("PrixCommerce", "le prix de son commerce pour le joueur ($, selon son respect chez les Fox)")]
        public static string PrixCommerce() => CommerceEnVente && MainsEnCours ? Dette.Montant(CommerceEnVente.Prix(MainsEnCours)) : "?";

        [YarnFunction("nom_commerce"), MotDialogue("NomCommerce", "le nom de son commerce")]
        // (2026-12-02, Benjamin : « pas des noms comme Barber ») : un local vide se dit « local à louer », jamais l'ancienne enseigne
        public static string NomCommerce() => !CommerceEnVente ? "?"
            : CommerceEnVente.localVide ? Langue.T(CommerceEnVente.NomAffiche).ToLowerInvariant() : Langue.T(CommerceEnVente.nomCommerce);

        [YarnFunction("recette_commerce"), MotDialogue("RecetteCommerce", "ce que son commerce rapporte par semaine ($)")]
        public static string RecetteCommerce() => CommerceEnVente ? Dette.Montant(CommerceEnVente.recetteParSemaine) : "?";

        [YarnCommand("boutique"), ActionDialogue("Ouvrir sa boutique", Termine = true, Categorie = "Commerce")]
        public static void Boutique()
        {
            MenuDialogue.FermerMaintenant();
            if (!PnjObjetEnCours || !MainsEnCours) return;
            var vendeur = PnjObjetEnCours.GetComponentInParent<VendeurMenu>();
            if (vendeur) { vendeur.OuvrirMenu(MainsEnCours); return; }
            var acheteur = PnjObjetEnCours.GetComponentInParent<Acheteur>();
            if (acheteur) acheteur.OuvrirVente(MainsEnCours);
        }

        // Ramener un véhicule perdu (2026-11-14, Benjamin : « une option où le joueur peut ramener son véhicule au magasin, s'il l'a perdu ;
        // dans le dialogue du vendeur ; le joueur précise quelle voiture ») : la fenêtre « Quel véhicule ramener ? » (MenuRappelVehicule) ;
        // il revient sur la place de retrait de la boutique de ce PNJ (sinon près du PNJ). Grisé s'il n'a aucun véhicule.
        [YarnCommand("ramener_vehicule"), ActionDialogue("Ramener un de ses véhicules au magasin (il choisit lequel)", Termine = true, Categorie = "Commerce",
            Possible = "a_un_vehicule")]
        public static void RamenerVehicule()
        {
            MenuDialogue.FermerMaintenant();
            if (!MainsEnCours) return;
            var boutique = PnjObjetEnCours ? PnjObjetEnCours.GetComponentInParent<Boutique>() : null;
            var place = boutique && boutique.PlaceRetrait ? boutique.PlaceRetrait : PnjObjetEnCours;
            MenuRappelVehicule.Ouvrir(MainsEnCours, place);
        }

        [YarnFunction("a_un_vehicule"), ConditionDialogue("Le joueur a au moins un véhicule (acheté, ou son pick-up)", Categorie = "Commerce")]
        public static bool AUnVehicule() => !VehiculesDuJoueur.Aucun;

        // La carte de l'agence des Fox (2026-11-12, Benjamin : « un personnage pour avoir un dialogue et ouvrir la carte ») : l'agence du PNJ
        // s'il en porte une (MenuAgenceFox sur lui ou ses parents), sinon la plus proche de lui dans la scène (l'accueil de l'agence). Rien à
        // régler sur le personnage.
        [YarnCommand("carte_agence"), ActionDialogue("Ouvrir la carte de l'agence des Fox (terrains à vendre)", Termine = true, Categorie = "Commerce")]
        public static void CarteAgence()
        {
            MenuDialogue.FermerMaintenant();
            if (!MainsEnCours) return;
            var agence = PnjObjetEnCours ? PnjObjetEnCours.GetComponentInParent<MenuAgenceFox>() : null;
            if (agence) agence.Ouvrir(MainsEnCours);
            else MenuAgenceFox.OuvrirLaPlusProche(PnjObjetEnCours ? PnjObjetEnCours.position : MainsEnCours.transform.position, MainsEnCours);
        }

        // Les paiements à la banque : rien n'est pris s'il n'a pas assez (vérifier avant avec « Le joueur a de quoi payer l'échéance »).
        // Possible = … : le choix qui mène à l'action est grisé quand le joueur ne peut pas la faire.
        // Visible = … : le choix est caché quand l'action n'a plus de sens (dette payée, échéance de la semaine déjà payée).
        [YarnCommand("payer_echeance"), ActionDialogue("Payer l'échéance de la dette", Categorie = "La dette", Possible = "peut_payer_echeance", Visible = "echeance_a_payer")]
        public static void PayerEcheance() => Dette.PayerEcheance();

        [YarnCommand("rembourser_dette"), ActionDialogue("Rembourser … $ de la dette", "$", Categorie = "La dette", Possible = "peut_rembourser", Visible = "dette_a_payer")]
        public static void RembourserDette(float montant) => Dette.Payer(Mathf.RoundToInt(montant));

        [YarnCommand("tout_rembourser"), ActionDialogue("Rembourser toute la dette", Categorie = "La dette", Possible = "peut_tout_rembourser", Visible = "dette_a_payer")]
        public static void ToutRembourser() => Dette.ToutRembourser();

        // ───── choix cachés (#visible:f,g, écrit par l'export d'après ActionDialogue.Visible) ─────
        // Vrai si toutes les fonctions nommées (des [YarnFunction] de cette classe, sans paramètre, qui rendent vrai/faux) sont vraies.
        static System.Collections.Generic.Dictionary<string, System.Reflection.MethodInfo> fonctionsSansParametre;

        public static bool Visible(string[] etiquettes)
        {
            if (etiquettes == null) return true;
            foreach (var t in etiquettes)
            {
                if (!t.StartsWith(PresentateurDialogueRanch.EtiquetteVisible)) continue;
                foreach (var nom in t.Substring(PresentateurDialogueRanch.EtiquetteVisible.Length).Split(','))
                    if (!Vrai(nom.Trim())) return false;
            }
            return true;
        }

        static bool Vrai(string nom)
        {
            // « f=v » : la situation f (une fonction Selon… sans paramètre) vaut v (le choix d'une étape de mission dans le menu)
            int egal = nom.IndexOf('=');
            if (egal > 0)
            {
                var m = System.Linq.Enumerable.FirstOrDefault(typeof(PontYarn).GetMethods(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static),
                    x => x.ReturnType == typeof(string) && x.GetParameters().Length == 0 &&
                                         ((YarnFunctionAttribute)System.Attribute.GetCustomAttribute(x, typeof(YarnFunctionAttribute)))?.Name == nom.Substring(0, egal));
                return m != null && (string)m.Invoke(null, null) == nom.Substring(egal + 1);
            }
            if (fonctionsSansParametre == null)
            {
                fonctionsSansParametre = new System.Collections.Generic.Dictionary<string, System.Reflection.MethodInfo>();
                // PontYarn, et les autres classes du jeu qui donnent des fonctions aux dialogues (DialoguesEmploye… ; 2026-11-23 : « peut_embaucher »
                // n'était pas trouvée, le choix restait montré)
                foreach (var type in typeof(PontYarn).Assembly.GetTypes())
                {
                    if (!type.IsAbstract || !type.IsSealed) { if (type != typeof(PontYarn)) continue; }   // les classes statiques (et PontYarn)
                    foreach (var m in type.GetMethods(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static))
                    {
                        var a = (YarnFunctionAttribute)System.Attribute.GetCustomAttribute(m, typeof(YarnFunctionAttribute));
                        if (a != null && m.ReturnType == typeof(bool) && m.GetParameters().Length == 0) fonctionsSansParametre.TryAdd(a.Name ?? m.Name, m);
                    }
                }
            }
            if (!fonctionsSansParametre.TryGetValue(nom, out var methode))
            {
                Debug.LogWarning($"Dialogues : « {nom} » (#visible) n'est pas une fonction de dialogue sans paramètre : le choix reste montré.");
                return true;
            }
            return (bool)methode.Invoke(null, null);
        }

        // ───── la carte « Retour » (2026-11-13, Benjamin : « un bouton retour qui revient à la carte précédente ») ─────
        // Chaque réplique à choix se retient en s'affichant (ExportYarn) ; Retour enlève celle d'où l'on vient et saute à celle d'avant.
        // Pas dans les listes de l'éditeur (écrites par l'export seulement).
        public const string RetenirCarte = "retenir_carte", OublierCartes = "oublier_cartes", CartePrecedente = "carte_precedente";
        static readonly System.Collections.Generic.List<string> cartesVues = new System.Collections.Generic.List<string>();

        [YarnCommand(RetenirCarte)]
        public static void Retenir_Carte(string noeud)
        {
            if (cartesVues.Count == 0 || cartesVues[cartesVues.Count - 1] != noeud) cartesVues.Add(noeud);
        }

        [YarnCommand(OublierCartes)]
        public static void Oublier_Cartes() { cartesVues.Clear(); appels.Clear(); }

        // ───── les sous-dialogues (2026-11-13, Benjamin : « une autre fenêtre visuelle ») ─────
        // La carte qui ouvre un sous-dialogue : <<entrer_sous_dialogue>>, puis <<lier_sortie "nom" "nœud">> pour chacun de ses fils, puis
        // saut à l'Entrée. Une carte Sortie : <<jump {sortie_vers("nom", "fin")}>> : on ressort par le fil de ce nom. Imbricables (une pile).
        public const string EntrerSousDialogue = "entrer_sous_dialogue", LierSortie = "lier_sortie", SortieVers = "sortie_vers";
        static readonly System.Collections.Generic.List<System.Collections.Generic.Dictionary<string, string>> appels =
            new System.Collections.Generic.List<System.Collections.Generic.Dictionary<string, string>>();

        [YarnCommand(EntrerSousDialogue)]
        public static void Entrer_Sous_Dialogue() => appels.Add(new System.Collections.Generic.Dictionary<string, string>());

        [YarnCommand(LierSortie)]
        public static void Lier_Sortie(string nom, string noeud)
        {
            if (appels.Count > 0) appels[appels.Count - 1][nom] = noeud;
        }

        [YarnFunction(SortieVers)]
        public static string Sortie_Vers(string nom, string sinon)
        {
            if (appels.Count == 0) return sinon;
            var haut = appels[appels.Count - 1];
            appels.RemoveAt(appels.Count - 1);
            return haut.TryGetValue(nom, out var noeud) ? noeud : sinon;
        }

        // sinon : le nœud où aller s'il n'y a pas de réplique d'avant (le début du dialogue)
        [YarnFunction(CartePrecedente)]
        public static string Carte_Precedente(string sinon)
        {
            if (cartesVues.Count >= 2)
            {
                cartesVues.RemoveAt(cartesVues.Count - 1);
                return cartesVues[cartesVues.Count - 1];
            }
            cartesVues.Clear();
            return sinon;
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
