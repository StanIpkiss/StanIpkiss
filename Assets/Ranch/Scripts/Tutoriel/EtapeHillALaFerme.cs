using System.Collections;
using UnityEngine;

namespace Ranch
{
    // Le tutoriel, de retour à la ferme : sous le porche, Stanley parle à John. La voiture des Hill arrive ; le chef et
    // ses deux gardes du corps viennent jusqu'au porche. Hill réclame son argent, Stanley lui donne une enveloppe. John
    // se rebelle : les gardes s'interposent, Stanley lui dit de ne rien faire. Hill décide d'emmener John chez lui : les
    // gardes viennent le prendre, et John fait le trajet assis dans leur voiture (il regarde où il veut, Hill parle). Au
    // domaine des Hill, il descend : l'étape suivante (la visite) commence.
    // Jusqu'à l'enlèvement, John marche librement ; s'il s'éloigne, on l'interpelle et la conversation l'attend.
    // [F9] : John est déposé au domaine des Hill.
    public class EtapeHillALaFerme : EtapeAvecStanley
    {
        [Header("Les Hill")]
        [Tooltip("Le chef du clan.")]
        [SerializeField] Transform chef;
        [Tooltip("Ses gardes du corps.")]
        [SerializeField] Transform[] gardes;
        [Tooltip("Vitesse de marche des Hill (m/s).")]
        [SerializeField, Min(0.1f)] float vitesseHill = 1.4f;
        [Tooltip("Vitesse des gardes quand ils s'interposent ou viennent prendre John (m/s).")]
        [SerializeField, Min(0.1f)] float vitesseGardes = 2.6f;
        [Tooltip("Au pied du porche : où se tient Hill, et ses gardes, face à Stanley.")]
        [SerializeField] Transform placeChef;
        [SerializeField] Transform[] placesGardes;
        [Tooltip("Le bas des marches du porche : Stanley y descend pour recevoir les Hill.")]
        [SerializeField] Transform piedDesMarches;
        [Tooltip("L'enveloppe que Stanley donne à Hill (cachée au départ).")]
        [SerializeField] Transform enveloppe;
        [Tooltip("La barrière de la cour (ouverte quand les Hill arrivent).")]
        [SerializeField] Barriere barriere;
        [Tooltip("L'heure ne tourne pas pendant le trajet.")]
        [SerializeField] Temps temps;

        [Header("La voiture des Hill")]
        [SerializeField] Transform voiture;
        [Tooltip("Les yeux de John, assis dans la voiture des Hill.")]
        [SerializeField] Transform siegePassager;
        [Tooltip("Son chemin jusqu'à la ferme (elle s'arrête au dernier point).")]
        [SerializeField] Transform[] cheminArrivee;
        [Tooltip("Son chemin de la ferme au domaine des Hill (elle s'arrête au dernier point).")]
        [SerializeField] Transform[] cheminDomaine;
        [Tooltip("La voiture passe la barrière (ouverte) et s'arrête dans la cour, à ces mètres de la place de Hill (2026-11-16, Benjamin : " +
                 "« les Hill s'arrêtent très loin de la maison de Stanley » : 20 m, derrière la barrière). 0 : au bout de son chemin.")]
        [SerializeField, Min(0f)] float arretDevantLePorche = 7f;
        [Tooltip("La conversation finie, la voiture apparaît (lancée, sur son chemin) à ces mètres de son arrêt et Stanley l'annonce aussitôt. " +
                 "Plus haut : on la voit arriver de plus loin (et elle met plus de temps).")]
        [SerializeField, Min(5f)] float distanceAnnonce = 25f;
        [Tooltip("Au plus ces secondes de route : bloquée, la voiture est posée à son arrêt.")]
        [SerializeField, Min(5f)] float dureeMaxArrivee = 30f;
        [SerializeField, Min(0.5f)] float vitesseVoiture = 9f;
        [SerializeField, Min(1f)] float virageVoiture = 70f;
        [SerializeField, Min(0.1f)] float freinage = 3.5f;

        [Header("Au domaine des Hill")]
        [Tooltip("Où John descend, tourné comme ce point.")]
        [SerializeField] Transform descenteDomaine;
        [Tooltip("Où se tiennent Hill et ses gardes quand John descend.")]
        [SerializeField] Transform placeChefDomaine;
        [SerializeField] Transform[] placesGardesDomaine;

        [Header("Conversation")]
        [Tooltip("Au-delà de ces mètres de Stanley (puis des Hill), John « s'en va » : on l'interpelle et la conversation l'attend.")]
        [SerializeField, Min(1f)] float distanceEcoute = 12f;

