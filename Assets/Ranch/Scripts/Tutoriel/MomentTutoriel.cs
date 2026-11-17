using System;
using System.Collections;
using UnityEngine;

namespace Ranch
{
    // Une réplique : qui parle, et ce qu'il dit.
    [Serializable]
    public struct Replique
    {
        public string qui;
        [TextArea(2, 4)] public string texte;

        public Replique(string qui, string texte)
        {
            this.qui = qui;
            this.texte = texte;
        }
    }

    // Base de chaque moment du tutoriel (l'arrivée, le coffre…) : Stanley, John et ce qui leur sert à tous. Stanley
    // parle (les répliques passent seules, en bas de l'écran), rappelle John s'il va ailleurs que là où on l'attend, et
    // marche. Le joueur reste libre. Chaque moment a sa classe ; il commence quand le précédent est fini.
    public abstract class MomentTutoriel : MonoBehaviour
    {
        [Header("Acteurs")]
        [SerializeField] protected Joueur joueur;
        [SerializeField] protected Mains mains;
        [SerializeField] protected InterfaceCinematique ui;
        [SerializeField] protected Transform stanley;
        [Tooltip("Vitesse de marche de Stanley (m/s) : il est âgé.")]
        [SerializeField, Min(0.1f)] protected float vitesseStanley = 1f;

        [Header("Répliques et rappels")]
        [Tooltip("Secondes d'une réplique, en plus du temps pour l'écrire.")]
        [SerializeField, Min(0.2f)] protected float lecture = 2f;
        [Tooltip("John marche ailleurs que là où on l'attend pendant ces secondes (en tout) : Stanley le rappelle.")]
        [SerializeField, Min(0.1f)] protected float dureeAilleurs = 1.2f;
        [Tooltip("Il marche « vers » le but si sa direction s'en écarte de moins de cet angle (en cosinus : 0,5 = 60°, 0,7 = 45°).")]
        [SerializeField, Range(-1f, 1f)] protected float angleVersStanley = 0.5f;
        [Tooltip("John s'éloigne du but de ces mètres (depuis le plus près où il est venu) : Stanley le rappelle.")]
        [SerializeField, Min(0.5f)] protected float reculRappel = 4f;
        [Tooltip("John ne se rapproche plus du but depuis ces secondes (il traîne) : Stanley le relance.")]
        [SerializeField, Min(1f)] protected float delaiRappel = 15f;

