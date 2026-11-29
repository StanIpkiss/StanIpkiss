using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // LA MISSION DES REED : leur ramener une voiture, ils effacent la dette (Docs/VolReed.md). REFAITE SIMPLE le 2026-11-29 (Benjamin :
    // « la seule voiture utilisable c'est le pick-up, utilise-le ; il faudra juste prendre la voiture et la ramener aux Reed ; pas de vol
    // où un PNJ ne doit pas nous voir, on reste simple ») — avant : une voiture de décor à voler, une portière à forcer, des témoins :
    //  - le joueur demande de l'aide pour sa dette au CHEF des Reed ; son dialogue : « Les Reed confient le vol d'une voiture » (le nom des
    //    cartes ne change pas : ses dialogues restent branchés) ;
    //  - la voiture (`ReglagesRanch.voitureMissionReed` : le pick-up 4x4) est POSÉE dans l'allée d'une maison du quartier tirée au hasard,
    //    ouverte ;
    //  - 1er objectif « Récupérer la voiture » : coché quand il monte dedans ;
    //  - 2e objectif « Ramener la voiture au chef des Reed » : un ANNEAU JAUNE au sol devant le chef ; garée dedans (il en est descendu) :
    //    LIVRÉE, le chef vient lui parler et la prend (« Les Reed prennent la voiture ») : TOUTE la dette est effacée (Dette.EffacerParReed),
    //    Reed + `gainReedVolVoiture` ; la voiture reste chez eux, on ne la conduit plus ;
    //  - chaque tâche a son lieu sur la boussole ; la dette payée ou rachetée autrement avant : la mission est annulée.
    // Posé tout seul dans les scènes de la dette.
    public class VolReed : MonoBehaviour
    {
        // (sauvé en nombre : toujours ajouter à la fin ; AVoler = « à récupérer » depuis le 2026-11-29)
        public enum Etat { Aucun, AVoler, Reussi, Annule, ARamener, Livree }

        const string CleVoler = "reed_voler", TexteVoler = "Récupérer la voiture";
        const string CleRamener = "reed_ramener", TexteRamener = "Ramener la voiture au chef des Reed";
        const string NomVoiture = "Voiture pour les Reed";

        static VolReed instance;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Oublier() => instance = null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Brancher() => PoseAutomatique.Abonner<VolReed>("Vol pour les Reed", scene =>
        {
            var r = ReglagesRanch.Charges;
            return r && r.scenesAvecDette != null && System.Array.IndexOf(r.scenesAvecDette, scene.name) >= 0;
        });

        [Header("État (lecture en Play)")]
        [SerializeField] Etat etat;
        [Tooltip("La maison (numéro du « Lot » du quartier résidentiel) devant laquelle la voiture a été posée.")]
        [SerializeField] int maison = -1;

        Vehicule voiture;
        Transform chef;
        AnneauSol anneau;
        Vector3 place;

        static ReglagesRanch Reglages => ReglagesRanch.Charges;

        // ───── Ce que le reste du jeu lit ─────

        public static Etat EtatActuel => instance ? instance.etat : Etat.Aucun;
        // La voiture peut être confiée : pas déjà en cours (c'est le CONTRAT des Reed qui la confie, ContratReed.Accepter ; 2026-11-29).
        public static bool PeutConfier => instance && instance.etat != Etat.AVoler && instance.etat != Etat.ARamener && instance.etat != Etat.Livree;
        public static bool Livree => instance && instance.etat == Etat.Livree;
        public static int Maison => instance ? instance.maison : -1;
        public static Vehicule Voiture => instance ? instance.voiture : null;
        // La voiture de la mission (la sauvegarde des véhicules conduits la laisse : elle est sauvée ici).
        public static bool EstSaVoiture(Vehicule v) => v && instance && v == instance.voiture;

        // Le chef des Reed confie la mission (dialogue) : la voiture posée devant une maison au hasard.
        public static bool Confier()
        {
            if (!PeutConfier) return false;
            var lots = QuartierResidentiel.Lots();
            if (lots.Count == 0) { Debug.LogWarning("Ranch : mission des Reed : pas de quartier résidentiel (« Lot ») dans la scène."); return false; }
            int numero = Random.Range(0, lots.Count);
            if (!instance.PoserVoitureALaMaison(numero)) return false;
            instance.maison = numero;
            instance.etat = Etat.AVoler;
            Objectifs.Ajouter(CleVoler, TexteVoler);
            Debug.Log($"Ranch : mission des Reed : la voiture est devant la maison {numero} ({lots[numero].name}).");
            return true;
        }

        // Le chef prend la voiture garée devant lui (son dialogue) : la dette est effacée.
        public static bool PrendreVoiture()
        {
            if (!Livree) return false;
            instance.Reussir();
            return true;
        }

        // La voiture dans l'allée du garage de la maison (repère du lot : allée en (5, 0, 5,75), voiture garée vers (5, 0, 6,8)), le nez
        // vers la maison.
        bool PoserVoitureALaMaison(int numero)
        {
            var lot = QuartierResidentiel.Lot(numero);
            if (!lot) return false;
            var ou = QuartierResidentiel.AuSol(lot.TransformPoint(new Vector3(5f, 0f, 6.8f)), lot.position.y);
            return PoserVoiture(ou, Quaternion.LookRotation(-lot.forward, Vector3.up));
        }

        bool PoserVoiture(Vector3 ou, Quaternion rotation)
        {
            RetirerVoiture();
            var modele = Reglages ? Reglages.voitureMissionReed : null;
            if (!modele)
            {
                Debug.LogWarning("Ranch : mission des Reed : pas de voiture à poser (ReglagesRanch > Les Reed > Voiture Mission Reed ; le pick-up 4x4 s'y met tout seul à l'ouverture de l'éditeur).");
                return false;
            }
            var o = Instantiate(modele, ou + Vector3.up * 0.05f, rotation);
            o.name = NomVoiture;
            voiture = o.GetComponentInChildren<Vehicule>();
            if (!voiture) { Destroy(o); Debug.LogWarning("Ranch : mission des Reed : la voiture des réglages n'est pas un véhicule."); return false; }
            return true;
        }

        void RetirerVoiture()
        {
            if (!voiture) return;
            var mains = FindAnyObjectByType<Mains>();
            if (mains && mains.Vehicule == voiture) voiture.Descendre();
            Destroy(voiture.gameObject);
            voiture = null;
        }

        // ───── Chaque image ─────

        void Awake()
        {
            if (instance && instance != this) { Destroy(this); return; }
            instance = this;
        }

        void OnDestroy()
        {
            if (instance == this) instance = null;
        }

        void Update()
        {
            if (etat != Etat.AVoler && etat != Etat.ARamener && etat != Etat.Livree) return;
            // (annulé, raté, dette réglée : c'est le contrat des Reed qui l'arrête : VolReed.Arreter)
            if (!voiture) return;

            if (etat == Etat.AVoler)
            {
                Viser(voiture.transform.position);
                if (voiture.EstConduite)
                {
                    // il est dedans : récupérée ; maintenant, la ramener
                    Objectifs.Cocher(CleVoler);
                    Objectifs.Ajouter(CleRamener, TexteRamener);
                    etat = Etat.ARamener;
                }
                return;
            }

            if (!TrouverChef()) return;
            if (!anneau) anneau = AnneauSol.Creer(place, RayonPlace, new Color(1f, 0.85f, 0.2f));   // où garer la voiture
            bool garee = !voiture.EstConduite && Vector3.ProjectOnPlane(voiture.transform.position - place, Vector3.up).magnitude <= RayonPlace;
            if (etat == Etat.ARamener)
            {
                Viser(voiture.EstConduite ? place : voiture.transform.position);
                if (garee)
                {
                    // ramenée : l'objectif se coche tout de suite ; le chef la voit, vient vers le joueur et lui parle
                    etat = Etat.Livree;
                    Objectifs.Cocher(CleRamener);
                    VenirVoir();
                }
            }
            else
            {
                if (!garee)
                {
                    // il est reparti avec : de nouveau à ramener
                    etat = Etat.ARamener;
                    aborde = true;
                    Objectifs.Ajouter(CleRamener, TexteRamener);
                }
                else if (!aborde) Aborder();
            }
        }

        // ───── Le chef vient voir la voiture ─────

        bool aborde;
        float venuA;

        Transform Joueur
        {
            get
            {
                var mains = FindAnyObjectByType<Mains>();
                return mains ? (mains.Joueur ? mains.Joueur.transform : mains.transform) : null;
            }
        }

        // Il marche jusqu'à 1,6 m du joueur (CorpsPnj : la base des déplacements), face à lui.
        void VenirVoir()
        {
            aborde = false;
            venuA = Time.time;
            var joueur = Joueur;
            if (!joueur) return;
            var vers = Vector3.ProjectOnPlane(chef.position - joueur.position, Vector3.up);
            if (vers.magnitude < 2.2f) return;   // déjà tout près
            var but = joueur.position + vers.normalized * 1.6f;
            but.y = chef.position.y;
            CorpsPnj.De(chef).AllerA(but, -vers);
        }

        // Arrivé (ou au bout de 10 s), le joueur assez près et libre : il lui parle (son dialogue : « Voiture garée devant le chef »).
        void Aborder()
        {
            var corps = CorpsPnj.De(chef);
            if (!corps.Arrive && Time.time - venuA < 10f) return;
            var mains = FindAnyObjectByType<Mains>();
            var joueur = Joueur;
            if (!mains || !joueur || mains.Vehicule) return;
            float distance = Vector3.ProjectOnPlane(joueur.position - chef.position, Vector3.up).magnitude;
            if (distance > (Reglages ? Reglages.distanceConversation + 1.5f : 4f)) return;
            var dialogue = chef.GetComponentInChildren<DialoguePnj>();
            if (!dialogue || !dialogue.PeutParler) return;
            aborde = true;
            var vendeur = chef.GetComponent<VendeurMenu>();
            if (vendeur) vendeur.Aborder(mains);
            else dialogue.Interagir(mains);
        }

        float RayonPlace => Reglages ? Reglages.rayonPlaceChefReed : 3.5f;

        // Le chef des Reed : le PNJ dont le dialogue est `dialogueChefReed` ; sa place (l'anneau jaune) devant lui.
        bool TrouverChef()
        {
            if (chef) return true;
            string titre = Reglages ? Reglages.dialogueChefReed : "ChefDesReed";
            foreach (var d in FindObjectsByType<DialoguePnj>(FindObjectsSortMode.None))
            {
                if (d.Noeud != titre) continue;
                chef = DialoguePnj.RacineDe(d.transform);
                break;
            }
            // (pas encore de DialoguePnj : il est posé à la 1re conversation) sa fiche, dont le dialogue est celui du chef
            if (!chef)
                foreach (var a in FindObjectsByType<ApparencePnj>(FindObjectsSortMode.None))
                    if (a.Profil && a.Profil.dialogue && (a.Profil.dialogue.Titre == titre || a.Profil.dialogue.titre == titre))
                    {
                        chef = DialoguePnj.RacineDe(a.transform);
                        break;
                    }
            if (!chef) return false;
            var avant = OrientationPnj.Avant(chef.GetComponentInChildren<Animator>(), chef);
            // le sol devant lui, à sa hauteur (pas un toit ou un auvent au-dessus)
            place = chef.position + avant * (Reglages ? Reglages.distancePlaceChefReed : 7f);
            AnneauSol.SolPres(ref place, chef.position.y);
            return true;
        }

        // Le chef des Reed (null : pas dans la scène) : la fenêtre de debug y téléporte.
        public static Transform Chef => instance && instance.TrouverChef() ? instance.chef : null;

        // Le lieu de la tâche en cours, sur la boussole : la voiture à récupérer, puis la place devant le chef (la voiture, s'il en est
        // descendu ailleurs).
        void Viser(Vector3 point) => Objectifs.Placer(etat == Etat.AVoler ? CleVoler : CleRamener, point);

        void Finir()
        {
            if (anneau) Destroy(anneau.gameObject);
            anneau = null;
        }

        // Le chef a la voiture : c'est UN des 3 services du contrat des Reed (2026-11-29 : la dette est effacée à la fin du contrat, le
        // statut au bilan du contrat).
        void Reussir()
        {
            etat = Etat.Reussi;
            Finir();
            if (Objectifs.Affiche(CleVoler) && !Objectifs.Coche(CleVoler)) Objectifs.Cocher(CleVoler);
            if (Objectifs.Affiche(CleRamener) && !Objectifs.Coche(CleRamener)) Objectifs.Cocher(CleRamener);   // (déjà coché à la livraison d'habitude)
            if (voiture) voiture.HorsService = "C'est la voiture des Reed maintenant";   // ils la gardent : on ne monte plus dedans
            ContratReed.ServiceReussi(ServiceReed.Voiture);
            Debug.Log("Ranch : les Reed ont la voiture (service du contrat).");
        }

        // Le contrat des Reed s'arrête (annulé, raté, dette réglée) : la voiture pas encore rendue est retirée (si personne n'est dedans),
        // ses objectifs barrés (raté) ou retirés ; la mission redevient possible (un autre contrat).
        public static void Arreter(bool rate)
        {
            if (!instance) return;
            bool enCours = instance.etat == Etat.AVoler || instance.etat == Etat.ARamener || instance.etat == Etat.Livree;
            if (enCours)
            {
                instance.Finir();
                foreach (var (cle, texte) in new[] { (CleVoler, TexteVoler), (CleRamener, TexteRamener) })
                {
                    if (!Objectifs.Affiche(cle) || Objectifs.Coche(cle)) continue;
                    if (rate) Objectifs.Echouer(cle, texte);
                    else Objectifs.Retirer(cle);
                }
                if (instance.voiture && !instance.voiture.EstConduite) instance.RetirerVoiture();
            }
            // (déjà rendue : elle reste chez les Reed, inutilisable ; la mission pourra être reconfiée par un autre contrat)
            instance.etat = Etat.Aucun;
            instance.maison = -1;
        }

        // Essai ([F8]) : comme si le chef avait pris la voiture.
        public static void EssaiTerminer()
        {
            if (instance && instance.etat != Etat.Reussi) instance.Reussir();
        }

        // ───── Essais, étape par étape (VolReedEditeur, et la fenêtre de debug [F8]) ─────

        public string EssaiResume
        {
            get
            {
                string s = $"État : {etat}";
                if (maison >= 0) s += $" ; maison {maison}";
                s += voiture ? (voiture.EstConduite ? " ; voiture conduite" : " ; voiture garée") : " ; pas de voiture";
                s += TrouverChef() ? " ; chef trouvé" : $" ; PAS de chef (aucun PNJ au dialogue « {(Reglages ? Reglages.dialogueChefReed : "ChefDesReed")} »)";
                s += Dette.Existe ? $" ; dette {Dette.Restant} $" + (Dette.EffaceeParReed ? " (effacée par les Reed)" : Dette.Rachetee ? " (rachetée par les Fox)" : "") : " ; pas de dette ici";
                return s;
            }
        }

        static Mains EssaiMains => FindAnyObjectByType<Mains>();

        // Pose le joueur ici (il descend de son véhicule d'abord).
        static void EssaiPoserJoueur(Vector3 position, Vector3 regard)
        {
            var mains = EssaiMains;
            if (!mains || !mains.Joueur) return;
            if (mains.Vehicule) mains.Vehicule.Descendre();
            var corps = mains.Joueur.GetComponent<CharacterController>();
            if (corps) corps.enabled = false;
            mains.Joueur.transform.position = position + Vector3.up * 0.05f;
            regard = Vector3.ProjectOnPlane(regard, Vector3.up);
            if (regard.sqrMagnitude > 0.001f) mains.Joueur.transform.rotation = Quaternion.LookRotation(regard);
            if (corps) corps.enabled = true;
        }

        // 1. Le chef confie la mission (comme son dialogue) ; la dette remise si elle était finie.
        public void EssaiConfier()
        {
            if (etat != Etat.Aucun) EssaiRecommencer();
            if (Dette.Finie) Dette.EssaiRemettre();
            // le contrat des Reed (il confie la voiture) ; déjà en cours : la voiture seule
            bool ok = ContratReed.EnCours ? Confier() : ContratReed.Accepter();
            if (!ok) Debug.LogWarning("Ranch : essai : les Reed n'ont pas pu confier la mission (un contrat des Fox en cours ? voir les messages au-dessus).");
        }

        // 2. Aller à côté de la voiture, côté conducteur.
        public void EssaiAllerALaVoiture()
        {
            if (!voiture) EssaiConfier();
            if (!voiture) return;
            var t = voiture.transform;
            EssaiPoserJoueur(QuartierResidentiel.AuSol(t.position - t.right * 2.4f, t.position.y), t.right);
        }

        // 3. La voiture garée dans l'anneau devant le chef, le joueur à côté : le chef vient lui parler.
        public void EssaiGarerDevantChef()
        {
            if (etat == Etat.Aucun || !voiture) EssaiConfier();
            if (!voiture) return;
            if (!TrouverChef()) { Debug.LogWarning("Ranch : essai : pas de chef des Reed dans la scène."); return; }
            var mains = EssaiMains;
            if (mains && mains.Vehicule == voiture) voiture.Descendre();
            if (etat == Etat.AVoler) { Objectifs.Cocher(CleVoler); Objectifs.Ajouter(CleRamener, TexteRamener); }
            var vers = Vector3.ProjectOnPlane(place - chef.position, Vector3.up).normalized;
            var cote = Vector3.Cross(Vector3.up, vers);
            voiture.Restaurer(place, Quaternion.LookRotation(cote), -1);
            EssaiPoserJoueur(QuartierResidentiel.AuSol(place - vers * 1.5f, place.y), chef.position - place);
            etat = Etat.ARamener;   // l'image suivante la voit garée : « livrée », le chef vient
        }

        // 4. Le chef prend la voiture (comme son dialogue) : dette effacée, Reed +.
        public void EssaiChefPrend()
        {
            if (etat == Etat.Reussi) return;
            if (!voiture) EssaiConfier();
            if (Dette.Finie && !Dette.EffaceeParReed) Dette.EssaiRemettre();
            Reussir();
        }

        // Tout remettre comme avant la mission : la voiture retirée, objectifs retirés, la dette de départ.
        public void EssaiRecommencer()
        {
            Finir();
            Objectifs.Retirer(CleVoler);
            Objectifs.Retirer(CleRamener);
            RetirerVoiture();
            etat = Etat.Aucun;
            maison = -1;
            aborde = false;
            ContratReed.EssaiRemettre();
            if (Dette.EffaceeParReed || Dette.Finie) Dette.EssaiRemettre();
        }

        // ───── La sauvegarde ─────

        // état, maison, puis la voiture : position (cm) et rotation (dixièmes de degré) (null : rien ici). Une partie d'avant (2 valeurs) :
        // la voiture revient devant sa maison.
        public static int[] Instantane()
        {
            if (!instance) return null;
            var v = new List<int> { (int)instance.etat, instance.maison };
            if (instance.voiture)
            {
                var t = instance.voiture.transform;
                v.Add(Mathf.RoundToInt(t.position.x * 100f)); v.Add(Mathf.RoundToInt(t.position.y * 100f)); v.Add(Mathf.RoundToInt(t.position.z * 100f));
                v.Add(Mathf.RoundToInt(t.eulerAngles.y * 10f));
            }
            return v.ToArray();
        }

        public static void Restaurer(int[] valeurs)
        {
            if (!instance || valeurs == null || valeurs.Length < 2) return;
            instance.etat = (Etat)valeurs[0];
            instance.maison = valeurs[1];
            bool position = valeurs.Length >= 6;
            Vector3 ou = position ? new Vector3(valeurs[2], valeurs[3], valeurs[4]) / 100f : Vector3.zero;
            Quaternion rotation = position ? Quaternion.Euler(0f, valeurs[5] / 10f, 0f) : Quaternion.identity;
            switch (instance.etat)
            {
                case Etat.AVoler:
                case Etat.ARamener:
                case Etat.Livree:
                    // là où elle était (pas encore récupérée : devant sa maison) ; livrée : de nouveau à ramener (le chef reviendra)
                    bool posee = position && instance.etat != Etat.AVoler ? instance.PoserVoiture(ou, rotation) : instance.PoserVoitureALaMaison(instance.maison);
                    if (!posee) { instance.etat = Etat.Aucun; break; }
                    if (instance.etat == Etat.AVoler) Objectifs.Ajouter(CleVoler, TexteVoler);
                    else { instance.etat = Etat.ARamener; Objectifs.Ajouter(CleRamener, TexteRamener); }
                    break;
                case Etat.Reussi:
                    // chez les Reed, où elle a été laissée ; on ne la conduit plus
                    if (position && instance.PoserVoiture(ou, rotation)) instance.voiture.HorsService = "C'est la voiture des Reed maintenant";
                    break;
            }
        }
    }
}