        [Header("Répliques")]
        [Tooltip("Sous le porche, Stanley parle à John (après la dernière, la voiture des Hill arrive).")]
        [SerializeField] Replique[] conversation =
        {
            new Replique("Stanley", "Ça fait du bien de t'avoir ici, fiston. Vraiment."),
            new Replique("John", "Papa… combien tu leur dois, exactement ?"),
            new Replique("Stanley", "Plus que ce ranch ne vaudra jamais. Ton grand-père leur a emprunté pour passer un hiver…"),
            new Replique("Stanley", "Depuis, on n'a jamais fini de payer. Ici, les Hill tiennent tout : la banque, le shérif, le conseil."),
        };
        [Tooltip("John s'éloigne pendant que Stanley parle.")]
        [SerializeField] Replique[] interruptionsStanley =
        {
            new Replique("Stanley", "Reste un peu avec moi, John."),
            new Replique("Stanley", "Hé, je te parle, fiston."),
        };
        [Tooltip("La voiture des Hill arrive.")]
        [SerializeField] Replique[] voitureArrive =
        {
            new Replique("Stanley", "…Quand on parle du loup. C'est la voiture des Hill."),
            new Replique("Stanley", "Laisse-moi parler, John. Quoi qu'il arrive, tu ne dis rien."),
        };
        [Tooltip("Hill réclame son argent (avant l'enveloppe).")]
        [SerializeField] Replique[] demande =
        {
            new Replique("Hill", "Stanley ! Toujours debout, à ce que je vois."),
            new Replique("Hill", "C'est la fin du mois. Tu sais pourquoi je suis là."),
            new Replique("Stanley", "J'ai ce qu'il faut, Hill. Comme chaque mois."),
        };
        [Tooltip("Après l'enveloppe.")]
        [SerializeField] Replique[] paiement =
        {
            new Replique("Hill", "Le compte n'y est pas tout à fait… Mais je suis de bonne humeur aujourd'hui."),
            new Replique("Hill", "Et lui, c'est qui ? Le fils prodigue, revenu sauver la ferme de papa ?"),
        };
        [Tooltip("John se rebelle (les gardes s'interposent à la fin).")]
        [SerializeField] Replique[] rebellion =
        {
            new Replique("John", "Je suis son fils. Et vous allez arrêter de le saigner comme ça."),
            new Replique("Hill", "Oh ? Le petit a du caractère."),
        };
        [Tooltip("Stanley calme John (les gardes sont devant lui).")]
        [SerializeField] Replique[] calme =
        {
            new Replique("Stanley", "John ! Non. Ne fais rien… s'il te plaît."),
            new Replique("Hill", "Écoute ton père, petit. Lui, il a compris comment ça marche, ici."),
        };
        [Tooltip("Hill décide d'emmener John (après la dernière, les gardes viennent le prendre).")]
        [SerializeField] Replique[] enlevement =
        {
            new Replique("Hill", "Tiens, viens donc faire un tour avec nous. Je vais te montrer à qui tu parles."),
            new Replique("Stanley", "Hill, laisse mon fils en dehors de ça…"),
            new Replique("Hill", "Je te le rends entier, Stanley. Promis."),
        };
        [Tooltip("John s'éloigne pendant que les Hill sont là.")]
        [SerializeField] Replique[] interruptionsHill =
        {
            new Replique("Hill", "Où tu vas comme ça ? Reste là, petit."),
            new Replique("Garde du corps", "Le patron te parle. Reviens."),
        };
        [Tooltip("Dans la voiture, en route vers le domaine (elles passent seules).")]
        [SerializeField] Replique[] trajet =
        {
            new Replique("Hill", "Regarde par la fenêtre, John. La banque, là-bas : elle est à moi."),
            new Replique("Hill", "Le garage, le magasin de grains, la moitié des maisons de Main Street… À moi aussi."),
            new Replique("Hill", "Et le ranch de ton père ? Sur le papier, il est déjà un peu à moi."),
        };

        enum Phase { Stanley, Hill, Trajet, Fini }
        Phase phase;
        float hauteurYeux;
        bool heureFigeeAvant;

        void Reset()
        {
            rappels = new[] { new Replique("Stanley", "Viens sous le porche, John.") };
        }

        protected override void Preparer()
        {
            hauteurYeux = mains.CameraJoueur.localPosition.y;
            if (chef) chef.gameObject.SetActive(false);
            foreach (var g in gardes) if (g) g.gameObject.SetActive(false);
            if (voiture) voiture.gameObject.SetActive(false);
            if (enveloppe) enveloppe.gameObject.SetActive(false);
        }

        protected override void Debloquer() { }
        protected override bool Reussie() => phase == Phase.Fini;

        protected override string Mission => phase switch
        {
            Phase.Stanley => "Écouter Stanley",
            Phase.Hill => "Les Hill",
            _ => "",
        };

        protected override Vector3 But => phase == Phase.Hill && chef ? chef.position : stanley.position;
        protected override bool BoussoleVisible => phase == Phase.Stanley;
        protected override bool PeutPasser => true;

        bool PresDe(Transform qui) => qui && DistanceAPlat(joueur.transform.position, qui.position) < distanceEcoute;

        // Le point de debug « John monte avec les Hill » (SauvegardeTutoriel) : la reprise saute droit au trajet.
        public const string RepriseTrajet = "trajet Hill";

        protected override IEnumerator Deroulement()
        {
            if (SauvegardeTutoriel.Reprendre(RepriseTrajet)) PoserPourLeTrajet();
            else yield return AvantLeTrajet();
            yield return Trajet();
        }