        // Des liens perdus dans la scène (2026-11-17 : l'étape du terrain de la carte principale n'avait plus ni joueur ni mains : elle
        // plantait avant de donner les 110 €) : retrouvés au lancement, et signalés.
        protected void RetrouverActeurs()
        {
            var manquants = new System.Collections.Generic.List<string>();
            if (!joueur) { joueur = FindAnyObjectByType<Joueur>(); manquants.Add("joueur"); }
            if (!mains) { mains = joueur ? joueur.GetComponent<Mains>() : FindAnyObjectByType<Mains>(); manquants.Add("mains"); }
            if (!ui) { ui = FindAnyObjectByType<InterfaceCinematique>(FindObjectsInactive.Include); manquants.Add("ui"); }
            if (manquants.Count > 0)
                Debug.LogWarning($"Ranch : tutoriel : « {name} » avait perdu ses liens ({string.Join(", ", manquants)}) : retrouvés au lancement " +
                                 $"({(joueur ? "joueur trouvé" : "PAS de joueur")}, {(ui ? "affichage trouvé" : "PAS d'affichage des répliques")}).", this);
        }

        // Le moment est fini : le suivant peut commencer.
        public bool Terminee { get; protected set; }
        public event Action Finie;

        // ───── Pour les sauvegardes du tutoriel (SauvegardeTutoriel) ─────

        // Le moment d'avant (null : c'est le premier).
        public virtual MomentTutoriel Precedent => null;
        // Il a commencé et n'est pas fini.
        public virtual bool EnCours => !Terminee;
        // Le passe comme [F9] (le résultat est réglé d'office). Faux s'il ne peut pas l'être maintenant.
        public virtual bool PasserMaintenant() => false;

        // ───── Journal du tutoriel (2026-11-17 : pour suivre ce qui se passe vraiment, au lieu de deviner) : Logs/Tests/tutoriel.txt, éditeur ─────
        static System.IO.StreamWriter journal;

        protected void Noter(string ligne)
        {
            string ou = $" | John {(joueur ? joueur.transform.position.ToString("F0") : "?")}, Stanley {(stanley ? (stanley.gameObject.activeInHierarchy ? stanley.position.ToString("F0") : "caché") : "-")}" +
                        $"{(stanley && stanley.parent ? $" (dans « {stanley.parent.name} »)" : "")}, argent {Argent.Solde} €";
            Debug.Log($"Ranch : tutoriel : {ligne}", this);
#if UNITY_EDITOR
            try
            {
                if (journal == null)
                {
                    System.IO.Directory.CreateDirectory("Logs/Tests");
                    journal = new System.IO.StreamWriter("Logs/Tests/tutoriel.txt", false) { AutoFlush = true };
                    UnityEditor.EditorApplication.playModeStateChanged += e =>
                    {
                        if (e == UnityEditor.PlayModeStateChange.ExitingPlayMode) { journal?.Dispose(); journal = null; }
                    };
                }
                journal.WriteLine($"{Time.time,7:0.0}s {ligne}{ou}");
            }
            catch (Exception) { }
#endif
        }

        // La clé de son objectif (Objectifs) : coché quand le moment est fini.
        protected string CleObjectif => "tutoriel:" + GetInstanceID();

        protected void Finir()
        {
            if (Terminee) return;
            Terminee = true;
            Noter($"« {name} » FINIE");
            if (Sauvegarde.Reprise) Objectifs.Retirer(CleObjectif);
            else Objectifs.Cocher(CleObjectif);
            Boussole.Effacer();
            Finie?.Invoke();
        }

        // ───── Distances ─────

        protected static float DistanceAPlat(Vector3 a, Vector3 b)
        {
            a.y = b.y = 0f;
            return Vector3.Distance(a, b);
        }

        protected float DistanceDeStanley => DistanceAPlat(joueur.transform.position, stanley.position);
        protected bool PresDeStanley(float distance) => DistanceDeStanley < distance;

        // ───── Stanley ─────

        protected bool stanleyMarche;

        // Stanley marche jusqu'à « cible » (qui peut bouger), tourné vers où il va.
        protected IEnumerator Aller(Func<Vector3> cible)
        {
            stanleyMarche = true;
            yield return Marcher(stanley, cible, vitesseStanley);
            stanleyMarche = false;
        }

        // N'importe qui (Stanley, les Hill…) marche jusqu'à « cible » (qui peut bouger), tourné vers où il va. Il avance à
        // plat et reste sur le sol (la hauteur de la cible ne compte pas : il ne grimpe pas dans les airs si le point a été
        // posé trop haut).
        protected static IEnumerator Marcher(Transform qui, Func<Vector3> cible, float vitesse)
        {
            while (DistanceAPlat(cible(), qui.position) > 0.02f)
            {
                Vector3 sens = cible() - qui.position;
                sens.y = 0f;
                if (sens.sqrMagnitude > 0.0001f)
                    qui.rotation = Quaternion.RotateTowards(qui.rotation, Quaternion.LookRotation(sens), 240f * Time.deltaTime);
                Vector3 position = qui.position + Vector3.ClampMagnitude(sens, vitesse * Time.deltaTime);
                position = TrajetVoiture.AuSol(position, qui.position.y);
                qui.position = position;
                yield return null;
            }
        }

        // Plusieurs déplacements en même temps (les gardes qui avancent ensemble…) : fini quand tous le sont.
        protected IEnumerator Ensemble(params IEnumerator[] deplacements)
        {
            int enCours = deplacements.Length;
            IEnumerator Suivre(IEnumerator d)
            {
                yield return d;
                enCours--;
            }
            foreach (var d in deplacements) StartCoroutine(Suivre(d));
            yield return new WaitUntil(() => enCours <= 0);
        }

        protected void RegarderJohn(float degresParSeconde) => Regarder(stanley, joueur.transform.position, degresParSeconde);

        // « qui » se tourne vers « point » (à plat), d'au plus « degresParSeconde ».
        protected static void Regarder(Transform qui, Vector3 point, float degresParSeconde)
        {
            Vector3 sens = point - qui.position;
            sens.y = 0f;
            if (sens.sqrMagnitude > 0.0001f)
                qui.rotation = Quaternion.RotateTowards(qui.rotation, Quaternion.LookRotation(sens), degresParSeconde * Time.deltaTime);
        }

        // ───── Le joueur, le temps d'une scène imposée (un trajet en voiture) ─────

        Joueur[] joueursFiges;
        float lacetSiege, tangageSiege;

        // Le joueur ne commande plus rien (tous les Joueur de la scène, au cas où un composant en double traînerait).
        protected void FigerJoueur()
        {
            mains.MiniJeuEnCours = true;
            joueursFiges = FindObjectsByType<Joueur>(FindObjectsSortMode.None);
            foreach (var j in joueursFiges)
            {
                j.DeplacementBloque = true;
                j.RegardBloque = true;
                j.enabled = false;
            }
            var controleur = joueur.GetComponent<CharacterController>();
            if (controleur) controleur.enabled = false;
            lacetSiege = tangageSiege = 0f;
        }

        // Le joueur reprend la main, debout à « position », tourné comme « rotation » (à plat).
        protected void LibererJoueur(Vector3 position, Quaternion rotation, float hauteurYeux)
        {
            var camera = mains.CameraJoueur;
            joueur.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, rotation.eulerAngles.y, 0f));
            camera.localPosition = new Vector3(0f, hauteurYeux, 0f);
            camera.localRotation = Quaternion.identity;
            var controleur = joueur.GetComponent<CharacterController>();
            if (controleur) controleur.enabled = true;
            foreach (var j in joueursFiges ?? FindObjectsByType<Joueur>(FindObjectsSortMode.None))
            {
                if (!j) continue;
                j.enabled = true;
                j.ReprendreRegard();
                j.DeplacementBloque = false;
                j.RegardBloque = false;
            }
            mains.MiniJeuEnCours = false;
        }

