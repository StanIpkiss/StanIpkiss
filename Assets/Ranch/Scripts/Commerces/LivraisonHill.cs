using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Ranch
{
    // LES HILL LIVRENT UN COMMERÇANT, EN VRAI (2026-12-18, Benjamin : « un bouton pour voir comment les Hill livrent… je vois les bêtes livrées…
    // que ça change le magasin… que ça se voie visuellement » ; déroulé validé : « ok ça me va » ; Docs/NegociationBoucherie.md « La vitrine »).
    // Les pièces du vol de bêtes (prefab VolDesHill : leur pick-up, leur remorque, deux hommes ; Docs/VolDeBetes.md) :
    //  1. leur pick-up et sa remorque arrivent par la rue, entrent dans l'allée du quai et RECULENT jusqu'au quai (2026-12-18, Benjamin : « qu'il
    //     les gare sur l'allée et pas sur la route ») ;
    //     (2026-12-21) le quai est pris : ils ne restent pas sur la route, ils se garent sur le bas-côté (PlaceBasCote) jusqu'à ce qu'il se libère ;
    //     en reculant, ils regardent derrière : ils s'arrêtent, et si c'est le joueur qui bloque, le passager vient le lui dire (Agacement) ;
    //  2. le passager descend, va à l'arrière, fait descendre la rampe : les bêtes sortent une par une, droit dans l'enclos ; il la referme ;
    //  3. le boucher, dans sa boutique, EMBALLE leur viande sur la table derrière son comptoir, puis la met en rayon (VitrineBoucherie ;
    //     Benjamin : « derrière son rayon, ils viennent emballer… et les mettre en rayon, mais pas devant le pâturage ») ; les bêtes s'en vont
    //     dès que le joueur ne les regarde plus ;
    //  4. l'homme remonte, le pick-up repart par l'allée jusqu'au bout de la rue, retiré dès que le joueur ne le voit plus.
    // La nuit (le joueur dort), le passage des Hill reste d'un coup : on ne voit que le résultat au matin.
    // PAS SAUVÉ (prototype) : une livraison en cours ne reprend pas au chargement.
    public class LivraisonHill : MonoBehaviour
    {
        [SerializeField] VitrineBoucherie vitrine;
        [SerializeField] EnclosVente enclos;
        [Tooltip("Leur pick-up, sa remorque et leurs deux hommes (le prefab du vol de bêtes).")]
        [SerializeField] GameObject modeleHill;
        [Tooltip("La bête qu'ils livrent.")]
        [SerializeField] Bovin modeleBete;
        [Tooltip("Où ils apparaissent (le bout de la rue, hors de vue), tournés vers la boutique.")]
        [SerializeField] Transform naissance;
        [Tooltip("Le chemin du pick-up : la rue, puis l'allée du quai, le nez vers son bout (il recule ensuite jusqu'au quai).")]
        [SerializeField] Transform[] arrivee = new Transform[0];
        [Tooltip("Le chemin pour repartir (jusqu'à l'autre bout de la rue).")]
        [SerializeField] Transform[] depart = new Transform[0];
        [Tooltip("Combien de bêtes (au plus les places de leur remorque).")]
        [Min(1)] [SerializeField] int betes = 4;
        [Tooltip("La remorque de cette livraison, à la place de celle du vol de bêtes (2 places). Vide : la leur.")]
        [SerializeField] GameObject modeleRemorque;
        [Tooltip("Leur allure (m/s).")]
        [Min(2f)] [SerializeField] float vitesse = 8f;

        [Tooltip("Le quai est pris : ils attendent leur tour tant de secondes, puis repartent sans livrer.")]
        [Min(5f)] [SerializeField] float patience = 90f;

        [Tooltip("La chaussée : quand le quai est pris, ils se garent à côté, jamais dessus.")]
        [SerializeField] Renderer chaussee;

        int aLivrer;
        public bool EnCours { get; private set; }
        public string Etape { get; private set; } = "";
        public QuaiLivraison Quai => enclos ? enclos.GetComponentInChildren<QuaiLivraison>() : null;
        public Transform Suivi { get; private set; }   // ce que la caméra de l'essai regarde

        public static LivraisonHill De(VitrineBoucherie v)
        {
            foreach (var l in FindObjectsByType<LivraisonHill>(FindObjectsSortMode.None)) if (l.vitrine == v) return l;
            return null;
        }

        // Une de leurs livraisons est déjà en route vers cet enclos (deux commerçants au même abattoir : l'une après l'autre).
        public static bool EnRouteVers(EnclosVente e)
        {
            foreach (var l in FindObjectsByType<LivraisonHill>(FindObjectsSortMode.None)) if (l.EnCours && l.enclos == e) return true;
            return false;
        }

        void Dire(string quoi)
        {
            Etape = quoi;
            NegociationCommercant.Noter($"LIVRAISON DES HILL : {quoi}");
        }

        // « combien » de bêtes (0 : toutes leurs places).
        public bool Lancer(int combien = 0)
        {
            if (EnCours) return false;
            aLivrer = combien > 0 ? Mathf.Min(combien, betes) : betes;
            if (!modeleHill || !modeleBete || !naissance || !vitrine || !enclos) { Debug.LogWarning("Ranch : la livraison des Hill n'est pas branchée (modèle, bête, vitrine ou enclos)."); return false; }
            StartCoroutine(Derouler());
            return true;
        }

        IEnumerator Derouler()
        {
            EnCours = true;
            var objet = Instantiate(modeleHill, naissance.position, naissance.rotation);
            objet.name = "Livraison des Hill";
            var vol = objet.GetComponent<VolDeBetes>();
            var pickUp = vol ? vol.PickUp : null;
            var homme = vol ? vol.Guetteur : null;
            if (!pickUp || !homme) { Debug.LogWarning("Ranch : le prefab des Hill n'a pas de pick-up ou d'homme."); Destroy(objet); EnCours = false; yield break; }
            Suivi = pickUp.transform;
            // ils s'installent (VolDeBetes.Start : la remorque attelée, les deux assis)
            for (float limite = Time.time + 6f; Time.time < limite && !(homme.Assis && vol.Chargeur.Assis);) yield return null;
            var remorque = pickUp.GetComponentInChildren<Remorque>();
            if (!remorque) { Debug.LogWarning("Ranch : le pick-up des Hill n'a pas de remorque."); vol.Retirer(); EnCours = false; yield break; }

            remorque = ChangerDeRemorque(pickUp, remorque);

            // les bêtes dans la remorque
            var chargees = new List<Bovin>();
            int n = Mathf.Min(aLivrer, remorque.PlacesBetes);
            for (int i = 0; i < n; i++)
            {
                var bete = Instantiate(modeleBete, remorque.PlaceBete(i).position, remorque.PlaceBete(i).rotation);
                bete.PreparerPourPnj();
                bete.name = $"Bête des Hill {i + 1}";
                chargees.Add(bete);
            }
            yield return null;
            yield return null;   // (leur Start passé : elles se croient au pâturage le plus proche)
            foreach (var b in chargees) if (b) remorque.ChargerParPnj(b);
            remorque.AUnPnj = true;
            Dire($"leur pick-up arrive avec {remorque.NombreBetes} bête(s)");

            // 1. jusqu'au bout de l'allée du quai, le nez vers le bout (2026-12-18, Benjamin : « qu'il les gare sur l'allée et pas sur la route »)
            var pilote = PiloteTrajet.De(pickUp);
            pilote.Habile = true;
            pilote.Noter = quoi => NegociationCommercant.Noter($"LIVRAISON DES HILL : {quoi}");
            // le joueur les bloque : le passager descend et va le voir
            var blocage = EquipageBloque.Sur(pickUp);
            blocage.Noter = Dire;
            blocage.Arrete = () => pilote.Coince;
            blocage.Descendre = () =>
            {
                if (!homme.Assis) return null;
                homme.SeLever(Portiere(pickUp, 1f), pickUp.transform.right);
                return homme.transform;
            };
            blocage.Remonter = _ => Rentrer(homme, homme, pickUp);
            // ils s'en vont sans livrer : le quai resté pris, le joueur qui ne bouge pas, ou leur homme à terre
            IEnumerator RepartirSansLivrer(IEnumerable<Vector3> chemin2, string pourquoi)
            {
                Dire($"{pourquoi} : ils repartent sans livrer");
                blocage.Arriere = null;
                blocage.Arrete = () => pilote.Coince;
                // (arrêtés en plein recul : les étapes déjà derrière eux, ou trop serrées pour tourner, sont passées)
                pilote.Manoeuvre = true;
                pilote.Aller(chemin2.SkipWhile(p => Vector3.Dot(p - pickUp.transform.position, pickUp.transform.forward) < 2f), vitesse + 2f);
                yield return Rouler(pilote, blocage, 120f);
                yield return Partir(vol, pickUp, blocage, chargees);
            }
            var chemin = new List<Vector3>(Points(arrivee));
            if (chemin.Count < 3) { Debug.LogWarning("Ranch : le trajet des Hill n'a pas assez d'étapes."); yield return Partir(vol, pickUp, blocage, chargees); yield break; }
            // (2026-12-21, Benjamin : « imagine que je vais en même temps que les Hill », puis « qu'ils se garent pour ne pas gêner ») tant qu'ils sont sur la
            // rue, ils regardent si le quai est pris : si oui, ils se garent sur le bas-côté, et reprennent leur route quand il est libre
            const int virage = 2;   // l'étape où ils quittent la rue
            Vector3 rue = Vector3.ProjectOnPlane(chemin[virage] - chemin[virage - 1], Vector3.up).normalized;
            bool gare = false;
            float regard = 0f, refusNote = 0f;
            pilote.Aller(chemin, vitesse);
            for (float t = 0f; !pilote.Arrive && t < 120f;)
            {
                yield return null;
                if (blocage.EnCours) continue;
                t += Time.deltaTime * (pilote.AttendQuelquun ? 0.25f : 1f);
                float avantVirage = Vector3.Dot(chemin[virage] - pickUp.transform.position, rue);
                if (gare || blocage.Battu || avantVirage < 12f || Time.time < regard) continue;
                regard = Time.time + 0.3f;
                if (!QuaiPris(remorque, pickUp, chemin, virage)) continue;
                var place = PlaceBasCote.Chercher(pickUp, chemin[virage - 1], chemin[virage], chaussee);
                if (place == null)
                {
                    if (Time.time > refusNote) { refusNote = Time.time + 3f; NegociationCommercant.Noter($"LIVRAISON DES HILL : le quai est pris, pas de place pour se garer ({PlaceBasCote.Refus})"); }
                    // (trop près du virage, nulle part où attendre : ils ne s'arrêtent pas au milieu de la rue, ils continuent tout droit)
                    if (avantVirage > 22f) continue;
                    yield return RepartirSansLivrer(Points(depart).Skip(Mathf.Max(0, depart.Length - 2)), "le quai est pris et il n'y a nulle part où attendre");
                    yield break;
                }
                gare = true;
                Dire($"le quai est pris : ils se garent sur le bas-côté, en ({place.Centre.x:0};{place.Centre.z:0.0}) ({PlaceBasCote.Taille(pickUp)})");
                pilote.Aller(place.Entree, vitesse);
                yield return Rouler(pilote, blocage, 60f);
                Vector3 ici = pickUp.transform.position;
                Dire($"garés en ({ici.x:0};{ici.z:0.0}), {(PlaceBasCote.HorsDeLaRoute(pickUp, chaussee) ? "hors de la route" : $"PAS tout à fait hors de la route ({pilote.Etat})")} : ils attendent leur tour");
                // (le joueur a fini de décharger et reste là : l'un d'eux vient lui dire de bouger sa remorque)
                float attente = 0f, garde = 0f, libre = 0f;
                Vector3 ouEtaitIl = Vector3.zero;
                while (libre < 2f && attente < patience && !blocage.Battu)
                {
                    yield return new WaitForSeconds(0.5f);
                    if (blocage.EnCours) continue;
                    bool pris = QuaiPris(remorque, pickUp, chemin, virage);
                    libre = pris ? 0f : libre + 0.5f;
                    if (!pris || Decharge(remorque)) { garde = 0f; continue; }   // (ses bêtes descendent : ils patientent sans compter)
                    attente += 0.5f;
                    // (il est en train de partir : on ne va pas l'embêter ; 2026-12-21, Benjamin : « elle va pas venir à chaque fois »)
                    Vector3 lui = SaRemorque(remorque);
                    bool sEnVa = (lui - ouEtaitIl).sqrMagnitude > 0.01f;
                    ouEtaitIl = lui;
                    garde = !sEnVa && QuaiGardePourRien(remorque, pickUp, chemin, virage) ? garde + 0.5f : 0f;
                    if (garde < 15f || Agacement.Loin(pickUp.transform.position) > 60f) continue;
                    garde = 0f;
                    blocage.Reagir(() => QuaiGardePourRien(remorque, pickUp, chemin, virage), () => true, 65f);
                }
                while (blocage.EnCours) yield return null;
                if (blocage.Battu || QuaiPris(remorque, pickUp, chemin, virage))
                {
                    // (Benjamin : « ils finissent par repartir ») par la rue, leurs bêtes avec eux : rien n'est livré, ils reviendront à leur prochain jour
                    yield return RepartirSansLivrer(place.Sortie.Concat(Points(depart).Skip(Mathf.Max(0, depart.Length - 2))), blocage.Battu ? "leur homme est à terre" : "le quai est toujours pris");
                    yield break;
                }
                Dire("le quai est libre : ils repartent du bas-côté pour livrer");
                pilote.Aller(place.Sortie.Concat(chemin.Skip(virage)), vitesse);
                t = 0f;
            }
            while (blocage.EnCours) yield return null;
            while (Mathf.Abs(pickUp.Vitesse) > 0.2f) yield return null;
            // 2. il recule la remorque jusqu'au quai
            var quai = enclos.GetComponentInChildren<QuaiLivraison>();
            if (quai && !blocage.Battu)
            {
                Dire("il recule la remorque dans l'allée, jusqu'au quai");
                var recul = new Recul(remorque, quai);
                pickUp.Pilote = recul;
                blocage.Arriere = remorque.transform;
                blocage.Arrete = () => recul.Attend;
                float bloque = 0f;
                for (float t = 0f; !recul.Arrive && t < 40f && bloque < patience && !blocage.Battu;)
                {
                    if (!blocage.EnCours) { if (recul.Attend) bloque += Time.deltaTime; else t += Time.deltaTime; }
                    yield return null;
                }
                blocage.Arrete = null;
                while (blocage.EnCours) yield return null;
                pickUp.Pilote = null;
                Dire(recul.Arrive ? "la remorque est à quai" : $"pas tout à fait à quai (encore {recul.Reste:0.0} m){(recul.Attend ? $", bloqués par « {recul.Obstacle} »" : "")}");
                if (recul.Attend && !recul.Arrive) { yield return RepartirSansLivrer(Points(depart), "la place derrière eux est prise"); yield break; }
            }
            while (Mathf.Abs(pickUp.Vitesse) > 0.2f) yield return null;
            if (blocage.Battu) { yield return RepartirSansLivrer(Points(depart), "leur homme est à terre"); yield break; }

            // 3. (2026-12-21, Benjamin : « la personne qui livre les bêtes, il faudrait qu'elle descende et qu'elle fasse baisser la remorque ») le passager
            //    descend, va à l'arrière, fait descendre la rampe ; les bêtes sortent une par une, droit dans l'enclos
            homme.SeLever(Portiere(pickUp, 1f), pickUp.transform.right);
            yield return new WaitForSeconds(0.5f);
            float bout = EquipageBloque.Bout(remorque.transform, false);
            Vector3 cote = AuSol(remorque.transform.TransformPoint(new Vector3(1.9f, 0f, bout + 0.4f)), pickUp.transform.position.y);
            Vector3 poignee = remorque.transform.TransformPoint(new Vector3(1.2f, 1.3f, bout + 0.1f));
            yield return homme.Aller(cote, () => homme.AuSol);
            // le joueur est là où la rampe va tomber : il le fait bouger d'abord
            blocage.Arriere = remorque.transform;
            for (float t = 0f; blocage.JoueurDansLePassage() && t < 20f && !homme.AuSol; t += Time.deltaTime)
            {
                yield return null;
                if (t < 1.5f) continue;
                yield return Agacement.De(homme.transform).Regler(blocage.JoueurDansLePassage, () => blocage.ParVehicule, Dire);
                if (!homme.AuSol) yield return homme.Aller(cote, () => homme.AuSol);
            }
            if (homme.AuSol || blocage.JoueurDansLePassage())
            {
                yield return Rentrer(homme, homme, pickUp);
                yield return RepartirSansLivrer(Points(depart), homme.AuSol ? "leur homme est à terre" : "le joueur reste derrière la rampe");
                yield break;
            }
            if (quai) quai.OuvertPourPnj = true;
            yield return Rampe(homme, remorque, poignee, true);
            Dire("le Hill a fait descendre la rampe : les bêtes sortent, droit dans l'enclos");
            if (remorque.EstUnVan) remorque.DescendreParPnj(quai);
            else
            {
                // (une remorque sans porte : posées derrière elle)
                remorque.ToutDecharger();
                foreach (var b in chargees) if (b) b.AllerDansEnclos(enclos, quai);
            }
            homme.Regarder(Arriere(remorque));
            yield return null;
            for (float limite = Time.time + 90f; remorque.EnDescente && Time.time < limite;) yield return null;
            for (float limite = Time.time + 45f; Time.time < limite;)
            {
                bool toutes = true;
                foreach (var b in chargees) if (b && (b.VaDansEnclos || !enclos.Contient(b.transform.position))) toutes = false;
                if (toutes) break;
                yield return new WaitForSeconds(0.3f);
            }
            if (quai) quai.OuvertPourPnj = false;
            // 4. à l'abattoir (2026-12-21) : son employé les fait entrer, son camion livre les caisses rouges ; sinon le boucher emballe derrière
            //    son comptoir et met en rayon, et les bêtes s'en vont quand on ne les regarde plus
            var abattoir = AbattoirCentral.Pour(vitrine.Commercant);
            if (abattoir && abattoir.RecevoirDesHill(chargees, vitrine.Commercant))
            {
                vitrine.HillAttendus = true;
                Dire("les bêtes des Hill sont dans l'enclos de l'abattoir");
            }
            else
            {
                Dire("les bêtes des Hill sont dans l'enclos ; le boucher emballe leur viande derrière son comptoir");
                vitrine.RangerHill(chargees.Count);
                StartCoroutine(RetirerQuandPasVues(chargees));
            }

            // 5. il referme la rampe et remonte, ils repartent par l'allée. À terre : le chauffeur le fait à sa place
            while (homme.EnBagarre && !homme.AuSol) yield return null;
            var fermeur = homme;
            if (homme.AuSol && !vol.Chargeur.AuSol)
            {
                fermeur = vol.Chargeur;
                fermeur.SeLever(Portiere(pickUp, -1f), -pickUp.transform.right);
                yield return new WaitForSeconds(0.5f);
            }
            yield return fermeur.Aller(cote, () => fermeur.AuSol);
            yield return Rampe(fermeur, remorque, poignee, false);
            yield return Rentrer(fermeur, homme, pickUp);
            if (!vol.Chargeur.Assis && !homme.AuSol) yield return Rentrer(homme, null, pickUp);
            yield return new WaitForSeconds(0.6f);
            blocage.Arriere = null;
            blocage.Arrete = () => pilote.Coince;
            if (vol.Chargeur.AuSol && homme.AuSol) Dire("les deux sont à terre : leur pick-up reste là");
            else
            {
                Dire("leur pick-up repart");
                pilote.Aller(Points(depart), vitesse + 2f);
                yield return Rouler(pilote, blocage, 120f);
                Dire("au bout de la rue");
            }
            yield return Partir(vol, pickUp, blocage, null);
        }

        // Ils roulent jusqu'au bout de ce trajet ; le temps où quelqu'un ou quelque chose les bloque ne compte (presque) pas.
        static IEnumerator Rouler(PiloteTrajet pilote, EquipageBloque blocage, float limite)
        {
            for (float t = 0f; !pilote.Arrive && t < limite;)
            {
                if (!blocage.EnCours) t += Time.deltaTime * (pilote.AttendQuelquun ? 0.25f : 1f);
                yield return null;
            }
            while (blocage.EnCours) yield return null;
        }

        // Hors de vue du joueur : le pick-up (et les bêtes pas livrées) s'en va ; un homme à terre reste là.
        IEnumerator Partir(VolDeBetes vol, Vehicule pickUp, EquipageBloque blocage, List<Bovin> pasLivrees)
        {
            blocage.Arrete = null;
            while (blocage.EnCours) yield return null;
            Suivi = null;
            while (HommeDeMain.Vu(pickUp.transform.position, 150f)) yield return new WaitForSeconds(1f);
            if (pasLivrees != null) foreach (var b in pasLivrees) if (b) Destroy(b.gameObject);
            EnCours = false;
            vol.Retirer(true);
        }

        // Il pose la main sur la porte de la remorque et la fait descendre (ou remonter).
        static IEnumerator Rampe(HommeDeMain qui, Remorque remorque, Vector3 poignee, bool ouvrir)
        {
            if (!remorque.EstUnVan) yield break;
            if (!qui.AuSol)
            {
                qui.Regarder(poignee);
                yield return new WaitForSeconds(0.7f);
                yield return DeuxMainsPnj.Toucher(qui.transform, poignee);
            }
            remorque.PorteParPnj(ouvrir);
            yield return new WaitForSeconds(0.5f);
            DeuxMainsPnj.FinirGeste(qui.transform);
            for (float limite = Time.time + 5f; ouvrir && !remorque.PorteOuverte && Time.time < limite;) yield return null;
            if (!ouvrir) yield return new WaitForSeconds(1.2f);
        }

        // Il remonte à sa place : « passager » s'assoit à droite, l'autre au volant. À terre : il reste là.
        static IEnumerator Rentrer(HommeDeMain qui, HommeDeMain passager, Vehicule pickUp)
        {
            while (qui.EnBagarre && !qui.AuSol) yield return null;
            if (qui.AuSol) yield break;
            bool aDroite = qui == passager;
            yield return qui.Aller(Portiere(pickUp, aDroite ? 1f : -1f), () => qui.AuSol);
            while (qui.EnBagarre && !qui.AuSol) yield return null;
            var assise = Trouver(pickUp.transform, aDroite ? "AssisePassagerVoleur" : "AssiseVoleur");
            if (qui.AuSol || !assise) yield break;
            qui.Asseoir(pickUp.transform, assise, aDroite ? null : Trouver(pickUp.transform, "MainGaucheVoleur"), aDroite ? null : Trouver(pickUp.transform, "MainDroiteVoleur"));
        }

        static Vector3 Portiere(Vehicule pickUp, float cote) => AuSol(pickUp.transform.TransformPoint(new Vector3(1.7f * cote, 0f, 0.4f)), pickUp.transform.position.y);

        // Le quai est occupé, ou le joueur a son véhicule ou sa remorque sur leur chemin pour y aller (il arrive, ou il en sort : ils se retrouveraient nez à nez).
        bool QuaiPris(Remorque laLeur, Vehicule pickUp, List<Vector3> chemin, int virage)
        {
            if (AlleePrise(laLeur)) return true;
            for (int i = virage; i < chemin.Count - 1; i++)
            {
                Vector3 d = Vector3.ProjectOnPlane(chemin[i + 1] - chemin[i], Vector3.up);
                if (d.sqrMagnitude < 0.01f) continue;
                int n = Physics.OverlapBoxNonAlloc((chemin[i] + chemin[i + 1]) / 2f + Vector3.up * 1.2f, new Vector3(2.2f, 0.9f, d.magnitude / 2f + 1f), surLeChemin, Quaternion.LookRotation(d), ~0, QueryTriggerInteraction.Ignore);
                for (int k = 0; k < n; k++)
                    if (!surLeChemin[k].transform.IsChildOf(pickUp.transform) && Agacement.EstAuJoueur(surLeChemin[k], out bool avecSonVehicule) && avecSonVehicule) return true;
            }
            return false;
        }
        static readonly Collider[] surLeChemin = new Collider[48];

        // Où est la remorque du joueur la plus proche du quai (il la bouge ?).
        Vector3 SaRemorque(Remorque laLeur)
        {
            Vector3 q = Quai.transform.position, ou = Vector3.zero;
            float pres = float.MaxValue;
            foreach (var r in Remorque.Toutes)
                if (r && r != laLeur && r.isActiveAndEnabled && (r.transform.position - q).sqrMagnitude < pres) { ou = r.transform.position; pres = (ou - q).sqrMagnitude; }
            return ou;
        }

        // Ses bêtes sont en train de descendre, ou d'entrer dans l'enclos.
        bool Decharge(Remorque laLeur)
        {
            if (enclos.BetesEnRoute) return true;
            foreach (var r in Remorque.Toutes)
                if (r && r != laLeur && r.isActiveAndEnabled && r.EnDescente && (r.transform.position - Quai.transform.position).sqrMagnitude < 35f * 35f) return true;
            return false;
        }

        // Le joueur garde la place sans plus rien décharger.
        bool QuaiGardePourRien(Remorque laLeur, Vehicule pickUp, List<Vector3> chemin, int virage)
        {
            if (enclos.BetesEnRoute || !QuaiPris(laLeur, pickUp, chemin, virage)) return false;
            Vector3 q = Quai.transform.position;
            foreach (var r in Remorque.Toutes)
                if (r && r != laLeur && r.isActiveAndEnabled && (r.EnDescente || r.NombreBetes > 0) && (r.transform.position - q).sqrMagnitude < 35f * 35f) return false;
            return true;
        }

        // Leur grande remorque (4 places), attache contre attache ; fixée au pick-up comme l'autre.
        Remorque ChangerDeRemorque(Vehicule pickUp, Remorque leur)
        {
            var attache = leur.transform.Find("Attache");
            if (!modeleRemorque || !attache || !modeleRemorque.transform.Find("Attache")) return leur;
            var objet = Instantiate(modeleRemorque, leur.transform.position, leur.transform.rotation);
            var grande = objet.GetComponent<Remorque>();
            if (!grande) { Destroy(objet); return leur; }
            objet.name = "Remorque des Hill (4 places)";
            objet.transform.position += attache.position - objet.transform.Find("Attache").position;
            leur.gameObject.SetActive(false);
            grande.Atteler(pickUp);
            return grande;
        }

        // Les bêtes livrées s'en vont (l'abattage, hors de vue) dès que le joueur ne les voit plus.
        IEnumerator RetirerQuandPasVues(List<Bovin> livrees)
        {
            while (livrees.Exists(b => b))
            {
                foreach (var b in livrees) if (b && !HommeDeMain.Vu(b.transform.position, 150f)) Destroy(b.gameObject);
                yield return new WaitForSeconds(1f);
            }
            NegociationCommercant.Noter("LIVRAISON DES HILL : les bêtes ne sont plus dans l'enclos");
        }

        // Il RECULE tout droit jusqu'au quai (leur remorque est fixée au pick-up : l'ensemble recule comme une longue voiture) : il vise le
        // milieu de la barrière, ralentit sur les derniers mètres, s'arrête l'arrière à « arret » m de la barrière.
        class Recul : IPiloteVehicule
        {
            readonly Remorque remorque;
            readonly QuaiLivraison quai;
            const float Arret = 1.4f;
            public bool Arrive { get; private set; }
            // Quelqu'un, une bête ou un véhicule derrière lui : il attend (2026-12-21, Benjamin : « je suis derrière, ils reculent quand même »).
            public bool Attend { get; private set; }
            public string Obstacle { get; private set; }
            float prochainRegard;
            public float Reste => Vector3.Dot(Arriere(remorque) - quai.transform.position, quai.transform.forward) - Arret;

            public Recul(Remorque r, QuaiLivraison q) { remorque = r; quai = q; }

            public bool Commandes(VehiculeAMoteur v, out float gaz, out float frein, out float tourner)
            {
                gaz = tourner = 0f;
                frein = 1f;
                if (Arrive) return true;
                float reste = Reste;
                if (reste <= 0f) { Arrive = true; Attend = false; return true; }
                if (Time.time >= prochainRegard) { prochainRegard = Time.time + 0.1f; RegarderDerriere(v, reste); }
                if (Attend) return true;
                // l'arrière vise le milieu de la barrière (un peu devant elle)
                Vector3 but = quai.transform.position + quai.transform.forward * Arret;
                Vector3 arriere = -Vector3.ProjectOnPlane(v.transform.forward, Vector3.up);
                float angle = Vector3.SignedAngle(arriere, Vector3.ProjectOnPlane(but - v.transform.position, Vector3.up), Vector3.up);
                tourner = Mathf.Clamp(-angle / 20f, -0.6f, 0.6f);
                float voulue = reste < 5f ? 0.8f : 2.2f;   // m/s
                if (-v.Vitesse > voulue) { frein = 0.6f; return true; }
                frein = 0f;
                gaz = -0.5f;
                return true;
            }

            // (pas plus loin que la barrière : ce qui est dans l'enclos ne le gêne pas)
            void RegarderDerriere(VehiculeAMoteur v, float reste)
            {
                Attend = false;
                foreach (var c in EquipageBloque.Passage(v, remorque.transform, Mathf.Min(3.5f, reste + 1f), 1.3f))
                {
                    if (!(c is CharacterController) && !c.GetComponentInParent<Joueur>() && !c.GetComponentInParent<Animal>() && !c.GetComponentInParent<CorpsPnj>()
                        && !c.GetComponentInParent<Vehicule>() && !c.GetComponentInParent<Remorque>()) continue;
                    Attend = true;
                    Obstacle = c.name;
                    return;
                }
            }
        }

        // Une autre remorque est au quai ou dans l'allée, ou des bêtes entrent encore dans l'enclos.
        bool AlleePrise(Remorque laLeur)
        {
            var quai = Quai;
            if (!quai) return false;
            if (enclos.BetesEnRoute) return true;
            foreach (var r in Remorque.Toutes)
            {
                if (!r || r == laLeur || !r.isActiveAndEnabled) continue;
                Vector3 l = quai.transform.InverseTransformPoint(r.transform.position);
                if (l.z > -7f && l.z < 32f && Mathf.Abs(l.x) < 7f) return true;
            }
            return false;
        }

        static Vector3 AuSol(Vector3 p, float y) { p.y = y; return p; }

        // L'arrière de leur remorque (sans porte, son PointArriere est son centre) : le bout de ses rendus, vers l'arrière.
        static readonly Dictionary<Remorque, float> arrieres = new Dictionary<Remorque, float>();
        static Vector3 Arriere(Remorque r)
        {
            if (!arrieres.TryGetValue(r, out float z))
            {
                z = 0f;
                foreach (var rendu in r.GetComponentsInChildren<MeshRenderer>())
                {
                    if (rendu.GetComponentInParent<Bovin>()) continue;
                    var b = rendu.localBounds;
                    var m = r.transform.worldToLocalMatrix * rendu.transform.localToWorldMatrix;
                    for (int i = 0; i < 8; i++)
                        z = Mathf.Min(z, m.MultiplyPoint3x4(b.center + Vector3.Scale(b.extents, new Vector3((i & 1) == 0 ? -1f : 1f, (i & 2) == 0 ? -1f : 1f, (i & 4) == 0 ? -1f : 1f))).z);
                }
                arrieres[r] = z;
            }
            return r.transform.TransformPoint(new Vector3(0f, 0f, z));
        }

        static IEnumerable<Vector3> Points(Transform[] liste)
        {
            foreach (var t in liste) if (t) yield return t.position;
        }

        static Transform Trouver(Transform racine, string nom)
        {
            foreach (var t in racine.GetComponentsInChildren<Transform>(true)) if (t.name == nom) return t;
            return null;
        }
    }
}