        // [F9] avant le trajet (2026-11-16, Benjamin : « quand je fais F9, je veux arriver au moment où le joueur monte dans la voiture des
        // Hill, et après ils partent ») : la conversation, l'arrivée et la dispute sont sautées, John monte, le trajet se joue. Pendant le
        // trajet : [F9] le dépose au domaine (l'étape passée, comme avant).
        protected override void PasserParF9()
        {
            if (!EnCours || phase == Phase.Trajet || phase == Phase.Fini)
            {
                base.PasserParF9();
                return;
            }
            Debug.Log("Ranch : tutoriel : [F9] : la scène des Hill est sautée jusqu'au départ dans leur voiture.", this);
            StopAllCoroutines();
            ui.Taire();
            if (enveloppe) enveloppe.gameObject.SetActive(false);
            stanleyMarche = false;
            PoserPourLeTrajet();
            StartCoroutine(TrajetPuisFin());
        }

        IEnumerator TrajetPuisFin()
        {
            yield return Trajet();
            ui.Taire();
            Finir();
        }

        IEnumerator Trajet()
        {
            // Le trajet : John est assis dans leur voiture ; Hill parle.
            yield return ui.Fondu(1f, 0.6f);
            MonterDansLaVoiture();
            SauvegardeTutoriel.PointDeDebug(this, RepriseTrajet, "Départ avec les Hill (debug)");
            yield return ui.Fondu(0f, 0.6f);
            Coroutine route;
            if (PreparerPickUp())
            {
                // le pick-up conduit par le pilote des PNJ jusqu'à l'arrêt du domaine (il sort de la cour en marche arrière s'il le faut)
                int n = cheminDomaine != null ? cheminDomaine.Length : 0;
                Vector3 arretDomaine = n > 0 ? cheminDomaine[n - 1].position : voiture.position;
                Vector3 nez = n > 1 ? cheminDomaine[n - 1].position - cheminDomaine[n - 2].position : voiture.forward;
                route = StartCoroutine(RoulerEnPickUp(arretDomaine, nez, "trajet vers le domaine", null));
            }
            else
            {
                var cheminRoute = Depuis(voiture, CheminVersLeDomaine());
                route = StartCoroutine(Conduire(cheminRoute));
                StartCoroutine(SuivreLeTrajet(cheminRoute));
            }
            yield return Dire(trajet, () => true);
            ui.Taire();
            yield return route;

            // Au domaine : John descend, les Hill l'attendent.
            yield return ui.Fondu(1f, 0.4f);
            DeposerAuDomaine();
            yield return ui.Fondu(0f, 0.6f);
        }

        // Reprise au point de debug : la voiture arrêtée devant la maison, Stanley au pied du porche (les Hill montent avec John).
        void PoserPourLeTrajet()
        {
            phase = Phase.Hill;
            var chemin = CheminDevantLaMaison();
            if (chemin != null && chemin.Length >= 2)
            {
                Vector3 sens = chemin[1].position - chemin[0].position;
                sens.y = 0f;
                var rotation = sens.sqrMagnitude > 0.01f ? Quaternion.LookRotation(sens) : Quaternion.identity;
                if (PreparerPickUp()) pickUpHill.Restaurer(chemin[1].position, rotation, -1);
                else if (voiture)
                {
                    voiture.gameObject.SetActive(true);
                    voiture.SetPositionAndRotation(chemin[1].position, rotation);
                }
            }
            if (piedDesMarches) stanley.SetPositionAndRotation(piedDesMarches.position, piedDesMarches.rotation);
        }

        // ───── La voiture des Hill = le pick-up, conduit par le pilote des PNJ (2026-11-16, Benjamin : « reprends le système où les PNJ
        // conduisent sur la route » ; « mets juste la même voiture, le pick-up ») ─────
        // Une copie du pick-up de Stanley, avec PiloteVehicule (la conduite validée des PNJ : sa voie, les virages, les freins, les bandes
        // d'arrêt). Elle remplace le modèle en blocs (champ « voiture ») : John y est assis côté passager. Sans pick-up dans la scène : l'ancien.

        VehiculeAMoteur pickUpHill;
        PiloteVehicule piloteHill;

