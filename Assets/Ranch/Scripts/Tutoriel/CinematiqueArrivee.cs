using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Serialization;

namespace Ranch
{
    // L'arrivée de John chez son père, au début du tutoriel. Une voiture le dépose devant la ferme : pendant le trajet,
    // assis côté passager, il regarde où il veut (la souris) mais ne bouge pas. Une fois descendu, il est libre.
    // Stanley se balance sur sa chaise, sous le porche ; il l'appelle quand John arrive au portail. Quand John est près
    // de lui, Stanley vient lui faire la bise, puis ils parlent (les répliques passent seules ; il rappelle John s'il va
    // ailleurs). À la fin, Stanley va devant le poulailler : l'arrivée est finie quand John l'y rejoint.
    // [F9] passe le trajet, puis la conversation. Les chemins sont des points dans la scène (on les déplace dans la vue
    // Scene) ; les répliques se modifient ici, dans l'inspecteur.
    public class CinematiqueArrivee : MomentTutoriel
    {
        [Header("L'arrivée")]
        [Tooltip("L'heure ne tourne pas pendant le trajet.")]
        [SerializeField] Temps temps;
        [Tooltip("La chaise à bascule de Stanley, sous le porche.")]
        [SerializeField] ChaiseABascule chaise;
        [Tooltip("Où est Stanley assis, dans la partie qui bascule de la chaise (son pivot est à ses pieds).")]
        [SerializeField] Vector3 stanleySurChaise = new Vector3(0f, -0.5f, 0f);
        [Tooltip("La barrière de la cour (fermée au départ : c'est John qui l'ouvre).")]
        [SerializeField] Barriere barriere;

        [Header("Voiture")]
        [SerializeField] Transform voiture;
        [Tooltip("Les yeux de John, assis à côté du chauffeur.")]
        [SerializeField] Transform siegePassager;
        [Tooltip("Où John se retrouve en descendant (au sol, à côté de la portière).")]
        [SerializeField] Transform descente;
        [Tooltip("Le chemin de la voiture jusqu'à l'arrêt (le dernier point).")]
        [SerializeField] Transform[] arrivee;
        [Tooltip("Le chemin de la voiture qui repart (elle disparaît au dernier point).")]
        [SerializeField] Transform[] depart;
        [Tooltip("Vitesse de la voiture (m/s).")]
        [SerializeField, Min(0.5f)] float vitesseVoiture = 9f;
        [Tooltip("Degrés par seconde dont la voiture tourne au plus.")]
        [SerializeField, Min(1f)] float virageVoiture = 70f;
        [Tooltip("Freinage (m/s²) à l'approche de l'arrêt.")]
        [SerializeField, Min(0.1f)] float freinage = 3.5f;
        [Tooltip("Dans la voiture : degrés par pixel de souris.")]
        [SerializeField, Min(0.01f)] float sensibiliteSouris = 0.12f;
        [Tooltip("Dans la voiture : jusqu'où il tourne la tête (degrés, à gauche et à droite).")]
        [SerializeField, Range(0f, 180f)] float teteMaxCote = 120f;
        [Tooltip("Dans la voiture : jusqu'où il lève ou baisse la tête (degrés).")]
        [SerializeField, Range(0f, 89f)] float teteMaxHaut = 60f;

        [Header("La conversation")]
        [Tooltip("Stanley l'appelle quand John est à moins de ces mètres du portail.")]
        [SerializeField, Min(0.5f)] float distancePortail = 5f;
        [Tooltip("La conversation commence quand John est à moins de ces mètres de Stanley.")]
        [SerializeField, Min(0.5f)] float distanceStanley = 4f;
        [Tooltip("Au-delà de ces mètres de Stanley, John « va ailleurs » : Stanley le rappelle (et une conversation en cours attend son retour).")]
        [SerializeField, Min(1f)] float distanceEcoute = 15f;
        [Tooltip("Stanley sur le porche : où il se met debout en quittant sa chaise, puis devant la porte.")]
        [SerializeField] Transform[] marcheStanley;
        [Tooltip("Après la conversation, Stanley va là (devant le poulailler) et y attend John, tourné comme ce point.")]
        [SerializeField] Transform devantPoulailler;
        [Tooltip("L'arrivée est finie quand John est à moins de ces mètres de Stanley, devant le poulailler.")]
        [FormerlySerializedAs("distanceDedans")]
        [SerializeField, Min(0.5f)] float distanceArrivee = 3.5f;

