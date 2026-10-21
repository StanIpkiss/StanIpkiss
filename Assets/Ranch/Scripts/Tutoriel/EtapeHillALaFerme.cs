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

        protected override IEnumerator Deroulement()
        {
            // Sous le porche, Stanley parle à John.
            phase = Phase.Stanley;
            yield return Dire(conversation, () => PresDeStanley(distanceEcoute), interruptionsStanley);
            ui.Taire();

            // La voiture des Hill arrive (Stanley la voit) ; ils en descendent et viennent au porche, Stanley descend.
            phase = Phase.Hill;
            if (barriere) barriere.Ouvrir();
            var arrivee = StartCoroutine(Conduire(cheminArrivee));
            yield return Dire(voitureArrive, () => PresDeStanley(distanceEcoute), interruptionsStanley);
            ui.Taire();
            yield return arrivee;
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

            // Le trajet : John est assis dans leur voiture ; Hill parle.
            yield return ui.Fondu(1f, 0.6f);
            MonterDansLaVoiture();
            yield return ui.Fondu(0f, 0.6f);
            var route = StartCoroutine(Conduire(Depuis(voiture, cheminDomaine)));
            yield return Dire(trajet, () => true);
            ui.Taire();
            yield return route;

            // Au domaine : John descend, les Hill l'attendent.
            yield return ui.Fondu(1f, 0.4f);
            DeposerAuDomaine();
            yield return ui.Fondu(0f, 0.6f);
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
                voiture.SetPositionAndRotation(AuSol(arret.position), sens.sqrMagnitude > 0.01f ? Quaternion.LookRotation(sens) : voiture.rotation);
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
            stanleyMarche = false;
            ui.Noir(0f);
            if (enveloppe) enveloppe.gameObject.SetActive(false);
            if (piedDesMarches) stanley.SetPositionAndRotation(piedDesMarches.position, piedDesMarches.rotation);
            if (phase != Phase.Trajet) FigerJoueur();
            DeposerAuDomaine();
        }
    }
}