        // Assis dans une voiture : la caméra est sur le siège, la souris tourne la tête (dans la limite du cou).
        protected void RegarderDepuisSiege(Transform siege, float sensibilite = 0.12f, float maxCote = 120f, float maxHaut = 60f)
        {
            var souris = UnityEngine.InputSystem.Mouse.current;
            // Dans l'éditeur, Échap libère le curseur : un clic le recapture.
            if (souris != null && souris.leftButton.wasPressedThisFrame && Cursor.lockState != CursorLockMode.Locked)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
            if (souris != null && Cursor.lockState == CursorLockMode.Locked)
            {
                Vector2 delta = souris.delta.ReadValue() * sensibilite;
                lacetSiege = Mathf.Clamp(lacetSiege + delta.x, -maxCote, maxCote);
                tangageSiege = Mathf.Clamp(tangageSiege - delta.y, -maxHaut, maxHaut);
            }
            mains.CameraJoueur.SetPositionAndRotation(siege.position, siege.rotation * Quaternion.Euler(tangageSiege, lacetSiege, 0f));
        }

        // ───── Les répliques ─────

        // Chaque réplique s'écrit puis reste le temps de la lire, et la suivante vient seule. Si « ecoute » devient faux
        // (John est parti), Stanley dit une réplique d'« interruptions » puis attend son retour ; la réplique coupée est
        // redite. « stopSi » vrai : on s'arrête là (John a fait ce qu'on attendait pendant un rappel).
        protected IEnumerator Dire(Replique[] repliques, Func<bool> ecoute, Replique[] interruptionsAdire = null, Func<bool> stopSi = null)
        {
            if (repliques == null) yield break;
            for (int i = 0; i < repliques.Length; i++)
            {
                if (!ecoute()) yield return AttendreRetour(ecoute, interruptionsAdire);
                var replique = repliques[i];
                ui.Dire(replique.qui, replique.texte, attendre: false);
                yield return null;
                // Ce qui se passe pendant cette réplique (un geste…) : la lecture commence ensuite.
                var pendant = PendantReplique(replique);
                if (pendant != null) yield return pendant;
                float fin = float.MaxValue;
                bool coupee = false;
                while (Time.time < fin)
                {
                    if (stopSi != null && stopSi()) yield break;
                    if (!ecoute())
                    {
                        coupee = true;
                        break;
                    }
                    if (fin == float.MaxValue && ui.ToutEcrit) fin = Time.time + TempsDeLecture(replique);
                    yield return null;
                }
                // Parti au milieu de la réplique : elle sera redite à son retour.
                if (coupee) i--;
            }
        }

        // Ce qui se passe au moment où une réplique est dite (null : rien). Un moment peut y mettre un geste.
        protected virtual IEnumerator PendantReplique(Replique replique) => null;