        [Header("La bise (première réplique de la conversation)")]
        [Tooltip("Le bas des marches du porche : Stanley passe par là pour descendre dans la cour.")]
        [SerializeField] Transform piedDesMarches;
        [Tooltip("Mètres entre Stanley et John pour la bise.")]
        [SerializeField, Min(0.2f)] float distanceBise = 0.8f;
        [Tooltip("Mètres entre eux une fois la bise faite (Stanley recule d'un pas).")]
        [SerializeField, Min(0.3f)] float distanceApresBise = 1.1f;
        [Tooltip("Secondes pour se pencher vers une joue (autant pour se redresser).")]
        [SerializeField, Min(0.05f)] float dureeBise = 0.35f;
        [Tooltip("Degrés dont il se penche en avant.")]
        [SerializeField, Range(0f, 30f)] float penchementBise = 6f;
        [Tooltip("Mètres dont il se décale vers la joue.")]
        [SerializeField, Range(0f, 0.5f)] float decalageBise = 0.15f;

        [Header("Répliques")]
        [Tooltip("Le chauffeur, à l'arrêt.")]
        [SerializeField] Replique[] chauffeur =
        {
            new Replique("Le chauffeur", "Voilà, c'est ici. La ferme de ton père."),
            new Replique("Le chauffeur", "Bon courage, John."),
        };
        [Tooltip("Stanley voit John au portail et l'appelle.")]
        [SerializeField] Replique[] appel =
        {
            new Replique("Stanley", "John ? C'est bien toi ? Viens par ici, sous le porche, que je te voie."),
        };
        [Tooltip("John s'éloigne ou traîne au lieu de venir voir son père : Stanley le rappelle (une réplique à la fois, dans l'ordre, puis on recommence).")]
        [SerializeField] Replique[] rappels =
        {
            new Replique("Stanley", "John ! Je suis là, sous le porche."),
            new Replique("Stanley", "Hé ! Où tu vas comme ça ? Viens d'abord dire bonjour à ton vieux père."),
            new Replique("Stanley", "Les poules attendront, fiston. Viens me voir."),
            new Replique("Stanley", "Alors, tu viens ?"),
        };
        [Tooltip("John part au milieu de la conversation : Stanley le rappelle (la conversation reprend à son retour).")]
        [SerializeField] Replique[] interruptions =
        {
            new Replique("Stanley", "Hé, je n'ai pas fini ! Reviens."),
            new Replique("Stanley", "John ! C'est important, écoute-moi."),
        };
        [Tooltip("Stanley attend devant le poulailler et John ne vient pas : il l'appelle (à tour de rôle).")]
        [SerializeField] Replique[] rappelsPoulailler =
        {
            new Replique("Stanley", "John ! Par ici, devant le poulailler."),
            new Replique("Stanley", "Allez, viens voir les poules."),
        };
        [Tooltip("La conversation, près de Stanley. Après la dernière, Stanley va devant le poulailler.")]
        [SerializeField] Replique[] conversation =
        {
            new Replique("Stanley", "Laisse-moi te regarder… Ça fait combien de temps ? Cinq ans ?"),
            new Replique("John", "Six, papa. Au téléphone, tu m'as dit que c'était urgent."),
            new Replique("Stanley", "Urgent… oui. Je ne vais pas te mentir, fiston : le ranch ne tient plus."),
            new Replique("Stanley", "Je dois de l'argent aux Hill. Beaucoup trop. Et chaque mois, ils reviennent frapper à ma porte."),
            new Replique("John", "Combien ?"),
            new Replique("Stanley", "Assez pour qu'ils prennent tout si je ne paie pas. Mes jambes ne suivent plus, John. J'ai besoin de toi."),
            new Replique("John", "Je suis là. Dis-moi par où commencer."),
            new Replique("Stanley", "Alors on commence tout de suite. Viens, je vais te montrer les poules."),
        };

        [Header("Commandes")]
        [SerializeField] Key touchePasser = Key.F9;

        // L'arrivée est finie (Terminee) quand John a rejoint Stanley devant le poulailler.
        enum Phase { Trajet, Libre, Conversation, Poulailler, Fini }
        Phase phase;

        bool heureFigeeAvant;
        float hauteurYeux;
        Coroutine voitureQuiRepart;

        void Start()
        {
            hauteurYeux = mains.CameraJoueur.localPosition.y;
            FigerJoueur();
            // Les actions de base se débloquent à mesure que Stanley les explique ; seule la barrière de la cour s'ouvre.
            ActionsJoueur.ToutBloquer();
            if (barriere) ActionsJoueur.Permettre(barriere);
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
            StartCoroutine(Trajet());
        }

