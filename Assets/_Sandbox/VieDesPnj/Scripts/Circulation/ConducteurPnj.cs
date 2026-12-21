using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // UN PNJ QUI PREND SA VOITURE (étape 3 de la circulation, 2026-11-16 ; Benjamin : « aucun PNJ dans le pick-up ; fais un test avec un
    // PNJ qui monte dans le pick-up, s'arrête sur un parking, va dans une boutique ; un bouton de debug pour que je voie »).
    //   VersPortiere : il marche jusqu'à la portière conducteur (à gauche), par les trottoirs (Chemin + coût du réseau routier) ;
    //   Ouvre        : face à la portière, il l'ouvre (PieceOuvrante d'entrée) ;
    //   Monte        : il s'assoit au volant (PoseAssisePnj : bassin sur le siège, mains au volant), la portière se referme ;
    //   Roule        : il conduit (PiloteVehicule) jusqu'à la place visée ;
    //   Descend      : garé, il ouvre, descend à côté de la portière, la referme ;
    //   VersBoutique : il marche jusqu'à la boutique, entre par sa porte, va devant le comptoir ;
    //   DansBoutique : il y reste.
    // Toujours visible : il ne disparaît jamais (règle de Benjamin). Pendant qu'il est assis, son corps (CorpsPnj) ne le déplace pas et
    // ses colliders sont coupés (la voiture ne bute pas contre son conducteur).
    public class ConducteurPnj : MonoBehaviour
    {
        public enum Etape { Attend, VersPortiere, Ouvre, Monte, Roule, Descend, VersBoutique, DansBoutique, Echec }

        [Header("Le trajet (réglé par l'essai)")]
        public VehiculeAMoteur vehicule;
        public ReseauRoutier.Place place;
        [Tooltip("La boutique où il va après s'être garé (un commerce avec sa pièce « PieceRdc »).")]
        public Transform boutique;
        [Tooltip("Un AUTOMOBILISTE de la circulation (2026-11-16, Benjamin : « ajoute d'autres automobilistes ») : assis au volant dès le "
                 + "départ, il roule de destination en destination (un point d'une voie, tiré au hasard), sans jamais se garer.")]
        public bool enBoucle;
        [Tooltip("En boucle : la prochaine destination est tirée entre ces distances (m) de la voiture.")]
        public Vector2 distanceDestination = new Vector2(80f, 350f);

        [Header("Au volant (repères relatifs au volant « SteeringWheel » du véhicule)")]
        [Tooltip("Le bassin par rapport au volant : x à droite, y en haut, z en avant (m).")]
        [SerializeField] Vector3 bassinDepuisVolant = new Vector3(0f, -0.38f, -0.55f);
        [Tooltip("Écart des mains de chaque côté du centre du volant (m).")]
        [SerializeField] float ecartMains = 0.18f;
        [Tooltip("Debout à côté de la portière : à gauche du véhicule (m depuis son axe), et en avant de son centre (m).")]
        [SerializeField] Vector2 aCotePortiere = new Vector2(1.7f, 0.4f);

        [Header("Bloqué (2026-11-17, audit : une voiture bloquée laissait son PNJ assis pour toujours)")]
        [Tooltip("Arrêté depuis ce temps (s) derrière un obstacle ou à un carrefour : il laisse la voiture là, descend et finit à pied "
                 + "(pas pour un automobiliste en boucle).")]
        [SerializeField] float abandonBloque = 20f;
        [Tooltip("Automobiliste en boucle sans itinéraire : il réessaie après ce temps (s) au lieu d'abandonner pour toujours.")]
        [SerializeField] float reessaiItineraire = 5f;

        [Header("Lecture (en Play)")]
        [SerializeField] Etape etape;
        [SerializeField] string detail;

        public Etape EtapeEnCours => etape;
        // En route, le texte (état du pilote, vitesse) n'est fabriqué qu'à la lecture, pas à chaque image ; le champ « detail » de
        // l'inspecteur garde alors le dernier texte posé à un changement d'étape.
        public string Detail => detailEnRoute && etape == Etape.Roule && pilote && vehicule ? TexteEnRoute() : detail;
        bool detailEnRoute;
        string TexteEnRoute() => $"roule : {pilote.Etat}, {vehicule.Vitesse * 3.6f:0} km/h";
        // Le dernier trajet s'est fini garé sur sa place (faux : bloqué ou sans itinéraire, la voiture est restée où elle était).
        public bool Gare { get; private set; }

        CorpsPnj corps;
        PoseAssisePnj pose;
        PiloteVehicule pilote;
        PieceOuvrante portiere;
        Transform volant, assise, mainG, mainD;
        Transform[] ignores;
        readonly List<Vector3> chemin = new List<Vector3>();
        float finEtape;

        void Start()
        {
            corps = CorpsPnj.De(transform);
            // sans véhicule : il attend qu'on lui demande un trajet (Conduire : le cerveau d'un habitant)
            if (!vehicule || !Preparer(vehicule)) return;
            if (enBoucle) { Monter(); if (place == null) place = NouvelleDestination(); }
            else AllerALaPortiere();
        }

        // Ce véhicule : son pilote, sa portière, son volant, les repères du conducteur (accrochés au véhicule, faits une fois).
        bool Preparer(VehiculeAMoteur v)
        {
            vehicule = v;
            blocage = null;
            if (!corps) corps = CorpsPnj.De(transform);
            pilote = vehicule.GetComponent<PiloteVehicule>() ? vehicule.GetComponent<PiloteVehicule>() : vehicule.gameObject.AddComponent<PiloteVehicule>();
            portiere = null;
            foreach (var p in vehicule.GetComponentsInChildren<PieceOuvrante>(true)) if (p.Entree) { portiere = p; break; }
            volant = null;
            foreach (var t in vehicule.GetComponentsInChildren<Transform>(true)) if (t.name == "SteeringWheel") { volant = t; break; }
            if (!volant) { Echouer("le véhicule n'a pas de volant (SteeringWheel)"); return false; }
            assise = Repere("AssiseConducteur", volant.position + vehicule.transform.TransformVector(bassinDepuisVolant), vehicule.transform.forward);
            mainG = Repere("MainGaucheVolant", volant.position - vehicule.transform.right * ecartMains, vehicule.transform.forward);
            mainD = Repere("MainDroiteVolant", volant.position + vehicule.transform.right * ecartMains, vehicule.transform.forward);
            var ignorer = new List<Transform> { transform };
            foreach (var porte in FindObjectsByType<Porte>(FindObjectsSortMode.None)) ignorer.Add(porte.transform);
            ignores = ignorer.ToArray();
            return true;
        }

        Transform Repere(string nom, Vector3 position, Vector3 avant)
        {
            // accrochés à la carrosserie posée sur la route (RouesAuSol) : le conducteur descend et penche avec elle
            var sol = vehicule.GetComponent<RouesAuSol>();
            var parent = sol && sol.Modele ? sol.Modele : vehicule.transform;
            var deja = parent.Find(nom);
            if (deja) return deja;
            var t = new GameObject(nom).transform;
            t.SetParent(parent, true);
            t.SetPositionAndRotation(position, Quaternion.LookRotation(avant));
            return t;
        }

        // ───── Un TRAJET EN VOITURE demandé par le cerveau (étape 4, 2026-11-16, Benjamin : « le cerveau prend sa voiture ») ─────
        // Il est déjà à côté de sa portière (le cerveau l'y a mené, en sortant de chez lui par sa porte) : il ouvre, monte, sort de sa
        // place (en marche arrière s'il le faut), roule, se gare sur « p », descend, referme ; puis « descendu » rend la main au cerveau.
        System.Action apresDescente;

        public bool Conduire(VehiculeAMoteur v, ReseauRoutier.Place p, System.Action descendu)
        {
            if (!v || p == null || !Preparer(v)) return false;
            place = p;
            enBoucle = false;
            boutique = null;
            apresDescente = descendu;
            Gare = false;
            if (Vector3.ProjectOnPlane(APortiere - transform.position, Vector3.up).magnitude < 2.5f)
            {
                corps.Arreter();
                if (portiere && !portiere.Ouverte) portiere.Basculer();
                Passer(Etape.Ouvre, "ouvre la portière", 0.7f);
            }
            else AllerALaPortiere();
            return true;
        }

        // Où il se tient pour monter : à côté de la portière conducteur de ce véhicule.
        public static Vector3 PointPortiere(VehiculeAMoteur v, float cote = 1.7f, float avance = 0.4f) =>
            QuartierResidentiel.AuSol(v.transform.position - v.transform.right * cote + v.transform.forward * avance, v.transform.position.y);

        // Tout arrêter (la nuit sautée) : il sort de la voiture là où elle est, la voiture s'arrête.
        public void Annuler()
        {
            if (pose && pose.enabled)
            {
                pose.enabled = false;
                transform.SetParent(null, true);
                if (corps) corps.enabled = true;
                Colliders(true);
            }
            if (pilote) pilote.Arreter();
            apresDescente = null;
            etape = Etape.Attend;
            detail = "";
            detailEnRoute = false;
        }

        // En boucle : un point d'une voie (tronçon de plus de 40 m, à 15 m de ses bouts), entre distanceDestination.x et .y de la voiture.
        ReseauRoutier.Place NouvelleDestination()
        {
            var reseau = ReseauRoutier.Charge;
            if (!reseau) return null;
            for (int essai = 0; essai < 40; essai++)
            {
                int t = Random.Range(0, reseau.troncons.Count);
                var tr = reseau.troncons[t];
                if (tr.longueur < 40f) continue;
                bool versB = Random.value < 0.5f;
                float s = Random.Range(15f, tr.longueur - 15f);
                Vector3 position = reseau.SurVoie(t, versB, s);
                float d = Vector3.ProjectOnPlane(position - vehicule.transform.position, Vector3.up).magnitude;
                if (d < distanceDestination.x || d > distanceDestination.y) continue;
                reseau.SurAxe(t, s, out var dir);
                if (!versB) dir = -dir;
                return new ReseauRoutier.Place
                {
                    genre = ReseauRoutier.GenrePlace.Rue, position = position, cap = Quaternion.LookRotation(dir).eulerAngles.y,
                    acces = position, troncon = t, versB = versB,
                };
            }
            return null;
        }

        Vector3 APortiere => vehicule.transform.position - vehicule.transform.right * aCotePortiere.x + vehicule.transform.forward * aCotePortiere.y;

        void Update()
        {
            switch (etape)
            {
                case Etape.VersPortiere:
                    if (corps.Arrive) { if (portiere && !portiere.Ouverte) portiere.Basculer(); Passer(Etape.Ouvre, "ouvre la portière", 0.7f); break; }
                    Suivre("la portière", APortiere, 20f, gardeFouPortiere ??= GardeFouPortiere);
                    break;
                case Etape.Ouvre:
                    if (Time.time >= finEtape) Monter();
                    break;
                case Etape.Monte:
                    if (Time.time >= finEtape)
                    {
                        if (portiere && portiere.Ouverte) portiere.FermerDoucement();
                        // en boucle : une autre destination tant qu'il n'y a pas d'itinéraire (quelques essais)
                        for (int essai = 0; enBoucle && essai < 5 && (place == null || !pilote.Aller(place)); essai++) place = NouvelleDestination();
                        if (place != null && (pilote.Actif || pilote.Aller(place))) Passer(Etape.Roule, $"roule vers {(enBoucle ? "une destination" : $"une place « {place.genre} »")} ({pilote.Points.Count} points)", 0f);
                        // (2026-11-17, audit) automobiliste : il réessaie plus tard (avant : échec pour toujours après 5 essais)
                        else if (enBoucle) { place = null; Passer(Etape.Monte, $"pas d'itinéraire : réessaie dans {reessaiItineraire:0} s", reessaiItineraire); }
                        // un trajet du cerveau : il redescend et lui rend la main (avant : assis au volant pour toujours)
                        else if (apresDescente != null) DescendreSansSeGarer("pas d'itinéraire jusqu'à la place");
                        else Echouer("pas d'itinéraire jusqu'à la place");
                    }
                    break;
                case Etape.Roule:
                    if (!blocage) SurveillerLeJoueur();
                    if (blocage.EnCours) break;
                    detailEnRoute = true;   // (le texte « roule : … » se fabrique dans Detail)
                    if (pilote.Arrive && enBoucle)
                    {
                        place = NouvelleDestination();
                        if (place != null && pilote.Aller(place)) Passer(Etape.Roule, "repart vers une autre destination", 0f);
                        break;
                    }
                    if (pilote.Arrive) { Gare = true; if (portiere && !portiere.Ouverte) portiere.Basculer(); Passer(Etape.Descend, "garé, ouvre la portière", 0.7f); break; }
                    // bloqué trop longtemps (un obstacle devant, un carrefour qui ne se libère pas) : il laisse la voiture là
                    if (!enBoucle && pilote.AttenteDevant > abandonBloque)
                        DescendreSansSeGarer($"bloqué depuis {pilote.AttenteDevant:0} s ({pilote.Etat}{(pilote.Obstacle != null ? $", « {pilote.Obstacle} »" : "")})");
                    break;
                case Etape.Descend:
                    if (Time.time >= finEtape) Descendre();
                    break;
                case Etape.VersBoutique:
                    if (portiere && portiere.Ouverte && Time.time >= finEtape) portiere.FermerDoucement();
                    if (corps.Arrive) { Passer(Etape.DansBoutique, $"dans la boutique ({boutique.name})", 0f); break; }
                    Suivre("la boutique", butMarche, 60f, null);
                    break;
            }
        }

        // Le garde-fou de la marche vers la portière : un seul délégué gardé (la lambda en refabriquait un à chaque image).
        System.Action gardeFouPortiere;

        void GardeFouPortiere()
        {
            // garde-fou : posé à la portière, la suite se joue quand même
            corps.Teleporter(QuartierResidentiel.AuSol(APortiere, vehicule.transform.position.y), vehicule.transform.right);
            if (portiere && !portiere.Ouverte) portiere.Basculer();
            Passer(Etape.Ouvre, "ouvre la portière (posé là par le garde-fou)", 0.7f);
        }

        // (mesure) à pied : toutes les 3 s, ce qui reste ; au-delà de « limite » s, les chiffres de son corps, puis le garde-fou
        float prochaineMesure, debutEtape;
        Vector3 butMarche;
        bool limiteDite;

        void Suivre(string vers, Vector3 but, float limite, System.Action gardeFou)
        {
            if (Time.time < prochaineMesure) return;
            prochaineMesure = Time.time + 3f;
            float reste = Vector3.ProjectOnPlane(but - transform.position, Vector3.up).magnitude;
            detail = $"marche vers {vers} : {reste:0.0} m, {corps.Vitesse:0.0} m/s";
            if (Time.time - debutEtape < limite || limiteDite) return;
            limiteDite = true;
            Debug.LogWarning($"Circulation (PNJ en voiture) : {name} n'arrive pas à {vers} en {limite:0} s : reste {reste:0.0} m, vitesse {corps.Vitesse:0.00} m/s, "
                             + $"chemin fini {corps.CheminFini}, marche {corps.Marche}, suspendu {corps.Suspendu}, corps actif {corps.enabled}, "
                             + $"{chemin.Count} points de chemin, but libre {Chemin.Libre(but, 0.3f, ignores)}.", this);
            gardeFou?.Invoke();
        }

        void Passer(Etape e, string quoi, float duree)
        {
            debutEtape = Time.time;
            limiteDite = false;
            etape = e;
            detail = quoi;
            detailEnRoute = false;
            finEtape = Time.time + duree;
            Debug.Log($"Circulation (PNJ en voiture) : {name} — {quoi}.", this);
        }

        // Il ne se gare pas (bloqué, pas d'itinéraire) : frein à main là où il est, il ouvre, descend (Descendre : le cerveau reprend la
        // main et le mène à pied ; l'essai : la boutique). La voiture reste là ; Gare reste faux.
        void DescendreSansSeGarer(string pourquoi)
        {
            Debug.LogWarning($"Circulation (PNJ en voiture) : {name} — {pourquoi} : il laisse la voiture là et finit à pied.", this);
            if (pilote) pilote.Arreter();
            Gare = false;
            if (portiere && !portiere.Ouverte) portiere.Basculer();
            Passer(Etape.Descend, $"{pourquoi} : descend", 0.7f);
        }

        void Echouer(string pourquoi)
        {
            etape = Etape.Echec;
            detail = pourquoi;
            detailEnRoute = false;
            Debug.LogWarning($"Circulation (PNJ en voiture) : {name} — ÉCHEC : {pourquoi}.", this);
        }

        void AllerALaPortiere()
        {
            Vector3 but = QuartierResidentiel.AuSol(APortiere, vehicule.transform.position.y);
            if (!Trajet(transform.position, but)) { chemin.Clear(); chemin.Add(but); }
            corps.SuivreChemin(chemin, vehicule.transform.right);   // face à la portière
            Passer(Etape.VersPortiere, "marche jusqu'à la portière", 0f);
        }

        // ───── LE JOUEUR BLOQUE SA VOITURE (2026-12-21 ; EquipageBloque, Agacement) : il descend le lui dire, puis il remonte et repart. ─────
        EquipageBloque blocage;

        void SurveillerLeJoueur()
        {
            blocage = EquipageBloque.Sur(vehicule);
            // (2026-12-21, Benjamin : « elle peut dévier sa trajectoire, mais pas venir à chaque fois ») il essaie d'abord de passer à côté ; il ne descend
            // qu'au bout de 6 s, si ça n'a rien donné
            bool aCote = false;
            float finACote = 0f;
            blocage.Arrete = () =>
            {
                bool arrete = etape == Etape.Roule && pilote && pilote.AttenteDevant > 0f && pilote.Obstacle != null;
                if (arrete && pilote.AttenteDevant > 1.5f && !pilote.Evite && blocage.JoueurDansLePassage()) { pilote.Evite = aCote = true; finACote = Time.time + 8f; }
                else if (aCote && Time.time > finACote && pilote && !arrete) pilote.Evite = aCote = false;
                return arrete && pilote.AttenteDevant > 6f;
            };
            blocage.Descendre = () =>
            {
                if (!pose || !pose.enabled) return null;
                if (portiere && !portiere.Ouverte) portiere.Basculer();
                Sortir();
                return transform;
            };
            blocage.Remonter = _ => Remonter();
        }

        System.Collections.IEnumerator Remonter()
        {
            if (etape != Etape.Roule) yield break;   // (la nuit sautée : Annuler)
            var vie = Vie.De(this);
            if (vie.Mort) { pilote.Arreter(); Echouer("mort : sa voiture reste là"); yield break; }
            Vector3 but = QuartierResidentiel.AuSol(APortiere, vehicule.transform.position.y);
            if (!Trajet(transform.position, but)) { chemin.Clear(); chemin.Add(but); }
            corps.SuivreChemin(chemin, vehicule.transform.right);
            yield return null;
            for (float limite = Time.time + 20f; !corps.Arrive && Time.time < limite;) yield return null;
            Installer();
            yield return new WaitForSeconds(0.8f);
            if (portiere && portiere.Ouverte) portiere.FermerDoucement();
        }

        void Monter()
        {
            Installer();
            Passer(Etape.Monte, "s'assoit au volant", 0.8f);
        }

        void Installer()
        {
            corps.Arreter();
            corps.enabled = false;
            Colliders(false);
            transform.SetParent(vehicule.transform, true);
            transform.SetPositionAndRotation(assise.position, assise.rotation);
            pose = GetComponent<PoseAssisePnj>() ? GetComponent<PoseAssisePnj>() : gameObject.AddComponent<PoseAssisePnj>();
            pose.assise = assise;
            pose.mainGauche = mainG;
            pose.mainDroite = mainD;
            pose.enabled = true;
        }

        Vector3 Sortir()
        {
            pose.enabled = false;
            transform.SetParent(null, true);
            corps.enabled = true;
            Vector3 dehors = QuartierResidentiel.AuSol(APortiere, vehicule.transform.position.y);
            corps.Teleporter(dehors, -vehicule.transform.right);
            Colliders(true);
            return dehors;
        }

        void Descendre()
        {
            Vector3 dehors = Sortir();
            // un trajet du cerveau : il rend la main (le cerveau le mène à pied jusqu'à son action)
            if (apresDescente != null)
            {
                if (portiere && portiere.Ouverte) portiere.FermerDoucement();
                var suite = apresDescente;
                apresDescente = null;
                etape = Etape.Attend;
                detail = "descendu de sa voiture";
                suite();
                return;
            }
            // la boutique : devant sa porte, à l'intérieur, devant le comptoir (côté client)
            var piece = boutique ? boutique.Find("PieceRdc") : null;
            var porteDehors = piece ? piece.Find("PorteDehors") : null;
            var porteDedans = piece ? piece.Find("PorteDedans") : null;
            var comptoir = piece ? piece.Find("PlaceCommercant") : null;
            if (!porteDehors || !porteDedans || !comptoir) { Echouer("la boutique n'a pas de pièce aménagée"); return; }
            Vector3 client = comptoir.position + comptoir.forward * 2.1f;
            chemin.Clear();
            var morceau = new List<Vector3>();
            if (Trajet(dehors, porteDehors.position)) morceau.AddRange(chemin); else morceau.Add(porteDehors.position);
            morceau.Add(porteDedans.position);
            if (Trajet(porteDedans.position, client)) morceau.AddRange(chemin); else morceau.Add(client);
            corps.SuivreChemin(morceau, -comptoir.forward);   // face au comptoir
            butMarche = client;
            Passer(Etape.VersBoutique, $"descend et marche jusqu'à {boutique.name}", 1.2f);
        }

        bool Trajet(Vector3 a, Vector3 b)
        {
            var reseau = ReseauRoutier.Charge;
            System.Func<Vector3, float> cout = reseau ? reseau.CoutPieton : null;
            if (Chemin.Trouver(a, b, 0.3f, ignores, chemin, cout) && chemin.Count > 0) return true;
            return Chemin.Trouver(a, b, 0.3f, ignores, chemin) && chemin.Count > 0;
        }

        void Colliders(bool oui)
        {
            foreach (var c in GetComponentsInChildren<Collider>(true)) c.enabled = oui;
        }
    }
}