        protected float TempsDeLecture(Replique replique) => lecture + (replique.texte ?? "").Length * 0.02f;

        // John est parti : Stanley le rappelle (une réplique d'« interruptions », à tour de rôle), puis attend.
        IEnumerator AttendreRetour(Func<bool> ecoute, Replique[] interruptionsAdire)
        {
            ui.Taire();
            if (interruptionsAdire != null && interruptionsAdire.Length > 0)
            {
                var replique = interruptionsAdire[interruption++ % interruptionsAdire.Length];
                ui.Dire(replique.qui, replique.texte, attendre: false);
                float fin = float.MaxValue;
                while (Time.time < fin && !ecoute())
                {
                    if (fin == float.MaxValue && ui.ToutEcrit) fin = Time.time + TempsDeLecture(replique);
                    yield return null;
                }
                ui.Taire();
            }
            yield return new WaitUntil(ecoute);
        }

        int interruption;

        // John est déjà là où on l'attend (près du coffre…) : pas de rappel. Par défaut, jamais (la condition suffit).
        protected virtual bool AuBut(Vector3 but) => false;

        // Attend « condition » en suivant ce que fait John par rapport à son « but » (Stanley si rien n'est donné).
        // Tant qu'il s'en rapproche, rien. S'il marche ailleurs un moment, s'il s'en éloigne (de « reculRappel » mètres
        // depuis le plus près où il est venu) ou s'il ne s'en rapproche plus depuis « delaiRappel » secondes, Stanley
        // lui dit une réplique de « rappels » : dans l'ordre, en commençant par la première.
        // « direction » faux : la direction de sa marche ne compte pas (une route qui fait des coudes s'écarte du but).
        protected IEnumerator AttendreEnRappelant(Func<bool> condition, Replique[] rappelsAdire, Func<Vector3> but = null, bool direction = true)
        {
            but ??= () => stanley.position;
            float Distance() => DistanceAPlat(joueur.transform.position, but());
            int prochain = 0;
            float plusPres = Distance(), dernierPas = Time.time, dernierRappel = float.NegativeInfinity, tempsAilleurs = 0f;
            Vector3 avant = joueur.transform.position;
            while (!condition())
            {
                // Dans un menu (le coffre ouvert…), dans un geste, ou déjà au but : il est occupé, pas « ailleurs ».
                if (mains.Occupe || mains.MenuOuvert || AuBut(but()))
                {
                    plusPres = Mathf.Min(plusPres, Distance());
                    dernierPas = Time.time;
                    tempsAilleurs = 0f;
                    avant = joueur.transform.position;
                    yield return null;
                    continue;
                }
                float distance = Distance();
                if (distance < plusPres - 0.3f)
                {
                    plusPres = distance;
                    dernierPas = Time.time;
                }

                // Il marche ailleurs que vers le but (de côté ou à l'opposé) : ce temps-là s'accumule ; vers lui, il fond.
                Vector3 pas = joueur.transform.position - avant;
                pas.y = 0f;
                avant = joueur.transform.position;
                Vector3 versBut = but() - joueur.transform.position;
                versBut.y = 0f;
                if (direction && Time.deltaTime > 0f && pas.magnitude / Time.deltaTime > 0.8f && versBut.sqrMagnitude > 0.01f)
                {
                    bool versLui = Vector3.Dot(pas.normalized, versBut.normalized) > angleVersStanley;
                    tempsAilleurs = versLui ? Mathf.Max(0f, tempsAilleurs - 2f * Time.deltaTime) : tempsAilleurs + Time.deltaTime;
                }

                bool ailleurs = tempsAilleurs > dureeAilleurs;
                bool sEloigne = distance > plusPres + reculRappel;
                bool traine = Time.time - dernierPas > delaiRappel;
                if ((ailleurs || sEloigne || traine) && rappelsAdire != null && rappelsAdire.Length > 0 && Time.time - dernierRappel > 4f)
                {
                    yield return Dire(new[] { rappelsAdire[prochain++ % rappelsAdire.Length] }, () => true, stopSi: condition);
                    ui.Taire();
                    // On repart de là où il est : il faut qu'il reparte ailleurs (ou traîne encore) pour un autre rappel.
                    plusPres = Distance();
                    dernierPas = dernierRappel = Time.time;
                    tempsAilleurs = 0f;
                    avant = joueur.transform.position;
                }
                yield return null;
            }
        }
    }
}