        // ───── Le trajet : il regarde, il ne bouge pas ─────

        IEnumerator Trajet()
        {
            phase = Phase.Trajet;
            ui.Bandes(false, immediat: true);
            ui.Noir(1f);
            // Une image : l'inventaire a mis le seau de départ en main (son Start), on peut le ranger.
            yield return null;
            var inventaire = mains.Inventaire;
            if (inventaire && inventaire.CaseEnMain >= 0) inventaire.Choisir(inventaire.CaseEnMain);
            if (temps)
            {
                heureFigeeAvant = temps.HeureFigee;
                temps.HeureFigee = true;
            }
            Asseoir();
            if (barriere) barriere.Fermer();

            TrajetVoiture.PlacerAuDepart(voiture, arrivee);
            RegarderEnVoiture();
            StartCoroutine(ui.Fondu(0f, 1.5f));
            yield return Conduire(arrivee, sArreter: true);
            yield return Dire(chauffeur, () => true);
            ui.Taire();

            // Il descend ; la voiture repart.
            yield return ui.Fondu(1f, 0.3f);
            Descendre();
            yield return ui.Fondu(0f, 0.4f);
        }

        // Au sol, à côté de la portière, tourné vers la ferme : la main revient au joueur.
        void Descendre()
        {
            if (phase != Phase.Trajet) return;
            phase = Phase.Libre;
            ui.Taire();
            if (temps) temps.HeureFigee = heureFigeeAvant;

            Vector3 versFerme = (barriere ? barriere.Milieu : stanley.position) - descente.position;
            versFerme.y = 0f;
            LibererJoueur(descente.position, Quaternion.LookRotation(versFerme.sqrMagnitude > 0.01f ? versFerme : descente.forward), hauteurYeux);

            voitureQuiRepart = StartCoroutine(Repartir());
            StartCoroutine(Accueil());
        }

        // Dans la voiture : la caméra est sur le siège, la souris tourne la tête (dans la limite du cou).
        void RegarderEnVoiture() => RegarderDepuisSiege(siegePassager, sensibiliteSouris, teteMaxCote, teteMaxHaut);

        void LateUpdate()
        {
            if (phase == Phase.Trajet && voiture.gameObject.activeSelf) RegarderEnVoiture();
        }

        // ───── L'accueil : il est libre ─────

        IEnumerator Accueil()
        {
            // Stanley se balance en l'attendant ; il l'appelle quand John arrive au portail.
            Vector3 portail = barriere ? barriere.Milieu : stanley.position;
            yield return new WaitUntil(() => DistanceAPlat(joueur.transform.position, portail) < distancePortail
                                             || PresDeStanley(distancePortail));
            yield return Dire(appel, () => true);

            // John doit venir jusqu'à lui ; s'il va ailleurs, Stanley le rappelle.
            yield return AttendreEnRappelant(() => PresDeStanley(distanceStanley), rappels);

            // La première réplique : Stanley se lève, vient à lui et lui fait la bise. John ne marche plus (il regarde
            // où il veut) jusqu'à ce que Stanley recule.
            phase = Phase.Conversation;
            if (conversation.Length > 0)
            {
                mains.MiniJeuEnCours = true;
                var premiere = conversation[0];
                ui.Dire(premiere.qui, premiere.texte, attendre: false);
                float debut = Time.time;
                yield return Bise();
                mains.MiniJeuEnCours = false;
                float reste = debut + lecture + premiere.texte.Length * 0.02f - Time.time;
                if (reste > 0f) yield return new WaitForSeconds(reste);
            }

            // La suite ; s'il part au milieu, Stanley le rappelle et elle attend son retour.
            var suite = new Replique[Mathf.Max(0, conversation.Length - 1)];
            if (suite.Length > 0) Array.Copy(conversation, 1, suite, 0, suite.Length);
            yield return Dire(suite, () => PresDeStanley(distanceEcoute), interruptions);
            ui.Taire();
            if (allerAuPoulailler)
            {
                yield return AllerAuPoulailler();
                yield break;
            }
            // (2026-11-17, Benjamin : « il emmène le joueur dans son poulailler à lui » : plus rien chez Stanley) la conversation finie, l'arrivée
            // est finie : Stanley se lève et reste là ; l'étape suivante (il donne Ton terrain) commence.
            Lever();
            Terminer();
        }

        [Tooltip("Coché : à la fin de la conversation, Stanley emmène John devant SON poulailler (l'ancien tutoriel chez Stanley). Décoché " +
                 "(2026-11-17 : tout l'apprentissage se fait sur le terrain de John) : l'arrivée finit avec la conversation.")]
        [SerializeField] bool allerAuPoulailler;