        bool PreparerPickUp()
        {
            if (pickUpHill) return true;
            var retour = FindFirstObjectByType<EtapeRetour>(FindObjectsInactive.Include);
            var modele = retour ? retour.Vehicule as VehiculeAMoteur : null;
            // (le tutoriel raccourci n'a plus d'étape du retour : le pick-up garé dans la cour de Stanley)
            if (!modele)
            {
                var garee = GameObject.Find("CamionnetteStanley");
                modele = garee ? garee.GetComponent<VehiculeAMoteur>() : null;
            }
            if (!modele)
            {
                NoterHill("pas de pick-up de Stanley à copier : l'ancienne voiture en blocs");
                return false;
            }
            pickUpHill = Instantiate(modele, modele.transform.position + Vector3.up * 50f, modele.transform.rotation);
            pickUpHill.name = "PickUpHill";
            piloteHill = pickUpHill.GetComponent<PiloteVehicule>() ? pickUpHill.GetComponent<PiloteVehicule>() : pickUpHill.gameObject.AddComponent<PiloteVehicule>();
            // la place de John : celle du conducteur, en miroir (côté passager), accrochée à la carrosserie posée sur la route
            var sol = pickUpHill.GetComponent<RouesAuSol>();
            var parent = sol && sol.Modele ? sol.Modele : pickUpHill.transform;
            Vector3 local = pickUpHill.transform.InverseTransformPoint(pickUpHill.YeuxConducteur);
            local.x = -local.x;
            var siege = new GameObject("SiegePassagerHill").transform;
            siege.SetParent(parent, true);
            siege.SetPositionAndRotation(pickUpHill.transform.TransformPoint(local), pickUpHill.transform.rotation);
            // il remplace le modèle en blocs pour tout le reste de l'étape (descendre, monter, déposer)
            if (voiture) voiture.gameObject.SetActive(false);
            voiture = pickUpHill.transform;
            siegePassager = siege;
            NoterHill("voiture des Hill : copie du pick-up de Stanley, conduite par le pilote des PNJ");
            return true;
        }

        // Une place (au sens du réseau) à cette position, le nez dans ce sens : le pilote y va par les routes, puis tout droit jusqu'à elle.
        static ReseauRoutier.Place PlaceA(Vector3 position, Vector3 nez)
        {
            var reseau = ReseauRoutier.Charge;
            nez.y = 0f;
            if (!reseau || nez.sqrMagnitude < 0.01f) return null;
            nez.Normalize();
            if (!reseau.PlusProche(position - nez * 6f, out int t, out _, out float s, out Vector3 q)) return null;
            reseau.SurAxe(t, s, out var direction);
            return new ReseauRoutier.Place
            {
                genre = ReseauRoutier.GenrePlace.Rue, troncon = t, versB = Vector3.Dot(direction, nez) >= 0f, acces = q,
                position = position, cap = Quaternion.LookRotation(nez).eulerAngles.y,
            };
        }

