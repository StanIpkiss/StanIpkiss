using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // LA BOUCLE COMPLÈTE (2026-12-28, Benjamin : « j'ai un pâturage, je peux négocier avec un commerçant, ensuite je dois aller déposer les bêtes à l'abattoir » ;
    // Docs/LivraisonProtegee.md, « La boucle complète »). La même livraison à protéger, mais rien n'est préparé d'avance : John part à pied de son pâturage,
    // négocie chez Sam (NegociationCommercant), charge SES bêtes (lasso, remorque), roule avec les Hill sur les routes, décharge au vrai abattoir
    // (AbattoirCentral), se fait payer par Sam, et recommence. Ici, seulement QUAND la livraison à protéger commence et finit :
    //  - RANCH : pas de livraison en cours. Il va et vient, la remorque vide : aucun Hill sur les routes.
    //  - ROUTE : au volant, des bêtes dans la remorque : les Hill se placent. Près de chez lui, ils ne lui font rien (AlAbri) et il peut encore charger.
    //  - GAGNÉE : à l'entrée de la ville. Les Hill font demi-tour et s'en vont (GuetHill.Renoncer) ; ils sont enlevés dès qu'il ne les voit plus ; il décharge, il est payé ; revenu chez lui : RANCH.
    //  - SANS BÊTES (2026-12-29, Benjamin : « que le joueur il puisse décider avec qui il part, pour qu'on sente la puissance ») : « C'est prêt », il prend la route,
    //    ses hommes le suivent où il va. Le même moment que GAGNÉE (aucun Hill, ils l'accompagnent et rentrent avec lui), sansBetes.
    //  - K.O. : les bêtes prises sont perdues pour de bon (jamais toutes) ; il se réveille chez lui, les autres sont au pâturage, et la
    //    vente est annulée : il retourne négocier (2026-12-29, NegociationCommercant.PerdueEnRoute).
    // SES HOMMES EN VOITURE (2026-12-28, Benjamin : « avant qu'il livre, il peut gérer sa livraison comme il veut. Par exemple, mettre une voiture devant, une
    // voiture derrière, ou alors qu'une voiture devant »). Choisi sur le PC du ranch, avant de partir (PageLivraison, EquipeLivraison ; aussi des boutons dans la
    // fenêtre d'essai : Composer). Elles attendent garées à la sortie du ranch, partent avec lui, l'attendent en face du quai, rentrent avec lui (« ils n'ont pas besoin de partir comme les Hill »).
    // Ce sont ses SALARIÉS : ils finissent leur tâche, viennent à la voiture, et retravaillent au retour ; tués, perdus pour de bon (EquipeLivraison, EmployeLivraison).
    // La livraison elle-même n'est pas sauvée (essai).
    public partial class LivraisonProtegee
    {
        [Header("La boucle complète")]
        [Tooltip("Coché : John part à pied de son pâturage, rien n'est chargé d'avance.")]
        [SerializeField] bool boucle;
        [Tooltip("Autour de son ranch (m) : les Hill ne lui font rien, et il peut charger.")]
        [SerializeField, Min(10f)] float rayonRanch = 42f;
        [Tooltip("La ville, à partir de l'arrivée (m) : jusqu'où elle s'étend.")]
        [SerializeField, Min(0f)] float rayonVille = 85f;

        [Tooltip("« Le ranch qui grandit » : où John commence, chez lui ; le convoi reste garé à sa place (Depart). Vide : le convoi devant la barrière du pâturage, John à côté.")]
        [SerializeField] Transform placeJohn;
        [Tooltip("Coché : la toute première livraison se fait sans les Hill sur les routes.")]
        [SerializeField] bool premiereTranquille;
        bool dejaParti;

        public bool Boucle => boucle;
        public bool PresDuRanch(Vector3 p) => Plat(p - carte.Ranch).magnitude < rayonRanch;
        bool EnVille(Vector3 p) => Plat(p - (arrivee.position + arrivee.forward * rayonVille)).magnitude < rayonVille;
        // Dans la rue de la ville : combien de mètres après l'entrée ; le bas-côté (à droite en entrant) ; le quai de l'abattoir.
        public float DansLaRue(Vector3 p) => Vector3.Dot(p - arrivee.position, arrivee.forward);
        public Vector3 BasCote(float m, float cote = 7.5f) => arrivee.position + arrivee.forward * m + arrivee.right * cote;
        QuaiLivraison quai;
        public float LeQuai { get { if (!quai) quai = FindAnyObjectByType<QuaiLivraison>(); return quai ? DansLaRue(quai.transform.position) : rayonVille; } }
        // Son homme reste assis : chez lui, on charge, il n'a personne à combattre.
        public bool ResteAssis => boucle && EnCours != Moment.Gagnee && (EnCours != Moment.Route || AlAbri);
        // John est à pied, ailleurs que chez lui : ses hommes descendent et restent autour de lui (GardeDuCorps).
        public bool GardeJohn => boucle && !AuVolant && !EstArrache && !PresDuRanch(Joueur.transform.position) && (EnCours == Moment.Gagnee || (EnCours == Moment.Route && !AlAbri));

        bool enDepart;
        float prochainMenage;
        string etapeNotee;

        // ───── Chez lui ─────

        // Le début, et après un K.O. : le convoi devant la barrière, la rampe vers elle ; John à pied, à côté de sa portière. Ce qu'il a dans la remorque y reste.
        IEnumerator PreparerBoucle()
        {
            EnCours = Moment.Preparation;
            enDepart = monte = false;
            Bloquer(true);
            ecran.Noir(true, 0.35f);
            while (!ecran.ToutNoir) yield return null;

            RangerLaLivraison();
            EmbaucherPourLEssai();
            Equipe ??= EquipeLivraison.Charger();
            Equipe.EnleverLesMorts();
            Equipe.Synchroniser(out _);
            Equipe.Choisir();
            aRecomposer = false;
            Photographier();
            vie.Remettre();
            remorque.AUnPnj = false;
            remorque.PorteParPnj(false);
            Piste.Effacer();
            yield return GarerDevantLePaturage();
            Equiper();
            appeles = sansBetes = false;
            if (AvecHomme) yield return PrendreSonHomme();
            for (int i = 0; i < nombreEscorte; i++) yield return GarerUneVoiture(i);
            yield return new WaitForSeconds(0.4f);   // (tout se pose au sol)
            Bloquer(false);
            var v = pickUp.transform;
            if (placeJohn) EssaiNegociation.PlacerJohn(placeJohn.position, placeJohn.forward);
            else EssaiNegociation.PlacerJohn(v.position - v.right * 3f + Vector3.up * 0.1f, v.right);
            EnCours = Moment.Ranch;
            ecran.Noir(false, 0.7f);
            Noter($"===== AU RANCH, {(AvecHomme ? "AVEC UNE ARME ET UN HOMME DE MAIN" : AvecArme ? "AVEC UNE ARME" : "SANS ARME")} ; escorte : {Placement} : {remorque.NombreBetes} bête(s) dans la remorque =====");
        }

        // K.O. : les bêtes que les Hill ont laissées sont rendues au pâturage, la remorque est vide : rien ne repart sans une nouvelle vente.
        void RendreAuPaturage(List<Bovin> betes)
        {
            var paturage = EssaiNegociation.Instance ? EssaiNegociation.Instance.Paturage : null;
            if (!paturage) return;
            foreach (var b in betes)
            {
                remorque.Liberer(b);
                Vector3 p = paturage.PointAleatoire();
                p.y = TerrainJeu.SolOuRoute(p, p.y + 1f, null);
                b.DescendreLibre(p);
            }
        }

        // La place validée pour charger à pied (EssaiNegociation.PreparerBoucle) : droit devant la barrière, la rampe à 7 m.
        IEnumerator GarerDevantLePaturage()
        {
            var paturage = EssaiNegociation.Instance ? EssaiNegociation.Instance.Paturage : null;
            Barriere barriere = null;
            if (paturage) foreach (var b in paturage.Barrieres) if (b && (!barriere || b.Milieu.z > barriere.Milieu.z)) barriere = b;   // (celle de la route)
            if (!barriere || placeJohn) { RamenerLeConvoi(depart.position, depart.rotation); yield break; }
            Vector3 cap = barriere.VersLExterieur(paturage.transform.position), pied = barriere.Milieu + cap * 7f;
            RamenerLeConvoi(pied + cap * 12f, Quaternion.LookRotation(cap));
            yield return null;
            yield return null;
            RamenerLeConvoi(pickUp.transform.position + Plat(pied - remorque.PiedDeRampe), Quaternion.LookRotation(cap));
        }

        // ───── Ses salariés ─────

        [Tooltip("Pour l'essai : ceux qui travaillent déjà pour lui au début.")]
        [SerializeField] Employe[] salariesDeLEssai;
        bool embauches;
        void EmbaucherPourLEssai()
        {
            if (embauches || salariesDeLEssai == null) return;
            embauches = true;
            foreach (var e in salariesDeLEssai) if (e && !e.Recrute && !e.Mort) e.DejaEmbauche(60f);
        }

        Coroutine photos;
        void Photographier()
        {
            if (photos != null) StopCoroutine(photos);
            photos = StartCoroutine(PhotosHommes.Prendre(modeleGuet, Equipe.Hommes));
        }

        // Embauché, renvoyé, démissionnaire : la page et les voitures suivent.
        float prochainAppel;
        public void SuivreLesSalaries()
        {
            prochainAppel = Time.time + 1f;
            if (Equipe == null || !Equipe.Synchroniser(out bool convoi)) return;
            if (convoi) { Equipe.Choisir(); aRecomposer = true; }
            Photographier();
        }

        // QUI MONTE, QUI DESCEND (2026-12-29, Benjamin : « quand je fais c'est prêt, il faut que tous les employés se mettent dans la voiture ») : son équipe choisie au
        // PC, ou une bête dans la remorque, et ils y sont tous, tout de suite ; rentrés, ils descendent et reprennent leurs tâches ; la même équipe repart à la prochaine.
        // Par où il descend, là où est sa voiture maintenant (le convoi a pu se reformer).
        Vector3 Portiere(EquipeLivraison.Homme h)
        {
            var voiture = h.place == EquipeLivraison.Place.ACoteDeToi ? null : escorte.Find(v => v && v.Devant == EquipeLivraison.EstDevant(h.place));
            return voiture ? voiture.ParOuMonter(EquipeLivraison.AuVolant(h.place)) : PassagerVehicule.Dehors(pickUp);
        }

        bool appeles, sansBetes;
        bool BetesAvecLui => remorque.Accrochee && remorque.Tireur == pickUp && remorque.NombreBetes > 0;
        // Il part, ou il est parti, avec ses hommes et sans bêtes : ses voitures démarrent quand il passe (VoitureDEscorte.Attendre).
        public bool AvecSesHommes => boucle && appeles && !enDepart && !BetesAvecLui && (EnCours == Moment.Ranch || (EnCours == Moment.Gagnee && sansBetes));
        const float LoinDuRanch = 10f;   // m, en plus de rayonRanch : au bord, il ne part pas et ne rentre pas sans arrêt

        float prochainDepart;
        void SuivreLesDeparts()
        {
            if (EnCours == Moment.Ranch && remorque.NombreBetes > 0) appeles = true;
            if (Time.time < prochainDepart || PageLivraison.Ouverte) return;
            prochainDepart = Time.time + 0.25f;
            foreach (var h in Equipe.Hommes)
            {
                var e = h.employe;
                if (!e || h.mort) continue;
                bool aCote = h.place == EquipeLivraison.Place.ACoteDeToi, devant = EquipeLivraison.EstDevant(h.place);
                if (aCote ? !AvecHomme : !AvecArme || !Equipe.Existe(h.place) || !Equipe.Part(devant)) { e.RentrerDeLivraison(); continue; }
                var voiture = aCote ? null : escorte.Find(v => v && v.Devant == devant);
                if (!h.corps || (!aCote && !voiture)) continue;   // (le convoi se reforme)
                bool la = aCote ? PresDuRanch(pickUp.transform.position) : voiture.Garee;
                if (e.EnLivraison)
                {
                    if (EnCours == Moment.Ranch && !appeles && la && (!aCote || Mathf.Abs(pickUp.Vitesse) < 0.5f)) { CorpsCache.Cacher(h.corps); e.RentrerDeLivraison(Portiere(h)); }
                    else CorpsCache.Montrer(h.corps);
                }
                // (à côté de lui : seulement s'il l'a appelé ; il peut partir seul)
                else if (appeles || (!la && !aCote)) { Noter($"{e.Nom} lâche tout ({e.Activite}) : il est dans la voiture"); e.PartirEnLivraison(); CorpsCache.Montrer(h.corps); }
            }
        }

        IEnumerator PrendreSonHomme()
        {
            if (sonHomme) Destroy(sonHomme.gameObject);
            sonHomme = HommeDeJohn.Creer(this, modeleGuet.Hommes[1]);
            yield return null;   // (son Start d'abord)
            if (!sonHomme) yield break;
            sonHomme.Traversable();
            sonHomme.Asseoir();
        }

        // ───── Chaque image ─────

        void SuivreLaBoucle()
        {
            NoterLEtape();
            if (Time.time >= prochainAppel && !PageLivraison.Montree) SuivreLesSalaries();
            SuivreLesDeparts();
            if (EnCours == Moment.Ranch || EnCours == Moment.Gagnee)
            {
                remorque.AUnPnj = false;
                if (remorqueEcran && remorque.NombreBetes == 0) Destroy(remorqueEcran.gameObject);
                if (!enDepart) { RetirerLesHillPasVus(); EntretenirLEscorte(); }
            }
            switch (EnCours)
            {
                case Moment.Ranch:
                    if (enDepart) break;
                    if (aRecomposer && PersonneNeLesVoit) { StartCoroutine(Recomposer()); break; }
                    // (son homme est mort, et personne n'a pris sa place)
                    if (!AvecHomme && sonHomme && !AuVolant && PasVu(sonHomme.transform.position)) { Destroy(sonHomme.gameObject); sonHomme = null; hommes.Oublier(); }
                    // blessé ou laissé en route la fois d'avant : il est de nouveau là, soigné, sans que John le voie apparaître
                    if (AvecHomme && !AuVolant && ManqueSonHomme && PasVu(pickUp.transform.position)) { StartCoroutine(RemplacerSonHomme()); break; }
                    // (les Hill d'avant sont partis ; s'il en reste un sous ses yeux, on attend qu'il quitte le ranch)
                    if (AvecSesHommes && AuVolant && Plat(pickUp.transform.position - carte.Ranch).magnitude > rayonRanch + LoinDuRanch)
                    {
                        EnCours = Moment.Gagnee;
                        sansBetes = true;
                        Noter($"PARTI SANS BÊTES : {(AvecHomme ? "un homme à côté de lui, " : "")}{Placement}");
                        break;
                    }
                    if (Charge && (groupes.Count == 0 || !PresDuRanch(pickUp.transform.position))) StartCoroutine(PartirEnLivraison());
                    break;
                case Moment.Route:
                    bool chezLui = PresDuRanch(pickUp.transform.position);
                    remorque.AUnPnj = !chezLui;   // (rien à charger ni à décharger sur la route)
                    // rentré sans livrer, ou tout redescendu : ceux qui le suivaient ont renoncé, on repart de zéro
                    if (chezLui && !AuCombat && (remorque.NombreBetes == 0 || groupes.Exists(g => g && g.ARenonce))) RevenirAuRanch("rentré sans livrer");
                    break;
                case Moment.Gagnee:
                    if (PresDuRanch(pickUp.transform.position) || PresDuRanch(Joueur.transform.position)) RevenirAuRanch(sansBetes ? "rentré avec ses hommes" : "rentré de la ville");
                    break;
            }
        }

        bool Charge => AuVolant && remorque.Accrochee && remorque.Tireur == pickUp && remorque.NombreBetes > 0 && !remorque.EnDescente;
        bool ManqueSonHomme => !Allie || Allie.AuSol || sonHomme.Blesse || (!Allie.Assis && Plat(Allie.transform.position - pickUp.transform.position).magnitude > 60f);
        bool AuCombat => sortie || HommesQuiFrappent > 0;

        void RevenirAuRanch(string pourquoi)
        {
            EnCours = Moment.Ranch;
            Degats.Actif = chocs.Actif = false;
            appeles = sansBetes = false;
            remorque.AUnPnj = false;
            Noter($"AU RANCH : {pourquoi} ({remorque.NombreBetes} bête(s) dans la remorque)");
            // (un mort, ou il a choisi autre chose pendant la livraison : le convoi se reforme dès qu'il ne le voit plus)
            if (Equipe.EnleverLesMorts()) aRecomposer = true;
            Equipe.Choisir();
            AvecHomme = AvecArme && HommeVoulu;
            if (AvecArme && (nombreEscorte != Mathf.Clamp(EscorteVoulue, 0, 2) || (nombreEscorte > 0 && escorteDevant != DevantVoulu))) aRecomposer = true;
        }

        IEnumerator RemplacerSonHomme()
        {
            enDepart = true;
            yield return PrendreSonHomme();
            enDepart = false;
            Noter("son homme attend dans le pick-up");
        }

        // ───── Il part livrer ─────

        // Rien ne s'arrête, pas d'écran noir : il est encore chez lui, derrière les haies, quand les Hill se placent sur les routes.
        IEnumerator PartirEnLivraison()
        {
            enDepart = true;
            if (aRecomposer) { yield return Recomposer(); enDepart = true; }
            foreach (var g in groupes) if (g) g.Retirer();
            groupes.Clear();
            hommes.Oublier();
            quiBarre = null;
            dernierCarrefour = -1;
            // le jeu regarde ce qu'il a au moment de partir
            AvecArme = SonPistolet();
            AvecHomme = AvecArme && HommeVoulu;
            if (AvecHomme && ManqueSonHomme) yield return PrendreSonHomme();
            NoterLeChargement();
            Degats.Preparer(reglages, pareChocs);
            var tournees = new List<(GuetHill groupe, CarteLivraison.Poste poste)>();
            if (!premiereTranquille || dejaParti)
            {
                var placer = PlacerLesHill(tournees);
                while (placer.MoveNext()) yield return placer.Current;
            }
            dejaParti = true;
            if (sonHomme) sonHomme.Traversable();   // (les nouveaux pick-up aussi)
            foreach (var e in escorte) if (e) e.Traversables();
            if (remorqueEcran) Destroy(remorqueEcran.gameObject);
            remorqueEcran = EcranRemorque.Creer(Degats);
            Piste.Effacer();
            yield return new WaitForSeconds(0.4f);
            LancerLesTournees(tournees);
            Degats.Actif = chocs.Actif = true;
            EnCours = Moment.Route;
            enDepart = false;
            Noter($"DÉPART {(AvecHomme ? "AVEC UNE ARME ET UN HOMME DE MAIN" : AvecArme ? "AVEC UNE ARME" : "SANS ARME")} ; escorte : {Placement} : {remorque.NombreBetes} bêtes, {groupes.Count} pick-up des Hill");
        }

        // Ce qu'il y a dans la remorque en ce moment (il a pu charger encore après le départ).
        void NoterLeChargement()
        {
            chargees.Clear();
            foreach (var b in remorque.Betes) if (b) chargees.Add(new Chargee { bovin = b, taureau = b.SexeBete == Bovin.Sexe.Taureau });
        }

        // ───── Ses hommes en voiture ─────

        // Une voiture neuve, à sa place à la sortie du ranch.
        IEnumerator GarerUneVoiture(int rang)
        {
            var e = VoitureDEscorte.Creer(this, modeleGuet, rang, EstDevant(rang));
            escorte.Add(e);
            yield return null;   // (leurs Start d'abord)
            if (!e) yield break;
            e.Embarquer();
            chocs.Escorte.Add(e.Pilote);
            hommes.Oublier();
        }

        void RetirerLaVoiture(VoitureDEscorte e)
        {
            escorte.Remove(e);
            chocs.Escorte.Remove(e.Pilote);
            e.Retirer();
            hommes.Oublier();
        }

        // Celles qui sont perdues, ou plus au complet : une autre l'attend au ranch, sans qu'il voie l'échange.
        float prochainEntretien;
        void EntretenirLEscorte()
        {
            if (Time.time < prochainEntretien) return;
            prochainEntretien = Time.time + 0.5f;
            for (int i = 0; i < nombreEscorte; i++)
            {
                var e = escorte.Find(v => v && v.Rang == i);
                if (e && (e.Prete || e.AvecLui)) continue;
                if (aRecomposer || !Equipe.Part(EstDevant(i)) || Equipe.UnMort(EstDevant(i))) continue;   // (plus de conducteur ; un mort : RevenirAuRanch)
                VoitureDEscorte.Depart(this, i, EstDevant(i), out var place, out _);
                if (!PasVu(place) || Plat(Joueur.transform.position - place).magnitude < 12f || Plat(pickUp.transform.position - place).magnitude < 12f || Plat(remorque.transform.position - place).magnitude < 12f) continue;
                if (e && (e.Visible(PasVu) || Plat(e.PickUp.transform.position - Joueur.transform.position).magnitude < 12f)) continue;
                if (e) RetirerLaVoiture(e);
                StartCoroutine(GarerUneVoiture(i));
                Noter($"une voiture de ses hommes attend au ranch ({(EstDevant(i) ? "devant" : "derrière")})");
                return;   // (une à la fois)
            }
        }

        // Il choisit qui vient avec lui, avant de partir : à côté de lui, devant, derrière. Au ranch : tout de suite ; en livraison : pour la prochaine.
        public void Composer(bool homme, bool devant, bool derriere)
        {
            Equipe.Composer(homme, devant, derriere);
            AppliquerLEquipe();
        }

        // L'équipe a changé (le PC se ferme). Il a déjà fait quelques mètres avec ses bêtes, mais il est encore chez lui, à pied : la livraison n'a pas commencé.
        bool aRecomposer;
        public void AppliquerLEquipe()
        {
            Equipe.Choisir();
            Equipe.Sauver();
            if (boucle && EnCours == Moment.Route && !AuVolant && !AuCombat && PresDuRanch(Joueur.transform.position) && PresDuRanch(pickUp.transform.position)) RevenirAuRanch("il prépare sa livraison au PC");
            AppelerLEquipe();
            if (PeutComposer) StartCoroutine(Recomposer());
            else aRecomposer = true;
        }

        // « C'est prêt » (2026-12-29, Benjamin : « assigner quelqu'un d'un pâturage à une place à un véhicule et qui quitte son pâturage et après il fait la
        // livraison ») : tous ceux qui ont un siège y sont tout de suite (SuivreLesDeparts).
        public void AppelerLEquipe()
        {
            appeles = true;
            if (EnCours == Moment.Ranch) Piste.Effacer();   // (les traces de son retour les emmèneraient à l'envers)
            prochainDepart = 0f;
            foreach (var h in Equipe.Hommes) if (h.employe && Equipe.Existe(h.place)) Noter($"équipe : {h.nom}, {h.place} ; en ce moment : {h.employe.Activite}");
        }

        // « C'EST PRÊT » : UN PETIT ÉCRAN NOIR, ET IL EST AU VOLANT (2026-12-29, Benjamin : « un petit écran noir où ensuite il réapparaît dans sa voiture, pour que
        // comme ça c'est rapide et qu'on comprenne »). Le convoi se forme pendant le noir. Il mène une bête ou pousse une brouette : non.
        bool monte;
        public void MonterPourPartir()
        {
            if (!boucle || monte || AuCombat || mains.Vehicule || mains.Monture || mains.Brouette || mains.BeteMenee) return;
            if ((EnCours != Moment.Ranch && EnCours != Moment.Route) || !PresDuRanch(pickUp.transform.position)) return;
            StartCoroutine(Monter());
        }

        IEnumerator Monter()
        {
            monte = true;
            ecran.Noir(true, 0.15f);
            yield return null;   // (le PC finit de se fermer)
            Bloquer(true);
            while (!ecran.ToutNoir) yield return null;
            float limite = Time.time + 4f;
            while (enDepart && Time.time < limite) yield return null;
            if (aRecomposer && !enDepart && EnCours == Moment.Ranch) yield return Recomposer();
            foreach (var p in Portieres()) p.Fermer();
            AuVolantMaintenant();
            yield return new WaitForSeconds(0.4f);   // (ils sont assis, la caméra est en place)
            Bloquer(false);
            ecran.Noir(false, 0.5f);
            monte = false;
            Noter("« C'est prêt » : John est au volant");
        }

        bool PersonneNeLesVoit
        {
            get
            {
                if (AuVolant || !PasVu(pickUp.transform.position)) return false;
                foreach (var e in escorte) if (e && (e.AvecLui || e.Visible(PasVu))) return false;
                return true;
            }
        }
        public bool PeutComposer => boucle && EnCours == Moment.Ranch && !enDepart;

        IEnumerator Recomposer()
        {
            enDepart = true;
            aRecomposer = false;
            foreach (var e in new List<VoitureDEscorte>(escorte)) if (e) RetirerLaVoiture(e);
            AvecArme = SonPistolet();
            AvecHomme = AvecArme && HommeVoulu;
            LireLEscorte();
            var a = Equipe.A(EquipeLivraison.Place.ACoteDeToi);
            if (sonHomme && (!AvecHomme || sonHomme.Fiche != a || sonHomme.SansArme == a.arme)) { Destroy(sonHomme.gameObject); sonHomme = null; }
            if (AvecHomme && ManqueSonHomme) yield return PrendreSonHomme();
            for (int i = 0; i < nombreEscorte; i++) yield return GarerUneVoiture(i);
            hommes.Oublier();
            enDepart = false;
            Noter($"sa livraison : {(AvecHomme ? "un homme à côté de lui, " : "")}{Placement}");
        }

        // ───── Les Hill s'en vont ─────

        // Il ne regarde pas par là, ou quelque chose le cache.
        public bool PasVu(Vector3 p)
        {
            var oeil = mains.CameraJoueur;
            bool dansSonDos = Vector3.Dot(oeil.forward, (p - oeil.position).normalized) < 0.2f;
            if (dansSonDos && (!AuVolant || Plat(p - oeil.position).magnitude > DansLesRetroviseurs)) return true;
            return !SousSesYeux(p, DisparaitDeLoin);
        }
        const float DansLesRetroviseurs = 120f, DisparaitDeLoin = 320f;   // m

        // La livraison est finie : ceux qui sont encore sur les routes n'ont plus rien à y faire.
        public bool Finie => EnCours == Moment.Gagnee || EnCours == Moment.Ranch;

        void RetirerLesHillPasVus()
        {
            if (Time.time < prochainMenage) return;
            prochainMenage = Time.time + 0.5f;
            bool parti = false;
            for (int i = groupes.Count - 1; i >= 0; i--)
            {
                var g = groupes[i];
                if (g)
                {
                    // (la distance d'ici, pas celle qu'il a retenue : arrêté, il ne la mesure plus, et ne partait jamais)
                    if (Plat(g.PickUp.transform.position - Joueur.transform.position).magnitude < 40f || !PasVu(g.PickUp.transform.position)) continue;
                    bool vu = false;
                    foreach (var h in g.Hommes) if (h && !h.Assis && (Plat(h.transform.position - Joueur.transform.position).magnitude < 25f || !PasVu(h.transform.position))) vu = true;
                    if (vu) continue;
                    g.Retirer();
                }
                groupes.RemoveAt(i);
                parti = true;
            }
            if (parti) hommes.Oublier();
        }

        // ───── La fenêtre d'essai ─────

        // Où il en est, en clair.
        public string EtapeBoucle
        {
            get
            {
                var essai = EssaiNegociation.Instance;
                var c = essai ? essai.Commercant : null;
                if (!c) return "";
                int n = remorque.NombreBetes;
                string dedans = n > 0 ? $" ({n} dans la remorque)" : "";
                if (EnCours == Moment.Route) return $"4. Amène tes bêtes à l'abattoir{dedans}";
                if (c.ALivrer == null) return $"1. Va négocier avec {c.Nom}, en ville, au bout de la carte{dedans}";
                if (c.CompteBon) return $"6. Va te faire payer par {c.Nom}";
                if (EnCours == Moment.Gagnee && n > 0) return $"5. Décharge à l'abattoir : recule au quai, ouvre la porte, bouton rouge{dedans}";
                if (EnCours == Moment.Gagnee && c.Comptees >= c.ALivrer.offre.nombre) return "5. L'abattoir compte tes bêtes";
                return n > 0 && n >= Mathf.Min(remorque.PlacesBetes, c.Reste) ? $"3. C'est chargé : ferme la porte et prends le volant{dedans}"
                    : $"2. Charge tes bêtes au pâturage : encore {c.Reste} à livrer, {remorque.PlacesBetes} places{dedans}";
            }
        }

        // Au journal, à chaque nouvelle étape : combien de temps dure chacune.
        void NoterLEtape()
        {
            string e = EtapeBoucle;
            if (e.Length == 0 || (etapeNotee != null && etapeNotee[0] == e[0])) return;
            etapeNotee = e;
            Noter("ÉTAPE " + e + (Temps.Horloge ? $" ; il est {Temps.Horloge.HeureAffichee}, il a {Argent.Solde} $" : ""));
        }

        // Tout de suite une commande de 4 bêtes, sans aller en ville.
        public void EssaiCommandePrete()
        {
            var essai = EssaiNegociation.Instance;
            if (EnCours != Moment.Ranch || !essai) return;
            essai.Commercant.EssaiVente(4, 1000);
        }

        // Tout de suite les bêtes qu'il faut, dans la remorque.
        public void EssaiCharger()
        {
            if (EnCours == Moment.Ranch && !enDepart && EssaiNegociation.Instance) EssaiNegociation.Instance.RemplirRemorque();
        }
    }
}