        // Stanley va devant le poulailler ; c'est fini quand John l'y a rejoint (sinon, il l'appelle).
        IEnumerator AllerAuPoulailler()
        {
            phase = Phase.Poulailler;
            ui.Taire();
            Lever();
            // Encore sur le porche (la bise s'est faite là-haut) : il descend par les marches.
            if (piedDesMarches && stanley.position.y > piedDesMarches.position.y + 0.1f)
                yield return Aller(() => piedDesMarches.position);
            if (devantPoulailler)
            {
                yield return Aller(() => devantPoulailler.position);
                stanley.rotation = devantPoulailler.rotation;
            }
            else Debug.LogError("Ranch : tutoriel : le point « DevantPoulailler » manque (Tutoriel > CinematiqueArrivee) : " +
                                "reconstruis le tutoriel (Ranch > Construire le tutoriel). Stanley reste où il est.", this);
            yield return AttendreEnRappelant(() => PresDeStanley(distanceArrivee), rappelsPoulailler);
            ui.Taire();
            Terminer();
        }

        void Terminer()
        {
            if (phase == Phase.Fini) return;
            phase = Phase.Fini;
            Finir();
        }

        string objectifMontre;

        void Objectif(string texte)
        {
            if (texte == objectifMontre || Terminee) return;
            objectifMontre = texte;
            Objectifs.Ajouter(CleObjectif, texte);
        }

        void Update()
        {
            // Debout pendant la conversation, Stanley se tourne vers John.
            if (phase == Phase.Conversation && !stanleyMarche && !mains.MiniJeuEnCours && (!chaise || !chaise.OccupeeParUnPnj))
                RegarderJohn(120f);
            // La boussole : la barrière de la cour en descendant de voiture, puis Stanley (qui va devant le poulailler).
            // (2026-11-17, Benjamin : les missions = les OBJECTIFS, à gauche avec leur case ; la boussole ne montre que la flèche)
            if (phase == Phase.Libre) { Boussole.Viser(barriere && !barriere.Ouverte ? barriere.Milieu : stanley.position); Objectif("Rejoindre Stanley"); }
            else if (phase == Phase.Conversation) { Boussole.Viser(stanley.position); Objectif("Parler à Stanley"); }
            else if (phase == Phase.Poulailler)
            {
                Boussole.Viser(devantPoulailler ? devantPoulailler.position : stanley.position);
                Objectif("Suivre Stanley au poulailler");
            }
            // Pendant le trajet, rien ; une fois l'arrivée finie, ce sont les étapes suivantes qui s'en servent.
            else if (phase == Phase.Trajet) Boussole.Effacer();
            var clavier = Keyboard.current;
            if (clavier == null || !clavier[touchePasser].wasPressedThisFrame) return;
            PasserUneFois();
        }

        // Tout passer d'un coup (chargement d'une sauvegarde du tutoriel) : le trajet, puis la conversation.
        public override bool PasserMaintenant()
        {
            if (Terminee) return false;
            PasserUneFois();
            if (!Terminee) PasserUneFois();
            return true;
        }

        // [F9] : passe la phase en cours (le trajet, ou la conversation).
        void PasserUneFois()
        {
            switch (phase)
            {
                // Passer le trajet : John est déposé tout de suite.
                case Phase.Trajet:
                    StopAllCoroutines();
                    ui.Noir(0f);
                    Descendre();
                    if (voitureQuiRepart != null) StopCoroutine(voitureQuiRepart);
                    voiture.gameObject.SetActive(false);
                    break;
                // Passer la conversation : Stanley est déjà devant le poulailler.
                case Phase.Libre:
                case Phase.Conversation:
                case Phase.Poulailler:
                    StopAllCoroutines();
                    // Passée pendant la bise : John peut de nouveau marcher.
                    if (phase == Phase.Conversation) mains.MiniJeuEnCours = false;
                    stanleyMarche = false;
                    foreach (var c in stanley.GetComponentsInChildren<Collider>(true)) c.enabled = true;
                    if (voitureQuiRepart != null) voiture.gameObject.SetActive(false);
                    ui.Taire();
                    Lever();
                    if (allerAuPoulailler && devantPoulailler) stanley.SetPositionAndRotation(devantPoulailler.position, devantPoulailler.rotation);
                    // Passée : finie tout de suite (l'étape suivante commence, sans attendre que John le rejoigne).
                    Terminer();
                    break;
            }
        }