        // Le pilote conduit le pick-up jusqu'à « arret » (le nez vers « nez ») ; journal chaque seconde ; bloqué plus de « dureeMaxArrivee »
        // s (ou sans itinéraire) : posé à son arrêt.
        IEnumerator RoulerEnPickUp(Vector3 arret, Vector3 nez, string quoi, System.Action fini)
        {
            var place = PlaceA(arret, nez);
            bool parti = place != null && piloteHill.Aller(place);
            NoterHill($"{quoi} : {(parti ? $"le pilote part ({piloteHill.Points.Count} points d'itinéraire)" : "PAS d'itinéraire")}, arrêt en {arret:F0}");
            float debut = Time.time, prochaine = 0f;
            while (parti && !piloteHill.Arrive && Time.time - debut < dureeMaxArrivee)
            {
                if (Time.time >= prochaine)
                {
                    prochaine = Time.time + 1f;
                    NoterHill($"{quoi} : en {pickUpHill.transform.position:F0}, {pickUpHill.Vitesse * 3.6f:0} km/h, {piloteHill.Etat}" +
                              $"{(string.IsNullOrEmpty(piloteHill.Obstacle) ? "" : $" (obstacle : {piloteHill.Obstacle})")}, à {DistanceAPlat(pickUpHill.transform.position, arret):0} m de l'arrêt");
                }
                yield return null;
            }
            if (!piloteHill.Arrive)
            {
                piloteHill.Arreter();
                Vector3 sens = nez; sens.y = 0f;
                pickUpHill.Restaurer(arret, sens.sqrMagnitude > 0.01f ? Quaternion.LookRotation(sens) : pickUpHill.transform.rotation, -1);
                NoterHill($"{quoi} : PAS ARRIVÉ ({(parti ? $"{dureeMaxArrivee:0} s dépassées" : "pas d'itinéraire")}), posé à son arrêt");
            }
            else NoterHill($"{quoi} : arrivé en {Time.time - debut:0.0} s");
            fini?.Invoke();
        }

        IEnumerator AvantLeTrajet()
        {
            // Sous le porche, Stanley parle à John.
            phase = Phase.Stanley;
            yield return Dire(conversation, () => PresDeStanley(distanceEcoute), interruptionsStanley);
            ui.Taire();

            // La voiture des Hill arrive (Stanley la voit) ; ils en descendent et viennent au porche, Stanley descend.
            phase = Phase.Hill;
            if (barriere) barriere.Ouvrir();
            // La voiture apparaît DÉJÀ EN VUE, lancée, à « distanceAnnonce » m de son arrêt (sur son chemin), au moment où la conversation finit,
            // et Stanley l'annonce aussitôt (2026-11-16, Benjamin : « dès qu'il a fini sa conversation, hop, les Hill arrivent » ; avant, elle
            // partait de Main Street : 5-6 s de silence au moins).
            var chemin = CheminDevantLaMaison();
            bool arrivee = false;
            if (chemin != null && chemin.Length >= 2 && PreparerPickUp())
            {
                // le pick-up part de son point d'apparition, sur la route de la ferme, et le pilote l'amène devant la maison
                Vector3 sens = chemin[1].position - chemin[0].position;
                sens.y = 0f;
                pickUpHill.Restaurer(chemin[0].position, Quaternion.LookRotation(sens), -1);
                StartCoroutine(RoulerEnPickUp(chemin[1].position, sens, "arrivée à la ferme", () => arrivee = true));
            }
            else StartCoroutine(Arriver(chemin, () => arrivee = true));
            var arret = chemin != null && chemin.Length > 0 ? chemin[chemin.Length - 1] : null;
            Debug.Log($"Ranch : tutoriel : la voiture des Hill apparaît à {(voiture && arret ? DistanceAPlat(voiture.position, arret.position) : 0f):0} m de son arrêt" +
                      (arret && placeChef ? $" (arrêt à {DistanceAPlat(arret.position, placeChef.position):0} m de la place de Hill)." : "."), this);
            yield return Dire(voitureArrive, () => PresDeStanley(distanceEcoute), interruptionsStanley);
            ui.Taire();
            yield return new WaitUntil(() => arrivee);
            Descendre(chef, new Vector3(1.6f, 0f, 0.4f));
            for (int i = 0; i < gardes.Length; i++) Descendre(gardes[i], new Vector3(i % 2 == 0 ? -1.6f : 1.6f, 0f, i % 2 == 0 ? 0.4f : -1.8f));
            var marches = new System.Collections.Generic.List<IEnumerator> { Marcher(chef, () => placeChef.position, vitesseHill) };
            for (int i = 0; i < gardes.Length && i < placesGardes.Length; i++)
            {
                var place = placesGardes[i];
                marches.Add(Marcher(gardes[i], () => place.position, vitesseHill));
            }
            if (piedDesMarches) marches.Add(Aller(() => piedDesMarches.position));
            yield return Ensemble(marches.ToArray());

            // Hill réclame, Stanley paie.
            yield return Dire(demande, () => PresDe(chef), interruptionsHill);
            yield return DonnerEnveloppe();
            yield return Dire(paiement, () => PresDe(chef), interruptionsHill);

            // John se rebelle : les gardes s'interposent entre lui et Hill ; Stanley le calme.
            yield return Dire(rebellion, () => PresDe(chef), interruptionsHill);
            float limiteInterposition = Time.time + 3f;
            yield return Ensemble(Interposer(0, limiteInterposition), Interposer(1, limiteInterposition));
            yield return Dire(calme, () => PresDe(chef), interruptionsHill);
            yield return Dire(enlevement, () => PresDe(chef), interruptionsHill);
            ui.Taire();

            // Les gardes viennent prendre John (au plus quelques secondes : s'il court, ils le rattrapent dans le noir).
            float limite = Time.time + 5f;
            yield return Ensemble(Encadrer(0, limite), Encadrer(1, limite));
        }

        // La route jusqu'au domaine (2026-11-16, Benjamin : « le chef des Hill conduit n'importe comment » : il suivait les points du plan
        // d'avant la refonte des routes) : il ressort par où il est arrivé, puis le RÉSEAU ROUTIER (sa voie de droite, virages arrondis,
        // comme les PNJ conducteurs) jusqu'à la route la plus proche de l'entrée du domaine, puis l'entrée (devant l'arche, l'arche,
        // l'arrêt : les trois derniers points de « cheminDomaine »). Sans réseau : l'ancien chemin.
        Transform[] CheminVersLeDomaine()
        {
            var liste = new System.Collections.Generic.List<Transform>();
            var depart = transform.Find("DepartEnVue");
            var arretMaison = transform.Find("ArretDevantLaMaison");
            if (depart) liste.Add(depart);
            int n = cheminDomaine != null ? cheminDomaine.Length : 0;
            var reseau = ReseauRoutier.Charge;
            var points = n >= 3 && depart && arretMaison && reseau && reseau.troncons.Count > 0
                ? ItineraireReseau(reseau, depart.position, depart.position - arretMaison.position, cheminDomaine[n - 3].position) : null;
            if (points == null)
            {
                NoterHill("route vers le domaine : PAS d'itinéraire par le réseau routier, ancien chemin du plan");
                if (cheminDomaine != null) liste.AddRange(cheminDomaine);
                return liste.ToArray();
            }
            var groupe = transform.Find("RouteDomaine");
            if (groupe) Destroy(groupe.gameObject);
            groupe = new GameObject("RouteDomaine").transform;
            groupe.SetParent(transform, false);
            float longueur = 0f;
            for (int i = 0; i < points.Count; i++)
            {
                var p = new GameObject($"R{i}").transform;
                p.SetParent(groupe, false);
                p.position = points[i];
                liste.Add(p);
                if (i > 0) longueur += Vector3.Distance(points[i - 1], points[i]);
            }
            for (int i = n - 3; i < n; i++) liste.Add(cheminDomaine[i]);
            NoterHill($"route vers le domaine : {points.Count} points par le réseau routier ({longueur:0} m), puis l'entrée du domaine");
            return liste.ToArray();
        }

        // Journal : chaque seconde du trajet, où est la voiture, sa vitesse, et son écart au tracé (le point du chemin le plus proche).
        IEnumerator SuivreLeTrajet(Transform[] chemin)
        {
            Vector3 avant = voiture ? voiture.position : Vector3.zero;
            while (phase == Phase.Trajet && voiture)
            {
                yield return new WaitForSeconds(1f);
                float ecart = float.MaxValue;
                foreach (var p in chemin) if (p && p != voiture) ecart = Mathf.Min(ecart, DistanceAPlat(voiture.position, p.position));
                NoterHill($"trajet : voiture en {voiture.position:F0}, {DistanceAPlat(voiture.position, avant):0.0} m/s, à {ecart:0.0} m du point le plus proche");
                avant = voiture.position;
            }
        }

        // L'itinéraire du réseau (voie de droite) de « depart » (l'avant vers « avant ») jusqu'à la route la plus proche de « but » ; le plus
        // court des deux sens d'arrivée. Null : pas de chemin.
        static System.Collections.Generic.List<Vector3> ItineraireReseau(ReseauRoutier reseau, Vector3 depart, Vector3 avant, Vector3 but)
        {
            if (!reseau.PlusProche(but, out int td, out _, out float s, out Vector3 q)) return null;
            System.Collections.Generic.List<Vector3> meilleur = null;
            float plusCourt = float.MaxValue;
            foreach (bool versB in new[] { true, false })
            {
                reseau.SurAxe(td, s, out var direction);
                if (!versB) direction = -direction;
                var place = new ReseauRoutier.Place
                {
                    genre = ReseauRoutier.GenrePlace.Rue, troncon = td, versB = versB, acces = q,
                    position = reseau.SurVoie(td, versB, s), cap = Quaternion.LookRotation(direction).eulerAngles.y,
                };
                var points = new System.Collections.Generic.List<Vector3>();
                if (!reseau.Itineraire(depart, avant, place, points, null) || points.Count < 3) continue;
                // l'itinéraire finit par une entrée dans une « place » (un point en arrière, puis la place) : retirée
                points.RemoveRange(points.Count - 2, 2);
                float l = 0f;
                for (int i = 1; i < points.Count; i++) l += Vector3.Distance(points[i - 1], points[i]);
                if (l < plusCourt) { plusCourt = l; meilleur = points; }
            }
            return meilleur;
        }

        // ───── Les Hill ─────

        // Elle arrive lancée à la ferme (elle vient de loin) ; elle repart de la ferme à l'arrêt.
        IEnumerator Conduire(Transform[] chemin)
        {
            if (!voiture || chemin == null || chemin.Length < 2) yield break;
            bool depuisLaVoiture = chemin[0] == voiture;
            if (!depuisLaVoiture) TrajetVoiture.PlacerAuDepart(voiture, chemin);
            yield return TrajetVoiture.Conduire(voiture, chemin, true, vitesseVoiture, virageVoiture, freinage, lancee: !depuisLaVoiture);
        }

        // La voiture roule jusqu'à son arrêt ; au plus « dureeMaxArrivee » s : bloquée en route, elle est posée à son arrêt (la scène continue).
        // Journal : Logs/Tests/tutoriel_hill.txt (chaque seconde : où elle est, le point visé, la distance à l'arrêt).
        IEnumerator Arriver(Transform[] chemin, System.Action fini)
        {
            bool finie = false;
            IEnumerator Rouler() { yield return Conduire(chemin); finie = true; }
            var trajet = StartCoroutine(Rouler());
            var arret = chemin != null && chemin.Length > 0 ? chemin[chemin.Length - 1] : null;
            float debut = Time.time, prochaine = 0f;
            if (chemin != null)
                for (int i = 0; i < chemin.Length; i++)
                    if (chemin[i]) NoterHill($"point {i} « {chemin[i].name} » {chemin[i].position:F0}");
            while (!finie && Time.time - debut < dureeMaxArrivee)
            {
                if (Time.time >= prochaine && voiture && arret)
                {
                    prochaine = Time.time + 1f;
                    NoterHill($"voiture en {voiture.position:F0}, à {DistanceAPlat(voiture.position, arret.position):0} m de l'arrêt");
                }
                yield return null;
            }
            if (!finie)
            {
                StopCoroutine(trajet);
                if (voiture && arret && chemin.Length > 1)
                {
                    Vector3 sens = arret.position - chemin[chemin.Length - 2].position;
                    sens.y = 0f;
                    voiture.SetPositionAndRotation(arret.position, sens.sqrMagnitude > 0.01f ? Quaternion.LookRotation(sens) : voiture.rotation);
                }
                NoterHill($"BLOQUÉE : pas arrivée en {dureeMaxArrivee:0} s, posée à son arrêt");
            }
            else NoterHill($"arrivée en {Time.time - debut:0.0} s");
            fini();
        }

        static System.IO.StreamWriter journalHill;
        void NoterHill(string ligne)
        {
            Debug.Log("Ranch : tutoriel : voiture des Hill : " + ligne, this);
#if UNITY_EDITOR
            try
            {
                if (journalHill == null)
                {
                    System.IO.Directory.CreateDirectory("Logs/Tests");
                    journalHill = new System.IO.StreamWriter("Logs/Tests/tutoriel_hill.txt", false) { AutoFlush = true };
                    UnityEditor.EditorApplication.playModeStateChanged += e =>
                    {
                        if (e == UnityEditor.PlayModeStateChange.ExitingPlayMode) { journalHill?.Dispose(); journalHill = null; }
                    };
                }
                journalHill.WriteLine($"{Time.time,7:0.0}s {ligne}");
            }
            catch (System.Exception) { }
#endif
        }

        // L'arrivée des Hill, EN LIGNE DROITE (2026-11-16, Benjamin : « il s'arrête tout simplement devant et ils descendent ; pas de
        // demi-tour, pas gavé loin ») : l'axe va de la place de Hill (devant le porche) vers le bout du chemin du plan (devant la
        // barrière, côté route) ; la voiture apparaît sur cet axe à « distanceAnnonce » m de son arrêt et roule tout droit vers la maison,
        // jusqu'à « arretDevantLePorche » m de la place de Hill. Les points du plan ne servent plus qu'à donner la direction.
        Transform[] CheminDevantLaMaison()
        {
            if (!placeChef || cheminArrivee == null || cheminArrivee.Length == 0 || !cheminArrivee[cheminArrivee.Length - 1]) return cheminArrivee;
            Vector3 dehors = cheminArrivee[cheminArrivee.Length - 1].position - placeChef.position;
            dehors.y = 0f;
            if (dehors.sqrMagnitude < 1f) dehors = -placeChef.forward;
            dehors.Normalize();
            float hauteur = placeChef.position.y;
            var arret = PointTemporaire("ArretDevantLaMaison", TrajetVoiture.AuSol(placeChef.position + dehors * arretDevantLePorche, hauteur));
            var depart = PointTemporaire("DepartEnVue", TrajetVoiture.AuSol(arret.position + dehors * distanceAnnonce, hauteur));
            return new[] { depart, arret };
        }

        Transform PointTemporaire(string nom, Vector3 position)
        {
            var deja = transform.Find(nom);
            var t = deja ? deja : new GameObject(nom).transform;
            t.SetParent(transform, true);
            t.position = position;
            return t;
        }

        // Le chemin qui part de là où est la voiture.
        static Transform[] Depuis(Transform voiture, Transform[] chemin)
        {
            var depuis = new Transform[(chemin?.Length ?? 0) + 1];
            depuis[0] = voiture;
            if (chemin != null) System.Array.Copy(chemin, 0, depuis, 1, chemin.Length);
            return depuis;
        }

        // Il descend de la voiture : il apparaît à côté (« ecart » dans le repère de la voiture), tourné vers le porche.
        void Descendre(Transform qui, Vector3 ecart)
        {
            if (!qui || !voiture) return;
            Vector3 position = voiture.TransformPoint(ecart);
            position = TrajetVoiture.AuSol(position, voiture.position.y);
            qui.SetPositionAndRotation(position, voiture.rotation);
            qui.gameObject.SetActive(true);
        }

        // Stanley tend l'enveloppe : elle passe de sa main à celle de Hill, qui la range.
        IEnumerator DonnerEnveloppe()
        {
            if (!enveloppe || !chef) yield break;
            Vector3 Main(Transform qui) => qui.position + qui.forward * 0.4f + Vector3.up * 1.1f;
            enveloppe.gameObject.SetActive(true);
            for (float t = 0f; t < 1.2f; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / 1.2f);
                enveloppe.SetPositionAndRotation(Vector3.Lerp(Main(stanley), Main(chef), k), Quaternion.LookRotation(chef.position - stanley.position));
                yield return null;
            }
            yield return new WaitForSeconds(0.4f);
            enveloppe.gameObject.SetActive(false);
        }

        // Le garde « i » se met entre John et Hill, d'un côté ou de l'autre (au plus jusqu'à « limite » : si John bouge,
        // sa place bouge avec lui).
        IEnumerator Interposer(int i, float limite)
        {
            if (i >= gardes.Length || !gardes[i]) yield break;
            var garde = gardes[i];
            Vector3 Place()
            {
                Vector3 versJohn = joueur.transform.position - chef.position;
                versJohn.y = 0f;
                versJohn = versJohn.sqrMagnitude > 0.01f ? versJohn.normalized : chef.forward;
                Vector3 cote = Vector3.Cross(Vector3.up, versJohn) * (i % 2 == 0 ? 0.7f : -0.7f);
                return chef.position + versJohn * Mathf.Min(1.4f, DistanceAPlat(joueur.transform.position, chef.position) * 0.5f) + cote;
            }
            while (Time.time < limite && DistanceAPlat(garde.position, Place()) > 0.15f)
            {
                Vector3 position = Vector3.MoveTowards(garde.position, Place(), vitesseGardes * Time.deltaTime);
                position = TrajetVoiture.AuSol(position, garde.position.y);
                garde.position = position;
                Regarder(garde, joueur.transform.position, 360f);
                yield return null;
            }
        }

        // Le garde « i » vient se placer à côté de John (au plus jusqu'à « limite »).
        IEnumerator Encadrer(int i, float limite)
        {
            if (i >= gardes.Length || !gardes[i]) yield break;
            var garde = gardes[i];
            Vector3 Place() => joueur.transform.position + joueur.transform.right * (i % 2 == 0 ? -0.8f : 0.8f);
            while (Time.time < limite && DistanceAPlat(garde.position, Place()) > 0.15f)
            {
                garde.position = Vector3.MoveTowards(garde.position, Place(), vitesseGardes * Time.deltaTime);
                Regarder(garde, joueur.transform.position, 360f);
                yield return null;
            }
        }

        void MonterDansLaVoiture()
        {
            phase = Phase.Trajet;
            FigerJoueur();
            if (temps)
            {
                heureFigeeAvant = temps.HeureFigee;
                temps.HeureFigee = true;
            }
            if (chef) chef.gameObject.SetActive(false);
            foreach (var g in gardes) if (g) g.gameObject.SetActive(false);
            if (siegePassager) RegarderDepuisSiege(siegePassager);
        }

        void DeposerAuDomaine()
        {
            phase = Phase.Fini;
            if (temps) temps.HeureFigee = heureFigeeAvant;
            if (cheminDomaine != null && cheminDomaine.Length > 0 && voiture)
            {
                var arret = cheminDomaine[cheminDomaine.Length - 1];
                Vector3 sens = arret.position - (cheminDomaine.Length > 1 ? cheminDomaine[cheminDomaine.Length - 2].position : voiture.position);
                sens.y = 0f;
                voiture.gameObject.SetActive(true);
                // Posée sur le sol d'aujourd'hui (comme quand elle roule), pas à la hauteur gardée par la scène au moment où
                // elle a été construite : le terrain a pu changer depuis (et [F9] passe directement ici).
                var rotation = sens.sqrMagnitude > 0.01f ? Quaternion.LookRotation(sens) : voiture.rotation;
                if (pickUpHill)
                {
                    // le pick-up : arrêté par son pilote ; déjà à l'arrêt, il y reste ([F9] : il y est posé)
                    piloteHill.Arreter();
                    if (DistanceAPlat(pickUpHill.transform.position, arret.position) > 3f) pickUpHill.Restaurer(AuSol(arret.position), rotation, -1);
                }
                else voiture.SetPositionAndRotation(AuSol(arret.position), rotation);
            }
            if (descenteDomaine) LibererJoueur(AuSol(descenteDomaine.position), descenteDomaine.rotation, hauteurYeux);
            else LibererJoueur(joueur.transform.position, joueur.transform.rotation, hauteurYeux);
            Placer(chef, placeChefDomaine);
            for (int i = 0; i < gardes.Length; i++) Placer(gardes[i], placesGardesDomaine != null && i < placesGardesDomaine.Length ? placesGardesDomaine[i] : null);
        }

        static void Placer(Transform qui, Transform place)
        {
            if (!qui) return;
            if (place) qui.SetPositionAndRotation(AuSol(place.position), place.rotation);
            qui.gameObject.SetActive(true);
        }

        // Le même point, posé sur le terrain tel qu'il est maintenant.
        static Vector3 AuSol(Vector3 point)
        {
            point = TrajetVoiture.AuSol(point, point.y);
            return point;
        }

        protected override void Update()
        {
            base.Update();
            if (!Commencee || Terminee) return;
            // Les Hill sont là : Stanley et Hill se font face ; les gardes surveillent John.
            if (phase == Phase.Hill && chef && chef.gameObject.activeSelf)
            {
                if (!stanleyMarche) Regarder(stanley, chef.position, 360f);
                Regarder(chef, stanley.position, 120f);
            }
        }

        void LateUpdate()
        {
            if (phase == Phase.Trajet && siegePassager && voiture && voiture.gameObject.activeSelf) RegarderDepuisSiege(siegePassager);
        }

        // [F9] : John est déposé au domaine des Hill ; Stanley reste au pied de son porche.
        protected override void Passer()
        {
            // le point de debug « départ avec les Hill » aussi quand l'étape est passée (sinon [F9] ne le laissait jamais)
            SauvegardeTutoriel.PointDeDebug(this, RepriseTrajet, "Départ avec les Hill (debug)");
            stanleyMarche = false;
            ui.Noir(0f);
            if (enveloppe) enveloppe.gameObject.SetActive(false);
            if (piedDesMarches) stanley.SetPositionAndRotation(piedDesMarches.position, piedDesMarches.rotation);
            if (phase != Phase.Trajet) FigerJoueur();
            DeposerAuDomaine();
        }
    }
}
