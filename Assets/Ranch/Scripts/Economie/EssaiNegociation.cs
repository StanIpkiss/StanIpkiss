using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // L'ESSAI DE LA NÉGOCIATION (2026-12-16, Docs/NegociationBoucherie.md) : dans sa scène seulement. Tout le reste est le vrai jeu (bêtes,
    // pâturage, pick-up, van, enclos de vente). Ici :
    //  - les bêtes de départ, et celles des boutons de la fenêtre. Plus aucune ne s'ajoute toute seule à une demande de Sam (2026-12-17,
    //    Benjamin : « enlève l'ajout automatique ») : l'écran montre son vrai troupeau ;
    //  - l'argent de départ, l'heure de départ (l'horloge tourne comme en jeu : on dort dans la maison), la vitesse du temps ; les bêtes ne meurent pas de faim pendant l'essai ;
    //  - le journal de ce qui arrive à chaque bête (où elle est), pour mesurer le temps d'une livraison.
    [DefaultExecutionOrder(-50)]
    public class EssaiNegociation : MonoBehaviour
    {
        [HideInInspector] public int version;   // de la scène générée (SceneEssaiNegociation : elle se reconstruit si elle est ancienne)
        [SerializeField] NegociationCommercant commercant;
        [Tooltip("Tous les commerçants de la scène (la boucherie, le supermarché), et où John se met devant chez eux.")]
        [SerializeField] NegociationCommercant[] commercants = new NegociationCommercant[0];
        [SerializeField] Vector3[] devantures = new Vector3[0];
        [SerializeField] Paturage paturage;
        [Tooltip("Les pâturages déjà pleins, pour les grosses ventes : leur eau et leur foin se remplissent tout seuls.")]
        [SerializeField] Troupeau[] troupeaux = new Troupeau[0];
        [SerializeField] Bovin modeleVache, modeleTaureau;
        [Tooltip("L'argent de John au début de l'essai ($, fictif).")]
        [Min(0)] [SerializeField] int argentDepart = 1500;
        [Tooltip("L'heure au début de l'essai (ensuite, l'horloge tourne comme en jeu).")]
        [SerializeField, Range(0f, 24f)] float heure = 10f;

        [Tooltip("Au départ, le troupeau pour tout essayer : 2 veaux, 5 bêtes assez lourdes pour Sam, 1 trop légère (2026-12-17, Benjamin : « ajoute des bêtes pour que je debug »). Décoché : des bêtes maigres et une de 500 kg.")]
        [SerializeField] bool troupeauDebug = true;

        [Tooltip("Les remorques garées dans la scène (2, 4, 8, 12 places).")]
        [SerializeField] Remorque[] remorques = new Remorque[0];
        [Tooltip("Le grand abattoir, où on livre les bêtes de Sam (2026-12-21 ; pas dans la progression).")]
        [SerializeField] AbattoirCentral abattoir;
        public AbattoirCentral Abattoir => abattoir;
        [Tooltip("Le pick-up qui les tire.")]
        [SerializeField] Vehicule pickUp;

        [System.Serializable]
        public class Troupeau
        {
            public Paturage paturage;
            [Min(0)] public int betes;
            [Tooltip("Le poids de ses bêtes au départ (kg, de X à Y).")]
            public Vector2 poids;
        }

        public NegociationCommercant[] Commercants => commercants;
        readonly Dictionary<NegociationCommercant, Pose> postes = new Dictionary<NegociationCommercant, Pose>();

        // Celui dont parlent la fenêtre et les boutons ; il change tout seul quand on négocie avec un autre.
        public void Choisir(NegociationCommercant c)
        {
            int i = System.Array.IndexOf(commercants, c);
            if (i < 0 || !postes.ContainsKey(c)) return;
            commercant = c;
            poste = postes[c].position;
            posteFace = postes[c].forward;
            if (i < devantures.Length) placeJoueur = devantures[i];
        }

        // John devant chez lui.
        public void AllerVoir(NegociationCommercant c)
        {
            Choisir(c);
            PlacerJohn(placeJoueur, Vector3.forward);
        }

        // LE CONTRAT tout de suite (2026-12-17, Benjamin : « je peux pas tester le contrat ») : ce commerçant est fidèle, John devant lui, l'écran ouvert.
        public void EssaiContrat()
        {
            var mains = FindAnyObjectByType<Mains>();
            if (!mains || mains.Vehicule || mains.MiniJeuEnCours || MenuNegociation.Affichee || DialoguePnj.UnDialogueEnCours)
            {
                Debug.LogWarning("Ranch : pas de contrat maintenant : descends du véhicule, ou ferme l'écran ouvert.");
                return;
            }
            AllerVoir(commercant);
            commercant.EssaiContrat();
            MenuNegociation.Ouvrir(commercant, mains);
        }

        // L'APPLI CONTRATS (2026-12-22) : un mercredi à 10 h, Sam et le supermarché sous contrat, les livraisons de lundi et mardi faites, le téléphone sorti.
        public void EssaiAppliContrats()
        {
            var temps = FindAnyObjectByType<Temps>();
            if (temps) temps.Restaurer(Temps.JourActuel - (Temps.JourActuel - 1) % 7 + 2, 10f);
            commercants[0].EssaiSousContrat(1500, 10, 2, 2);
            if (commercants.Length > 1) commercants[1].EssaiSousContrat(1200, 24, 3);
            TelephoneJoueur.EssaiContrats();
        }

        // LES TÂCHES (2026-12-22, Benjamin : « ajoute-moi des tâches fictives, pour que je puisse voir la différence entre chaque catégorie ») : les deux
        // livraisons sous contrat (vraies) et onze tâches FICTIVES (seulement du texte : rien à livrer derrière), le téléphone sorti sur les tâches.
        public void EssaiTaches()
        {
            EssaiAppliContrats();
            float minuit = Temps.JourActuel * 24f;
            Objectifs.Ajouter("commande_oeufs_essai1", "Livrer 4/12 œufs : épicerie", "", minuit + 17f);
            Objectifs.Ajouter("commande_oeufs_essai2", "Livrer 0/24 œufs : restaurant", "", minuit + 43f);
            Objectifs.Ajouter("commande_betes_essai", "Livrer 1/3 vaches : éleveur", "min. 450 kg", minuit + 90f);
            Objectifs.Ajouter("commande_chevaux_essai", "Livrer un cheval : éleveur", "", minuit + 116f);
            Objectifs.Ajouter("dette_essai", "Payer la banque", "1 200 $", minuit + 114f);
            Objectifs.Ajouter("contrat_reed_essai", "Livrer les caisses d'armes des Reed");
            Objectifs.Ajouter("reed_essai", "Ramener la voiture au chef des Reed");
            Objectifs.Ajouter("seance.essai1", "Aller à la carrière");
            Objectifs.Ajouter("seance.essai2", "Rester sur le cheval");
            Objectifs.Ajouter("essai_autre1", "Remplir l'abreuvoir");
            Objectifs.Ajouter("essai_autre2", "Parler à Stanley");
            TelephoneJoueur.EssaiTaches();
        }

        public Remorque[] Remorques => remorques;
        // Celle qui est accrochée au pick-up (null : aucune).
        public Remorque Remorque => Tracteur ? Tracteur.GetComponentInChildren<Remorque>() : null;
        // Avec quoi on livre : celui que le joueur conduit, sinon le dernier choisi (le pick-up, ou le camion des 12 places).
        Vehicule camion;
        bool avecCamion;
        Vehicule Tracteur
        {
            get
            {
                if (camion && camion.EstConduite) avecCamion = true;
                else if (pickUp && pickUp.EstConduite) avecCamion = false;
                return avecCamion && camion ? camion : pickUp;
            }
        }

        // ───── LES REMORQUES (2026-12-17, Benjamin : « livrer avec d'autres remorques de 4, 8, 12 places », « je n'ai pas les remorques ») :
        // garées dans la scène, on les accroche en reculant le pick-up. Le bouton l'accroche tout de suite ; l'autre retourne à sa place. ─────
        readonly Dictionary<Remorque, Pose> garees = new Dictionary<Remorque, Pose>();

        public void ChangerRemorque(Remorque voulue)
        {
            if (!voulue || !pickUp) return;
            if (voulue.Camion)
            {
                avecCamion = true;
                camion = voulue.Camion;
                ACoteDe(camion);
                NegociationCommercant.Noter($"essai : le camion de {voulue.PlacesBetes} places");
                return;
            }
            avecCamion = false;
            var avant = pickUp.GetComponentInChildren<Remorque>();
            if (voulue == avant) return;
            if (avant)
            {
                avant.Decrocher();
                if (garees.TryGetValue(avant, out var place)) avant.transform.SetPositionAndRotation(place.position, place.rotation);
            }
            voulue.AccrocherA(pickUp);
            NegociationCommercant.Noter($"essai : remorque de {voulue.PlacesBetes} places derrière le pick-up");
        }

        // John à côté de la portière du conducteur (s'il ne conduit pas déjà).
        static void ACoteDe(Vehicule v)
        {
            var mains = Joueur.Actuel ? Joueur.Actuel.GetComponentInChildren<Mains>() : null;
            if (!mains || mains.Vehicule) return;
            float avant = v.GetComponent<CharacterController>() is CharacterController c ? c.center.z : 0f;
            PlacerJohn(v.transform.position + v.transform.forward * avant - v.transform.right * 2.6f, v.transform.right);
        }

        // Le pick-up et sa remorque (ou le camion) dans l'allée du quai, à 8 m, droits ; John à côté de sa portière.
        public void AllerAuQuai() => AllerAuQuai(8f);
        void AllerAuQuai(float distance)
        {
            var v = Tracteur;
            var r = Remorque;
            var quai = commercant.Enclos ? commercant.Enclos.GetComponentInChildren<QuaiLivraison>() : null;
            if (!r || !quai) return;
            r.Redresser();
            Vector3 dehors = quai.transform.forward, p = quai.transform.position + dehors * (distance + r.LongueurDerriere);
            p.y = v.transform.position.y + 0.05f;
            var corps = v.GetComponent<CharacterController>();
            if (corps) corps.enabled = false;
            v.transform.SetPositionAndRotation(p, Quaternion.LookRotation(dehors));
            if (corps) corps.enabled = true;
            r.Redresser();
            ACoteDe(v);
            NegociationCommercant.Noter($"essai : {v.Nom} et {r.name} dans l'allée du quai de {commercant.Nom}");
        }

        // DÉCHARGER (2026-12-20 chez Sam, 2026-12-21 à l'abattoir) : 4 bêtes promises à Sam, déjà dans la remorque de 4 places ; le pick-up dans l'allée,
        // l'arrière à 17 m de l'enclos ; John à sa portière. « premiere » : une seule, celle de son problème.
        public void EssaiDechargement(bool premiere = false) => StartCoroutine(PreparerDechargement(premiere));

        // SEULEMENT LE CAMION (2026-12-21) : deux caisses à livrer chez Sam, John sur son trottoir, tourné vers la rue d'où il arrive.
        // METTRE SON ARGENT SUR LA TABLE (2026-12-22), étape par étape (FenetreEtapes ; Benjamin : « tester chaque étape, là où ça échoue, là où ça réussit ») :
        // chaque étape repart de zéro (argent, fidélité, vente), John au comptoir de Sam, et seulement le troupeau de son pâturage (5 bêtes assez lourdes,
        // 1 légère, 2 veaux) : avec les 18 lourdes du grand pâturage, promettre 6 bêtes ne risquait rien. « i » : la promesse (0 à 2).
        public ProblemeMise MiseDeSam => commercants.Length > 0 && commercants[0] ? commercants[0].Probleme as ProblemeMise : null;

        public string EtatMise => !MiseDeSam ? "" : $"Ta mise : {MiseDeSam.EnClair}\nEn poche : {Negociation.Dollars(Argent.Solde)}" +
            (commercants[0].ALivrer == null ? "" : $"\nLivrées : {commercants[0].Comptees} / {commercants[0].ALivrer.offre.nombre}, avant {commercants[0].AvantQuand}");

        bool prepareMise;
        public void EssaiMise(string etape = "debut", int i = 0) { if (!prepareMise) StartCoroutine(PreparerMise(etape, i)); }

        System.Collections.IEnumerator PreparerMise(string etape, int i)
        {
            var mise = MiseDeSam;
            var mains = Joueur.Actuel ? Joueur.Actuel.GetComponentInChildren<Mains>() : null;
            if (!mise) { Debug.LogWarning("Ranch : pas de mise chez ce commerçant (refaire la scène de la négociation)."); yield break; }
            if (!mains || mains.Vehicule || mains.Monture) { Debug.LogWarning("Ranch : descends du véhicule ou du cheval pour changer d'étape."); yield break; }
            if (RemiseArgent.Sur(mise.transform).EnCours) { Debug.LogWarning("Ranch : Sam est en train de te payer : prends l'argent, puis change d'étape."); yield break; }
            prepareMise = true;
            MenuMise.FermerMaintenant();
            MenuNegociation.FermerMaintenant();
            MenuDialogue.FermerMaintenant();
            yield return null;
            Choisir(commercants[0]);
            commercant.EssaiOublier();
            mise.EssaiRemettre();
            Argent.Restaurer(etape == "pauvre" ? 700 : argentDepart);
            float h = Temps.Maintenant % 24f;
            if (h < 9f || h > 16f) EssaiHeure(10f);   // (sa boutique est ouverte)
            bool debout = etape == "debout";
            Vector3 lui = debout ? new Vector3(placeJoueur.x, poste.y, placeJoueur.z + 1.6f) : poste, face = debout ? Vector3.back : posteFace;
            CorpsPnj.De(commercant.transform).Teleporter(lui, face);
            PlacerJohn(lui + face * (debout ? 1.6f : 1.9f) + Vector3.up * 0.05f, -face);

            // son troupeau : seulement son pâturage ; celles laissées à l'abattoir par une autre étape sont remplacées ; assez de lourdes
            foreach (var b in new List<Bovin>(Bovin.Toutes))
                if (b && b.AuJoueur && b.Paturage != paturage && System.Array.Exists(troupeaux, t => t.paturage && t.paturage == b.Paturage)) Destroy(b.gameObject);
            foreach (var b in commercant.BetesApportees()) Destroy(b.gameObject);
            foreach (var b in new List<Bovin>(Bovin.Toutes)) if (b && b.AuJoueur && b.Transportee) Destroy(b.gameObject);   // (restées dans une remorque)
            yield return null;
            yield return null;
            var lourdes = Lourdes();
            if (lourdes.Count < Mathf.Max(5, etape == "livrer" ? mise.Celle(i).betes : 0)) Ajouter(Mathf.Max(5, etape == "livrer" ? mise.Celle(i).betes : 0) - lourdes.Count);
            yield return null;
            yield return null;
            NegociationCommercant.Noter($"===== ESSAI DE LA MISE, étape « {etape} », promesse de {mise.Celle(i).betes} bêtes : {Argent.Solde} $ en poche =====");

            if (etape == "montrer" || etape == "debout" || etape == "pauvre") MenuMise.Ouvrir(mise, mains);
            else if (etape == "attend" || etape == "livrer" || etape == "reussi" || etape == "echoue")
            {
                mise.EssaiMiser(i, mains);
                yield return null;
                if (etape == "livrer") EssaiVoyage();
                else if (etape == "echoue") commercant.EssaiFinirLeDelai();
                else if (etape == "reussi")
                {
                    lourdes = Lourdes();   // (les livrées ne sont plus au pâturage)
                    for (int k = 0; k < lourdes.Count && k < mise.Celle(i).betes; k++) Destroy(lourdes[k].gameObject);
                    commercant.EssaiToutLivre();
                }
            }
            else if (etape == "demain" || etape == "refaire") mise.EssaiPerdue(i, etape == "demain");
            else if (etape == "negocie") mise.EssaiTenue(i);
            prepareMise = false;
        }

        List<Bovin> Lourdes()
        {
            var liste = new List<Bovin>();
            foreach (var b in Bovin.Toutes) if (b && b.AuJoueur && b.EstAdulte && !b.Transportee && b.Paturage == paturage && b.Poids >= commercant.PoidsMin) liste.Add(b);
            return liste;
        }

        // « direct » : le camion est déjà garé devant chez lui, ils déchargent tout de suite.
        // (2026-12-21) la tournée du camion, le pick-up du joueur garé au milieu de sa voie, John à côté : il doit passer à côté.
        public void EssaiCamionGene()
        {
            EssaiCamion();
            if (!pickUp) return;
            Deplacer(pickUp, new Vector3(20f, pickUp.transform.position.y, 13.4f), Vector3.left);
            PlacerJohn(new Vector3(20f, 0.2f, 18.5f), Vector3.right);
            NegociationCommercant.Noter("essai : ton pick-up est garé sur la route du camion, en (20;13)");
        }

        // « chez » : 0 Sam, 1 le supermarché.
        public void EssaiCamion(bool direct = false, int chez = 0)
        {
            if (!abattoir) { Debug.LogWarning("Ranch : pas d'abattoir dans cette scène."); return; }
            if (chez < commercants.Length) Choisir(commercants[chez]);
            PlacerJohn(new Vector3(placeJoueur.x - 3.4f, 0.2f, 18.2f), new Vector3(1f, 0f, -0.2f));
            if (commercant.Niveau < 1) commercant.EssaiNiveau(1);   // (la fidélité choisie dans la fenêtre reste)
            abattoir.EssaiCamion(commercant, 4, false, direct);
            NegociationCommercant.Noter($"===== ESSAI DU CAMION : {(direct ? "déjà garé" : "une tournée")} chez {commercant.Nom} =====");
        }

        System.Collections.IEnumerator PreparerDechargement(bool premiere)
        {
            var mains = Joueur.Actuel ? Joueur.Actuel.GetComponentInChildren<Mains>() : null;
            if (!mains || mains.Vehicule) { Debug.LogWarning("Ranch : descends du véhicule pour cet essai."); yield break; }
            Remorque van = null;
            foreach (var r in remorques) if (r && r.EstUnVan && !r.Camion && (!van || r.PlacesBetes == 4)) van = r;
            if (commercants.Length > 0) Choisir(commercants[0]);
            if (!van || !pickUp || !paturage || !commercant || !commercant.Enclos || !commercant.Enclos.GetComponentInChildren<QuaiLivraison>())
            {
                Debug.LogWarning("Ranch : il manque le van, le pick-up, le pâturage ou l'enclos du commerçant pour cet essai.");
                yield break;
            }
            if (premiere && !(commercant.Probleme is ProblemeBetesMaigres)) { Debug.LogWarning("Ranch : ce commerçant ne demande plus une première bête (il demande une mise)."); yield break; }
            ChangerRemorque(van);
            AllerAuQuai(17f);
            var nouvelles = new List<Bovin>();
            for (int i = premiere ? 1 : van.PlacesLibres; i > 0; i--) nouvelles.Add(Creer(0f, commercant.PoidsMin + Random.Range(5f, 40f)));
            yield return null;
            yield return null;
            foreach (var b in nouvelles) if (b && !van.ChargerParPnj(b)) Debug.LogWarning($"Ranch : {b.Nom} n'a pas trouvé de place dans {van.name}.");
            if (premiere)
            {
                if (commercant.Probleme) commercant.Probleme.Accepter();
                NegociationCommercant.Noter($"===== ESSAI DE LA PREMIÈRE BÊTE : {van.NombreBetes} dans {van.name}, pour {commercant.Nom} =====");
                yield break;
            }
            commercant.EssaiVente(van.NombreBetes, 900);
            NegociationCommercant.Noter($"===== ESSAI DU DÉCHARGEMENT : {van.NombreBetes} bêtes dans {van.name}, pour {commercant.Nom} =====");
        }

        string EtatAbattoir(NegociationCommercant c)
        {
            var quai = c.Enclos.GetComponentInChildren<QuaiLivraison>();
            var r = Remorque;
            var p = c.Probleme;
            bool premiere = p is ProblemeBetesMaigres && p.Accepte && !p.Regle;
            string toi = premiere ? (p.Fait ? $"va voir {c.Nom} : il a goûté la viande" : p is ProblemeBetesMaigres m && m.Remise ? $"la bête est prise ; {c.Nom} attend sa caisse" : null)
                : c.ALivrer == null ? "rien à livrer (ou déjà payé)" : c.CompteBon ? $"tout est livré : va te faire payer par {c.Nom}" : null;
            if (toi == null)
                toi = !r || r.NombreBetes == 0 ? "l'abattoir compte tes bêtes" : r.EnDescente ? "les bêtes descendent" : !quai || quai.Remorque != r ? "recule devant l'enclos (12 m ou moins)"
                    : !r.PorteOuverte ? "bien garé : ouvre la porte de la remorque" : "porte ouverte : le bouton rouge";
            string sam = c.Vitrine && c.Vitrine.EtatSam.Length > 0 ? c.Vitrine.EtatSam : "à son comptoir";
            return $"{(p is ProblemeMise mise ? $"TA MISE : {mise.EnClair}\n" : "")}TOI : {toi}\nBarrière {(quai && quai.Ouverte ? "ouverte" : "fermée")}{(c.ALivrer != null ? $" · comptées : {c.Comptees} / {c.ALivrer.offre.nombre}" : "")}\n" +
                   $"ABATTOIR : {c.Abattoir.EtapeReception}\nCAMION : {c.Abattoir.EtapeCamion}{(c.Abattoir.LotsEnAttente > 0 ? $" (encore {c.Abattoir.LotsEnAttente} tournée(s))" : "")}\n" +
                   $"{c.Nom.ToUpperInvariant()} : {sam}{(c.Vitrine ? $" · vitrine : {c.Vitrine.DuJoueur} à toi, {c.Vitrine.DesHill} des Hill" : "")}";
        }

        // Où en est le déchargement, en clair (la fenêtre).
        public string EtatDechargement
        {
            get
            {
                var c = commercant;
                if (c && c.Abattoir) return EtatAbattoir(c);
                var quai = c && c.Enclos ? c.Enclos.GetComponentInChildren<QuaiLivraison>() : null;
                var r = Remorque;
                if (!quai || !r) return "";
                string etape = c.ALivrer == null ? (c.Vitrine && c.Vitrine.EtatSam.Length > 0 ? $"payé ; {c.Nom} {c.Vitrine.EtatSam}" : "payé, ou aucune vente promise") : c.CompteBon ? "le compte est bon : il referme et vient te payer (descends du véhicule)"
                    : r.EnDescente ? "les bêtes descendent" : quai.Remorque != r ? "recule devant l'enclos (12 m ou moins)" : !r.PorteOuverte ? "bien garé : ouvre la porte de la remorque" : "porte ouverte : le bouton rouge";
                return $"{etape}\nBarrière {(quai.Ouverte ? "ouverte" : "fermée")} · comptées : {c.Comptees}{(c.ALivrer != null ? $" / {c.ALivrer.offre.nombre}" : "")}";
            }
        }

        // Tes bêtes prêtes pour le commerçant choisi (les plus légères d'abord), dedans tout de suite, sans les mener une par une : pour juger la route et le déchargement.
        public void RemplirRemorque()
        {
            var remorque = Remorque;
            if (!remorque) return;
            var commande = commercant.ALivrer;
            int n = 0, reste = commande != null ? commande.offre.nombre - commercant.Prises : int.MaxValue, vaches = commande != null ? commande.offre.Vaches : 0, taureaux = commande != null ? commande.offre.taureaux : 0;
            var betes = new List<Bovin>(Bovin.Toutes);
            betes.Sort((a, b) => a.Poids.CompareTo(b.Poids));
            foreach (var b in betes)
            {
                if (!b || !b.AuJoueur || !b.EstAdulte || (commande != null ? !commande.Veut(b) : b.Poids < commercant.PoidsMin) || Ou(b) != "au pâturage") continue;
                if (commande != null && commande.offre.sexes && (b.SexeBete == Bovin.Sexe.Taureau ? taureaux-- : vaches--) <= 0) continue;   // (juste ce qu'il a commandé)
                if (n >= reste || !remorque.ChargerParPnj(b)) break;
                n++;
            }
            NegociationCommercant.Noter($"essai : {n} bête(s) mises d'un coup dans la remorque ({remorque.NombreBetes} / {remorque.PlacesBetes})");
        }

        // UN VOYAGE pour une grosse commande : le camion de 12 places, rempli de ce qu'il reste à livrer, dans l'allée de l'abattoir ; reste à reculer et décharger.
        public void EssaiVoyage()
        {
            var mains = Joueur.Actuel ? Joueur.Actuel.GetComponentInChildren<Mains>() : null;
            Remorque grande = null;
            foreach (var r in remorques) if (r && r.Camion) grande = r;
            if (!mains || mains.Vehicule || !grande) { Debug.LogWarning("Ranch : descends du véhicule pour cet essai (il faut aussi le camion à bêtes)."); return; }
            ChangerRemorque(grande);
            RemplirRemorque();
            AllerAuQuai(17f);
        }

        // (2026-12-18) Le van de 4 places accroché au pick-up, porte ouverte, John 6 m derrière, et 4 de tes bêtes adultes qui le suivent.
        public void EssaiVanOuvert()
        {
            var mains = Joueur.Actuel ? Joueur.Actuel.GetComponentInChildren<Mains>() : null;
            if (!mains || mains.Vehicule) { Debug.LogWarning("Ranch : descends du véhicule pour cet essai."); return; }
            Remorque van = null;
            foreach (var r in remorques) if (r && r.EstUnVan && !r.Camion && (!van || r.PlacesBetes == 4)) van = r;
            if (!van) { Debug.LogWarning("Ranch : pas de van dans la scène."); return; }
            ChangerRemorque(van);
            van.Redresser();
            van.OuvrirPorteMaintenant();
            Vector3 arriere = -Vector3.ProjectOnPlane(van.transform.forward, Vector3.up).normalized, cote = Vector3.Cross(Vector3.up, arriere);
            Vector3 john = van.PiedDeRampe + arriere * 6f;
            john.y = TerrainJeu.SolOuRoute(john, john.y + 1f, null);
            PlacerJohn(john + Vector3.up * 0.1f, -arriere);
            int n = 0;
            foreach (var b in new List<Bovin>(Bovin.Toutes))
            {
                if (n >= 4 || !b || !b.AuJoueur || !b.EstAdulte || b.Transportee || b.DansLeCheminDuVan || b.Sauvage) continue;
                Vector3 p = john + arriere * (3f + 2.2f * (n / 2)) + cote * (n % 2 == 0 ? -1.4f : 1.4f);
                p.y = TerrainJeu.SolOuRoute(p, p.y + 1f, null);
                b.Teleporter(p, Quaternion.LookRotation(-arriere));
                b.SuivreJoueur(mains);
                n++;
            }
            NegociationCommercant.Noter($"essai : {n} bête(s) te suivent, {van.name} ouvert derrière le pick-up");
        }

        // ───── (2026-12-18) le marquage au fer ─────
        public string EtatMarquage
        {
            get
            {
                int a = 0, marquees = 0;
                foreach (var b in Bovin.Toutes) if (b && b.AuJoueur) { a++; if (b.Marquee) marquees++; }
                var fer = FerAMarquer.Tous.Count > 0 ? FerAMarquer.Tous[0] : null;
                string ou = !fer ? "pas de fer" : fer.EnMain ? (fer.Occupe ? "en train de marquer" : "en main") : fer.EstPose ? (Brasero.Pres(fer.transform.position) ? "sur le brasero" : "posé") : "rangé";
                return $"{marquees} / {a} de tes bêtes marquées · fer {ou}";
            }
        }

        // John dans le pâturage, le fer en main, 3 bêtes adultes pas marquées devant lui.
        public void EssaiMarquage()
        {
            var mains = Joueur.Actuel ? Joueur.Actuel.GetComponentInChildren<Mains>() : null;
            if (!mains || mains.Vehicule) { Debug.LogWarning("Ranch : descends du véhicule pour cet essai."); return; }
            var fer = FerAMarquer.Tous.Count > 0 ? FerAMarquer.Tous[0] : null;
            if (!fer) { Debug.LogWarning("Ranch : pas de fer dans la scène (reconstruire la scène)."); return; }
            Vector3 john = new Vector3(0f, 0f, -10.5f);
            john.y = TerrainJeu.SolOuRoute(john, 1f, null);
            PlacerJohn(john + Vector3.up * 0.1f, Vector3.back);
            if (!fer.EnMain) mains.Inventaire.Prendre(fer);
            int n = 0;
            foreach (var b in new List<Bovin>(Bovin.Toutes))
            {
                if (n >= 3 || !b || !b.AuJoueur || !b.EstAdulte || b.Marquee || b.Transportee || b.Sauvage || b.AvecLeJoueur) continue;
                Vector3 p = new Vector3(-3f + 3f * n, 0f, -14f);
                p.y = TerrainJeu.SolOuRoute(p, 1f, null);
                b.Teleporter(p, Quaternion.LookRotation(Vector3.right));
                n++;
            }
            MarqueFer.Noter($"essai : le fer en main, {n} bête(s) pas marquée(s) devant John");
        }

        // (2026-12-18) les Hill « volent » 2 bêtes adultes du pâturage : une marquée (marquée d'office s'il n'y en a pas) et une pas marquée.
        // La marquée part dans un enclos d'acheteur (BetesVolees) ; l'autre est perdue. Comme la fin d'un vrai vol (VolDeBetes), sans le pick-up.
        public void EssaiVol()
        {
            Bovin marquee = null, nue = null;
            foreach (var b in Bovin.Toutes)
            {
                if (!b || !b.AuJoueur || !b.EstAdulte || b.AvecLeJoueur || b.Sauvage || b.Volee) continue;
                if (b.Marquee) { if (!marquee) marquee = b; }
                else if (!nue) nue = b;
                else if (!marquee) marquee = b;
            }
            if (marquee && !marquee.Marquee) marquee.Marquer(1, false);
            if (nue)
            {
                BetesVolees.Noter($"essai : {nue.NomEtPoids} (pas marquée) volée : perdue");
                Destroy(nue.gameObject);
            }
            if (marquee && !BetesVolees.Revendre(marquee, commercant)) Debug.LogWarning("Ranch : pas d'enclos d'acheteur dans la scène pour la bête volée.");
        }

        // Le jour est passé : la bête volée qui n'a pas été reprise s'en va (dès qu'on ne la voit plus).
        public void EssaiFinVol()
        {
            foreach (var b in Bovin.Toutes) if (b && b.Volee) b.EssaiFinDuVol();
        }

        // John devant l'enclos de Sam, tourné vers lui.
        public void DevantEnclosDeSam()
        {
            var enclos = commercant ? commercant.Enclos : null;
            if (!enclos) return;
            Vector3 p = enclos.transform.position + Vector3.back * 6.5f;
            p.y = TerrainJeu.SolOuRoute(p, 1f, null);
            PlacerJohn(p + Vector3.up * 0.1f, Vector3.forward);
        }

        public string EtatVol
        {
            get
            {
                var texte = new System.Text.StringBuilder();
                foreach (var b in Bovin.Toutes) if (b && b.Volee) texte.Append($"{b.Nom} volée (jusqu'au jour {b.VoleeJusqua}) · ");
                return texte.Length > 0 ? texte.ToString() : "aucune bête volée en vente";
            }
        }

        // (2026-12-18) le suivi sur la trace : John devant les granges, 3 bêtes adultes qui le suivent (pour tourner autour, revenir sur ses pas).
        public void EssaiSuivre()
        {
            var mains = Joueur.Actuel ? Joueur.Actuel.GetComponentInChildren<Mains>() : null;
            if (!mains || mains.Vehicule) { Debug.LogWarning("Ranch : descends du véhicule pour cet essai."); return; }
            foreach (var b in mains.BetesMenees.ToArray()) b.Lacher();
            Vector3 john = new Vector3(10f, 0f, 0f);
            john.y = TerrainJeu.SolOuRoute(john, 1f, null);
            PlacerJohn(john + Vector3.up * 0.1f, Vector3.right);
            int n = 0;
            foreach (var b in new List<Bovin>(Bovin.Toutes))
            {
                if (n >= 3 || !b || !b.AuJoueur || !b.EstAdulte || b.Transportee || b.Sauvage || b.AvecLeJoueur) continue;
                Vector3 p = john + Vector3.left * (4f + 3.2f * n);
                p.y = TerrainJeu.SolOuRoute(p, 1f, null);
                b.Teleporter(p, Quaternion.LookRotation(Vector3.right));
                b.SuivreJoueur(mains);
                n++;
            }
            Debug.Log($"Ranch : essai du suivi : {n} bête(s) te suivent (journal Logs/Tests/suivre.txt).");
        }

        // (2026-12-18, tout passe par le lasso) John devant les granges, le lasso en main, 3 bêtes adultes libres éparpillées devant lui.
        public void EssaiLasso()
        {
            var mains = Joueur.Actuel ? Joueur.Actuel.GetComponentInChildren<Mains>() : null;
            if (!mains || mains.Vehicule) { Debug.LogWarning("Ranch : descends du véhicule pour cet essai."); return; }
            var lasso = Lasso.Tous.Count > 0 ? Lasso.Tous[0] : null;
            if (!lasso) { Debug.LogWarning("Ranch : pas de lasso dans la scène (reconstruire la scène)."); return; }
            foreach (var b in mains.BetesMenees.ToArray()) b.Lacher();
            Vector3 john = new Vector3(10f, 0f, 0f);
            john.y = TerrainJeu.SolOuRoute(john, 1f, null);
            PlacerJohn(john + Vector3.up * 0.1f, Vector3.right);
            if (!lasso.EnMain) mains.Inventaire.Prendre(lasso);
            int n = 0;
            foreach (var b in new List<Bovin>(Bovin.Toutes))
            {
                if (n >= 3 || !b || !b.AuJoueur || !b.EstAdulte || b.Transportee || b.Sauvage || b.AvecLeJoueur || b.Volee) continue;
                Vector3 p = john + new Vector3(7f + 1.5f * n, 0f, -4f + 4f * n);
                p.y = TerrainJeu.SolOuRoute(p, 1f, null);
                b.Teleporter(p, Quaternion.LookRotation(Vector3.left));
                n++;
            }
            Debug.Log($"Ranch : essai du lasso : {n} bête(s) devant toi, le lasso en main (journal Logs/Tests/suivre.txt).");
        }

        // (2026-12-18, la petite boucle du pâturage au van) : le van de 4 places prêt (droit, porte ouverte), toutes les bêtes lâchées, John
        // DANS le pâturage, à 6 m de la barrière (ouverte), le lasso en main.
        // (2026-12-19, « pas les mêmes distances ») : la remorque exactement à la même place que pour l'essai à cheval (PlaceDevantLaBarriere)
        public void EssaiBoucle() => StartCoroutine(PreparerBoucle());

        System.Collections.IEnumerator PreparerBoucle()
        {
            var mains = Joueur.Actuel ? Joueur.Actuel.GetComponentInChildren<Mains>() : null;
            if (!mains || mains.Vehicule) { Debug.LogWarning("Ranch : descends du véhicule pour cet essai."); yield break; }
            var lasso = Lasso.Tous.Count > 0 ? Lasso.Tous[0] : null;
            if (!lasso) { Debug.LogWarning("Ranch : pas de lasso dans la scène (reconstruire la scène)."); yield break; }
            if (!paturage) { Debug.LogWarning("Ranch : pas de pâturage dans la scène."); yield break; }
            Remorque van = null;
            foreach (var r in remorques) if (r && r.EstUnVan && !r.Camion && (!van || r.PlacesBetes == 4)) van = r;
            if (!van) { Debug.LogWarning("Ranch : pas de van dans la scène."); yield break; }
            foreach (var b in mains.BetesMenees.ToArray()) b.Lacher();
            Barriere barriere = null;
            foreach (var b in paturage.Barrieres) if (b && (!barriere || b.Milieu.z > barriere.Milieu.z)) barriere = b;   // (celle de la rue, comme à cheval)
            if (!barriere || !pickUp) { Debug.LogWarning("Ranch : le pâturage n'a pas de barrière, ou pas de pick-up dans la scène."); yield break; }
            barriere.Ouvrir();
            ChangerRemorque(van);
            PlaceDevantLaBarriere(barriere, out Vector3 pied, out Vector3 cap);
            Deplacer(pickUp, pied + cap * 12f, cap);
            van.Redresser();
            van.OuvrirPorteMaintenant();
            yield return null;
            yield return null;
            Deplacer(pickUp, pickUp.transform.position + Vector3.ProjectOnPlane(pied - van.PiedDeRampe, Vector3.up), cap);
            van.Redresser();
            Vector3 john = paturage.DevantLaBarriere(barriere, 6f);
            john.y = TerrainJeu.SolOuRoute(john, john.y + 1f, null);
            Vector3 versBetes = Vector3.ProjectOnPlane(paturage.transform.position - john, Vector3.up);
            PlacerJohn(john + Vector3.up * 0.1f, versBetes.sqrMagnitude > 0.01f ? versBetes.normalized : Vector3.forward);
            if (!lasso.EnMain) mains.Inventaire.Prendre(lasso);
            TroupeauChoisi.Noter($"===== ESSAI À PIED : {van.name}, {van.PlacesLibres} places libres, rampe à {Vector3.Distance(van.PiedDeRampe, barriere.Milieu):0} m de la barrière =====");
            Debug.Log($"Ranch : essai de la boucle : dans le pâturage, le lasso en main ; {van.name} ({van.PlacesLibres} places libres) ouvert à " +
                      $"{TroupeauChoisi.DuPaturage(van, paturage):0} m de la barrière (journal Logs/Tests/troupeau.txt).");
        }

        // La remorque de l'essai, à pied comme à cheval : droit devant la barrière, la rampe vers elle, à 7 m (2026-12-19, Benjamin : « le pick-up et la
        // remorque à 4 places garés juste devant le portail » ; avant : de biais, à 14 m).
        void PlaceDevantLaBarriere(Barriere barriere, out Vector3 pied, out Vector3 cap)
        {
            cap = barriere.VersLExterieur(paturage.transform.position);
            pied = barriere.Milieu + cap * 7f;
        }

        // (2026-12-19, l'idée de Benjamin) À CHEVAL : John en selle dans le pâturage, le lasso en main, la barrière ouverte, le van de 4 places
        // juste devant, porte ouverte. Il choisit ses bêtes au lasso, puis les conduit à la rampe.
        Cheval chevalEssai;

        // « pleine » (2026-12-19, pour essayer « remorque pleine ») : des bêtes créées exprès à toutes
        // les places (celles du pâturage y restent, pour le lasso).
        // « loin » (2026-12-19, pour essayer « remorque trop loin ») : garée sur la route, à une cinquantaine de mètres de la barrière.
        public void EssaiCheval(bool pleine = false, bool loin = false) => StartCoroutine(PreparerCheval(pleine, loin));

        // La remorque de l'essai et sa distance à la barrière, pour la fenêtre.
        public string DistanceRemorque
        {
            get
            {
                var r = Remorque;
                var reglages = ReglagesRanch.Charges;
                if (!r || !paturage || !reglages) return "";
                float d = TroupeauChoisi.DuPaturage(r, paturage);
                return $"Sa rampe est à {d:0} m de la barrière : {(d <= reglages.distanceMaxRemorque ? "assez près" : "TROP LOIN")} (maximum {reglages.distanceMaxRemorque:0} m)";
            }
        }

        System.Collections.IEnumerator PreparerCheval(bool pleine, bool loin)
        {
            var mains = Joueur.Actuel ? Joueur.Actuel.GetComponentInChildren<Mains>() : null;
            if (!mains || mains.Vehicule) { Debug.LogWarning("Ranch : descends du véhicule pour cet essai."); yield break; }
            var reglages = ReglagesRanch.Charges;
            var lasso = Lasso.Tous.Count > 0 ? Lasso.Tous[0] : null;
            Remorque van = null;
            foreach (var r in remorques) if (r && r.EstUnVan && !r.Camion && (!van || r.PlacesBetes == 4)) van = r;
            if (!lasso || !paturage || !van || !pickUp || !reglages || !reglages.modeleCheval)
            {
                Debug.LogWarning("Ranch : il manque le lasso, le pâturage, le van, le pick-up ou le prefab du cheval pour cet essai.");
                yield break;
            }
            foreach (var b in mains.BetesMenees.ToArray()) b.Lacher();
            foreach (var b in TroupeauChoisi.Betes.ToArray()) b.NePlusChoisir();
            Barriere barriere = null;
            foreach (var b in paturage.Barrieres) if (b && (!barriere || b.Milieu.z > barriere.Milieu.z)) barriere = b;   // (celle de la rue)
            if (!barriere) { Debug.LogWarning("Ranch : le pâturage n'a pas de barrière."); yield break; }
            barriere.Ouvrir();

            ChangerRemorque(van);
            Vector3 dehors = barriere.VersLExterieur(paturage.transform.position), gauche = Vector3.Cross(dehors, Vector3.up).normalized;
            PlaceDevantLaBarriere(barriere, out Vector3 pied, out Vector3 cap);
            if (loin)
            {
                pied = barriere.Milieu + dehors * 20f + gauche * 45f;
                cap = gauche;
                // (les autres remorques garées près de la barrière serviraient à sa place : elles s'en vont, à la place de celle-ci)
                foreach (var r in remorques)
                    if (r && r != van && !r.Camion && reglages && TroupeauChoisi.DuPaturage(r, paturage) < reglages.distanceMaxRemorque + 5f && garees.TryGetValue(van, out var libre))
                        r.transform.SetPositionAndRotation(libre.position, libre.rotation);
            }
            Deplacer(pickUp, pied + cap * 12f, cap);
            van.Redresser();
            van.OuvrirPorteMaintenant();
            yield return null;
            yield return null;
            Deplacer(pickUp, pickUp.transform.position + Vector3.ProjectOnPlane(pied - van.PiedDeRampe, Vector3.up), cap);
            van.Redresser();

            if (pleine)
            {
                var nouvelles = new List<Bovin>();
                for (int i = van.PlacesLibres; i > 0; i--) nouvelles.Add(Creer(0f, commercant.PoidsMin + Random.Range(5f, 40f)));
                yield return null;
                yield return null;
                foreach (var b in nouvelles) if (b && !van.ChargerParPnj(b)) Debug.LogWarning($"Ranch : {b.Nom} n'a pas trouvé de place dans {van.name}.");
            }

            // le cheval dans le pâturage, à 5 m de la barrière, tourné vers les bêtes
            Vector3 place = paturage.DevantLaBarriere(barriere, 5f);
            place.y = TerrainJeu.SolOuRoute(place, place.y, null) + 0.05f;
            Quaternion regard = Quaternion.LookRotation(-dehors);
            if (!chevalEssai)
            {
                chevalEssai = Instantiate(reglages.modeleCheval, place, regard);
                chevalEssai.name = "Cheval d'essai";
                chevalEssai.MarquerAchete(RaceCheval.QuarterHorse);
                var sauvage = chevalEssai.GetComponent<BeteSauvage>();
                if (sauvage) sauvage.PoserSauvage(false);
            }
            else
            {
                var corps = chevalEssai.GetComponent<CharacterController>();
                corps.enabled = false;
                chevalEssai.transform.SetPositionAndRotation(place, regard);
                corps.enabled = true;
            }
            yield return null;
            yield return null;
            if (!lasso.EnMain) mains.Inventaire.Prendre(lasso);
            if (!mains.Monture)
            {
                PlacerJohn(place + gauche * 1.6f + Vector3.up * 0.1f, -dehors);
                yield return null;
                chevalEssai.Interagir(mains);
            }
            TroupeauChoisi.Noter($"===== ESSAI À CHEVAL : {van.name}, {van.PlacesLibres} places libres, rampe à {Vector3.Distance(van.PiedDeRampe, barriere.Milieu):0} m de la barrière ; " +
                                 $"John {(mains.Monture ? "en selle" : "PAS en selle")}, lasso {(lasso.EnMain ? "en main" : "PAS en main")} =====");
        }

        static void Deplacer(Vehicule v, Vector3 p, Vector3 cap)
        {
            p.y = v.transform.position.y;
            var corps = v.GetComponent<CharacterController>();
            if (corps) corps.enabled = false;
            v.transform.SetPositionAndRotation(p, Quaternion.LookRotation(cap));
            if (corps) corps.enabled = true;
        }

        public void EffacerMarques()
        {
            int n = 0;
            foreach (var b in Bovin.Toutes) if (b && b.Marquee) { b.EffacerMarque(); n++; }
            MarqueFer.Noter($"essai : {n} marque(s) effacée(s)");
        }

        public static EssaiNegociation Instance { get; private set; }
        public NegociationCommercant Commercant => commercant;
        public Paturage Paturage => paturage;
        public float Vitesse { get; private set; } = 1f;

        readonly Dictionary<Bovin, string> lieux = new Dictionary<Bovin, string>();
        float prochainRegard;
        Vector3 placeJoueur, poste, posteFace;

        void Awake()
        {
            Instance = this;
            Argent.Restaurer(argentDepart);
            Bovin.Immortelles = true;
            NegociationCommercant.DemandeFaite += Choisir;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            Bovin.Immortelles = false;
            NegociationCommercant.DemandeFaite -= Choisir;
            Time.timeScale = 1f;
        }

        void Start()
        {
            StartCoroutine(DonnerLeLasso());
            foreach (var r in remorques) if (r && r.Camion) camion = r.Camion;
            foreach (var r in remorques) if (r) garees[r] = new Pose(r.transform.position, r.transform.rotation);
            var temps = FindAnyObjectByType<Temps>();
            if (temps) { temps.Restaurer(temps.Jour, heure); }
            poste = commercant.transform.position;
            posteFace = CorpsPnj.De(commercant.transform).Avant;
            if (Joueur.Actuel) placeJoueur = Joueur.Actuel.transform.position;
            foreach (var c in commercants) if (c) postes[c] = new Pose(c.transform.position, Quaternion.LookRotation(CorpsPnj.De(c.transform).Avant));
            foreach (var t in troupeaux)
            {
                if (!t.paturage) continue;
                // (chez les lourdes, quatre taureaux de plus de 600 kg : sans eux, Sam ne demandait presque que des vaches)
                for (int i = 0; i < t.betes; i++)
                    if (i < 4 && t.poids.x >= 500f) Creer(0f, Random.Range(610f, 650f), t.paturage, modeleTaureau);
                    else Creer(0f, Random.Range(t.poids.x, t.poids.y), t.paturage);
                NegociationCommercant.Noter($"essai : {t.betes} bêtes de {t.poids.x:0} à {t.poids.y:0} kg dans « {t.paturage.name} »");
            }
            if (troupeauDebug && !FindAnyObjectByType<EssaiProgressionBetes>())
            {
                AjouterVeau(true);
                AjouterVeau(false);
                Ajouter(5);   // une pour son problème, quatre pour une première vente
                AjouterLegere();
                return;
            }
            for (int i = 0; i < 4; i++) Creer(0f, Random.Range(250f, 330f));   // (comme des bêtes achetées : maigres)
            AjouterBelle();   // (Benjamin : « mets-moi déjà une bête à 500 kg, les chiffres on verra plus tard »)
            Creer(Mathf.Lerp(commercant.MinutesPour(0), commercant.MinutesPour(1), 0.5f));
        }

        // Le lasso de la scène, tout de suite dans son inventaire (sauf s'il en a déjà un : partie rechargée).
        System.Collections.IEnumerator DonnerLeLasso()
        {
            yield return null;
            var inventaire = FindAnyObjectByType<InventaireJoueur>();
            if (inventaire && Lasso.Tous.Count > 0 && !inventaire.Possede(TypeObjet.Lasso)) inventaire.Ajouter(Lasso.Tous[0]);
        }

        // Un veau qui vient de naître (60 kg) : on le voit grandir jusqu'à l'âge adulte.
        public void AjouterVeau(bool male)
        {
            var modele = male ? modeleTaureau : modeleVache;
            Creer(modele.MinutesCroissance, 0f, null, modele);
        }

        public void ChangerVitesse(float v)
        {
            Vitesse = Mathf.Clamp(v, 0.25f, 8f);
            Time.timeScale = Vitesse;
            NegociationCommercant.Noter($"essai : vitesse ×{Vitesse:0.#}");
        }

        // ───── Le troupeau ─────

        // Une vraie bête dans le pâturage, réglée comme une bête rechargée : adulte, ou jeune qui sera adulte dans ce nombre de minutes.
        public Bovin Creer(float minutes, float poids = 0f, Paturage dans = null, Bovin de = null)
        {
            var paturage = dans ? dans : this.paturage;
            var modele = de ? de : minutes <= 0f && Random.value < 0.35f ? modeleTaureau : modeleVache;
            float grandir = modele.MinutesCroissance;
            float age = minutes > 0f ? Mathf.Max(0f, grandir - minutes) : grandir + Random.Range(5f, 30f);
            var sauvee = new BeteSauvee
            {
                numero = Paturage.AttribuerNumero(), sexe = (int)(modele == modeleTaureau ? Bovin.Sexe.Taureau : Bovin.Sexe.Vache), paturage = paturage.name,
                position = paturage.PointAleatoire(), rotationY = Random.Range(0f, 360f),
                soif = 90f, faim = 90f, sante = 90f, ageMinutes = age,
                poids = poids > 0f ? poids : Mathf.Lerp(modele.PoidsNaissance, modele.PoidsDepart, age / Mathf.Max(0.1f, grandir)),
                cumulJauges = 70f * 100000f, minutesSuivies = 100000f,
            };
            var bete = Instantiate(modele, sauvee.position, Quaternion.Euler(0f, sauvee.rotationY, 0f));
            bete.PreparerRestauration(sauvee, paturage);
            return bete;
        }

        public void Ajouter(int n)
        {
            for (int i = 0; i < n; i++) Creer(0f, commercant.PoidsMin + Random.Range(5f, 40f));
        }

        // Des taureaux assez lourds pour la grosse commande, et des bêtes trop légères pour Sam (le compte de l'enclos).
        public void AjouterTaureaux(int n)
        {
            for (int i = 0; i < n; i++) Creer(0f, commercant.PoidsGrosse + Random.Range(5f, 40f), null, modeleTaureau);
        }

        public void AjouterVaches(int n) { for (int i = 0; i < n; i++) Creer(0f, Random.Range(555f, 590f), null, modeleVache); }

        public void EssaiHeure(float h)
        {
            var temps = FindAnyObjectByType<Temps>();
            if (temps) temps.Restaurer(temps.Jour, h);
        }

        // (2026-12-21) SA COMMANDE tout de suite, l'écran ouvert : une précise (CommandesCommercant), ou −1 comme en jeu.
        public void EssaiCommande(int laquelle, int chez = -1)
        {
            if (chez >= 0 && chez < commercants.Length) Choisir(commercants[chez]);
            var mains = FindAnyObjectByType<Mains>();
            if (!mains || mains.Vehicule || mains.MiniJeuEnCours || DialoguePnj.UnDialogueEnCours || !commercant.Commandes)
            {
                Debug.LogWarning("Ranch : pas de commande maintenant : descends du véhicule, finis le dialogue, et choisis Sam.");
                return;
            }
            MenuNegociation.FermerMaintenant();
            commercant.EssaiCommande(laquelle);
            AllerVoir(commercant);
            MenuNegociation.Ouvrir(commercant, mains);
        }

        public void AjouterLegere() => Creer(0f, commercant.PoidsMin - 150f);

        // Ce foin dans tous les râteliers du pâturage (à la place de l'autre ; les deux granges gardent chacune le leur), pour comparer la prise de poids.
        public void EssaiFoin(Nourriture foin)
        {
            if (!foin) return;
            foreach (var r in paturage.Rateliers) if (r) { r.Contenu.nourriture = foin; r.Contenu.quantite = r.CapacitePlace; r.Contenu.age = 0f; }
            NegociationCommercant.Noter($"essai : {foin.Nom} dans {paturage.Rateliers.Count} râtelier(s)");
        }

        // LA GROSSE COMMANDE, tout de suite : Sam fidèle (son problème réglé) et des taureaux au pâturage ; reste à lui parler.
        public void EssaiGrosse()
        {
            commercant.EssaiNiveau(NegociationCommercant.NomsNiveaux.Length - 1);
            AjouterTaureaux(3);
        }

        // SAM TE PAYE, tout de suite (Benjamin : « un bouton pour tester, pour qu'il me donne l'argent ») : les deux sont mis en place, face à face
        // sur le trottoir, ou lui derrière son comptoir. Autant de fois qu'on veut.
        public void EssaiPaiement(bool auComptoir, int montant)
        {
            var joueur = Joueur.Actuel;
            var mains = joueur ? joueur.GetComponentInChildren<Mains>() : null;
            if (!mains || mains.Vehicule || mains.MiniJeuEnCours || MenuNegociation.Affichee) { Debug.LogWarning("Ranch : Sam ne peut pas te payer maintenant (descends du véhicule, ferme la négociation)."); return; }
            MenuDialogue.FermerMaintenant();
            Vector3 lui = auComptoir ? poste : new Vector3(placeJoueur.x, poste.y, placeJoueur.z + 1.6f);
            Vector3 face = auComptoir ? posteFace : Vector3.back;
            CorpsPnj.De(commercant.transform).Teleporter(lui, face);
            PlacerJohn(lui + face * (auComptoir ? 1.8f : 1.6f) + Vector3.up * 0.05f, -face);
            RemiseArgent.Donner(commercant.transform, montant);
        }

        // John ici, le regard par là (les boutons des fenêtres d'essai) ; rien s'il conduit, monte à cheval ou est dans un mini-jeu.
        public static void PlacerJohn(Vector3 position, Vector3 regard)
        {
            var joueur = Joueur.Actuel;
            var mains = joueur ? joueur.GetComponentInChildren<Mains>() : null;
            if (!mains || mains.Vehicule || mains.MiniJeuEnCours || joueur.transform.parent) { Debug.LogWarning("Ranch : John ne peut pas être déplacé maintenant (descends du véhicule ou du cheval)."); return; }
            var controleur = joueur.GetComponent<CharacterController>();
            if (controleur) controleur.enabled = false;
            joueur.transform.position = position;
            if (controleur) controleur.enabled = true;
            var camera = joueur.GetComponentInChildren<Camera>();
            if (camera)
            {
                camera.transform.rotation = Quaternion.LookRotation(regard) * Quaternion.Euler(10f, 0f, 0f);
                joueur.ReprendreRegard();
            }
            var corps = joueur.GetComponentInChildren<CorpsJoueur>();
            if (corps) corps.AlignerCorps();
        }

        // Une bête assez lourde pour le problème de Sam, sans attendre.
        public void AjouterBelle() => Creer(0f, PoidsVoulu + 10f);

        float PoidsVoulu => commercant.Probleme is ProblemeBetesMaigres p ? p.PoidsMin : 500f;

        // L'eau se remplit toute seule (l'essai porte sur le foin et la vente), et le poids des bêtes au journal, toutes les minutes.
        readonly HashSet<Bovin> lourdes = new HashSet<Bovin>(), jeunes = new HashSet<Bovin>();
        float prochainPoids;

        // (coupée par l'essai de la progression : on y apporte l'eau pour de vrai)
        public bool EauAutomatique { get; set; } = true;

        void SuivrePoids()
        {
            if (EauAutomatique) foreach (var a in paturage.Abreuvoirs) if (a && a.Eau < a.Capacite * 0.3f) a.Restaurer(a.Capacite);
            // les pâturages déjà pleins : eau et foin moyen tout seuls (ici on essaie la vente)
            foreach (var t in troupeaux)
            {
                if (!t.paturage) continue;
                foreach (var a in t.paturage.Abreuvoirs) if (a && a.Eau < a.Capacite * 0.3f) a.Restaurer(a.Capacite);
                foreach (var r in t.paturage.Rateliers)
                    if (r && r.Contenu.quantite < r.CapacitePlace * 0.3f) { r.Contenu.nourriture = ReglagesRanch.Charges.foinVendu; r.Contenu.quantite = r.CapacitePlace; r.Contenu.age = 0f; }
            }
            foreach (var b in Bovin.Toutes)
            {
                if (!b || !b.AuJoueur) continue;
                if (b.Poids >= PoidsVoulu && lourdes.Add(b))
                    NegociationCommercant.Noter($"{b.Nom} atteint {b.Poids:0} kg ({Time.time / 60f:0.0} min depuis le début)");
                if (!b.EstAdulte) jeunes.Add(b);
                else if (jeunes.Remove(b))
                    NegociationCommercant.Noter($"{b.Nom} devient adulte : {b.Description}, {b.Poids:0} kg ({Time.time / 60f:0.0} min depuis le début)");
            }
            if (Time.time < prochainPoids) return;
            prochainPoids = Time.time + 60f;
            var texte = new System.Text.StringBuilder();
            foreach (var b in Bovin.Toutes) if (b && b.AuJoueur) texte.Append($" {b.Nom}{(b.EstAdulte ? "" : $" ({b.Description})")} {b.Poids:0} kg (faim {b.Faim:0}),");
            NegociationCommercant.Noter($"poids à {Time.time / 60f:0} min :{texte} herbe {paturage.Herbe:0} %");
        }

        // ───── Le journal : chaque bête qui change de place ─────

        // Où est la bête : pâturage, au licol, dans la remorque, dans un enclos de vente, ailleurs.
        public static string Ou(Bovin b)
        {
            if (!b) return "vendue";
            if (b.EtapeDuVan != null) return b.EtapeDuVan;
            if (b.Transportee) return "dans le van";
            if (b.VaDansEnclos) return "va seule dans l'enclos";
            if (b.AvecLeJoueur) return "suit John";
            if (EnclosVente.Contenant(b.transform.position)) return "dans l'enclos de vente";
            if (b.Paturage && b.Paturage.Contient(b.transform.position)) return "au pâturage";
            if (b.Echappee) return "échappée";
            return $"dehors ({b.transform.position.x:0},{b.transform.position.z:0})";
        }

        void Update()
        {
            if (Time.unscaledTime < prochainRegard) return;
            prochainRegard = Time.unscaledTime + 0.5f;
            SuivrePoids();
            foreach (var b in Bovin.Toutes)
            {
                if (!b || !b.AuJoueur) continue;
                string ici = Ou(b);
                if (ici.StartsWith("dehors")) ici = "dehors";
                if (lieux.TryGetValue(b, out var avant) && avant != ici) NegociationCommercant.Noter($"{b.Nom} : {avant} → {ici}");
                lieux[b] = ici;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Oublier() => Instance = null;
    }
}