        // ───── La voiture ─────

        IEnumerator Conduire(Transform[] chemin, bool sArreter) =>
            TrajetVoiture.Conduire(voiture, chemin, sArreter, vitesseVoiture, virageVoiture, freinage);

        IEnumerator Repartir()
        {
            var chemin = new Transform[depart.Length + 1];
            chemin[0] = voiture;
            Array.Copy(depart, 0, chemin, 1, depart.Length);
            yield return Conduire(chemin, sArreter: false);
            voiture.gameObject.SetActive(false);
        }

        // ───── Stanley ─────

        void Asseoir()
        {
            if (!chaise) return;
            chaise.OccupeeParUnPnj = true;
            stanley.SetParent(chaise.Bascule, false);
            stanley.SetLocalPositionAndRotation(stanleySurChaise, Quaternion.identity);
        }

        void Lever()
        {
            if (!chaise || !chaise.OccupeeParUnPnj) return;
            chaise.OccupeeParUnPnj = false;
            stanley.SetParent(null, true);
            Vector3 sol = marcheStanley.Length > 0 ? marcheStanley[0].position : stanley.position;
            stanley.SetPositionAndRotation(sol, Quaternion.Euler(0f, chaise.transform.eulerAngles.y, 0f));
        }

        // ───── La bise ─────

        // Stanley se lève, vient devant John (par les marches du porche si John est dans la cour), lui fait la bise
        // d'un côté puis de l'autre, et recule d'un pas.
        IEnumerator Bise()
        {
            Lever();
            Vector3 john = joueur.transform.position;
            bool johnDansLaCour = marcheStanley.Length > 1 && john.y < marcheStanley[1].position.y - 0.1f;
            if (johnDansLaCour && piedDesMarches)
            {
                yield return Aller(() => marcheStanley[1].position);
                yield return Aller(() => piedDesMarches.position);
            }
            // Tout près de John : son corps ne doit pas le pousser (il le traverse le temps de la bise).
            var corpsStanley = stanley.GetComponentsInChildren<Collider>();
            foreach (var c in corpsStanley) c.enabled = false;
            yield return Aller(() => DevantJohn(distanceBise));
            yield return TournerVersJohn(0.3f);

            Vector3 position = stanley.position;
            Quaternion rotation = stanley.rotation;
            foreach (float cote in new[] { -1f, 1f })
            {
                yield return Pencher(position, rotation, cote, 0f, 1f);
                yield return new WaitForSeconds(0.25f);
                yield return Pencher(position, rotation, cote, 1f, 0f);
            }
            stanleyMarche = true;
            Vector3 recul = DevantJohn(distanceApresBise);
            while ((recul - stanley.position).sqrMagnitude > 0.0004f)
            {
                stanley.position = Vector3.MoveTowards(stanley.position, recul, vitesseStanley * 0.7f * Time.deltaTime);
                yield return null;
            }
            stanleyMarche = false;
            foreach (var c in corpsStanley) c.enabled = true;
        }

        // Le point à « distance » de John, du côté où est Stanley, à hauteur des pieds de John.
        Vector3 DevantJohn(float distance)
        {
            Vector3 john = joueur.transform.position;
            Vector3 sens = stanley.position - john;
            sens.y = 0f;
            if (sens.sqrMagnitude < 0.0001f) sens = joueur.transform.forward;
            return john + sens.normalized * distance;
        }

        IEnumerator TournerVersJohn(float duree)
        {
            for (float t = 0f; t < duree; t += Time.deltaTime)
            {
                RegarderJohn(720f);
                yield return null;
            }
        }

        // Il se penche vers la joue de John (« cote » : -1 à sa gauche, 1 à sa droite), de « de » à « vers » (0 droit,
        // 1 penché) : le haut du corps bascule en avant et un peu sur le côté, autour des pieds.
        IEnumerator Pencher(Vector3 position, Quaternion rotation, float cote, float de, float vers)
        {
            for (float t = 0f; t < dureeBise; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(de, vers, t / dureeBise);
                stanley.SetPositionAndRotation(position + rotation * new Vector3(cote * decalageBise, 0f, 0.08f) * k,
                    rotation * Quaternion.Euler(penchementBise * k, 0f, -cote * 4f * k));
                yield return null;
            }
            stanley.SetPositionAndRotation(position + rotation * new Vector3(cote * decalageBise, 0f, 0.08f) * vers,
                rotation * Quaternion.Euler(penchementBise * vers, 0f, -cote * 4f * vers));
        }
    }
}
