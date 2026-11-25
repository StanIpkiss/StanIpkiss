using System;
using System.Collections;
using UnityEngine;

namespace Ranch
{
    // Le tutoriel, au domaine des Hill : le chef du clan fait visiter son ranch à John pour l'humilier, arrêt après arrêt
    // (sa grande maison, ses pick-ups neufs, sa grange, la vue sur Beckwood qu'il tient tout entière). John le suit
    // librement, ses gardes sur les talons ; s'il traîne ou part ailleurs, on le rappelle (la zone le garde dans le
    // domaine). À la fin, Hill le renvoie chez lui. [F9] : la visite est finie.
    public class EtapeVisiteHill : EtapeAvecStanley
    {
        [Serializable]
        public struct Arret
        {
            [Tooltip("Où Hill s'arrête (tourné comme ce point : vers ce qu'il montre).")]
            public Transform point;
            [Tooltip("Ce qu'il dit là, une fois John près de lui.")]
            public Replique[] repliques;
        }

        [Header("La visite")]
        [SerializeField] Transform chef;
        [SerializeField] Transform[] gardes;
        [SerializeField, Min(0.1f)] float vitesseChef = 1.4f;
        [Tooltip("Les arrêts de la visite, dans l'ordre.")]
        [SerializeField] Arret[] arrets;
        [Tooltip("John est près de Hill à moins de ces mètres (la visite continue).")]
        [SerializeField, Min(1f)] float distanceSuivi = 5f;
        [Tooltip("Au-delà de ces mètres de Hill, John « s'en va » : la réplique en cours l'attend.")]
        [SerializeField, Min(1f)] float distanceEcoute = 10f;
        [Tooltip("Les gardes suivent John à ces mètres derrière lui.")]
        [SerializeField, Min(0.5f)] float distanceGardes = 2.5f;
        [SerializeField, Min(0.1f)] float vitesseGardes = 2.2f;
        [Tooltip("La zone du domaine (activée pendant la visite).")]
        [SerializeField] ZoneTutoriel zone;
        [Tooltip("John s'éloigne pendant que Hill parle.")]
        [SerializeField] Replique[] interruptions =
        {
            new Replique("Hill", "Je n'ai pas fini, petit."),
            new Replique("Garde du corps", "Le patron te parle. Reviens."),
        };

        [Header("La bagarre")]
        [Tooltip("La réplique de John qui déclenche le coup de poing : la première (de la fin ou d'un arrêt) qui contient " +
                 "ce mot. S'il n'y en a pas, « insulte » est dite après la fin.")]
        [SerializeField] string motDeLaBagarre = "foutre";
        [SerializeField] Replique insulte = new Replique("John", "Allez vous faire foutre.");
        [Tooltip("Hill parle à John, à terre (elles passent seules). Ensuite : l'écran noir et le titre.")]
        [SerializeField] Replique[] parTerre =
        {
            new Replique("Hill", "…Tu frappes comme ton père. Mal, et trop tard."),
            new Replique("Hill", "Écoute-moi bien, petit. Ton père a jusqu'à la fin du mois. Après, je prends tout."),
            new Replique("Hill", "Ramassez-le. Et laissez-le rentrer à pied."),
        };
        [Tooltip("Le poing de John (vu à la première personne), caché hors du coup.")]
        [SerializeField] Transform poing;
        [Tooltip("Hauteur des yeux de John une fois à terre (m).")]
        [SerializeField, Min(0.05f)] float yeuxAuSol = 0.3f;
        [Tooltip("Vitesse des gardes qui se ruent sur John (m/s).")]
        [SerializeField, Min(0.5f)] float vitesseRuee = 6f;

        [Header("Le générique")]
        [SerializeField] string titreJeu = "DON'T TOUCH MY RANCH";
        [SerializeField] string sousTitreJeu = "";
        [Tooltip("La musique de l'écran titre.")]
        [SerializeField] AudioSource musique;
        [Tooltip("Secondes entre le départ de Hill (John à terre le regarde partir) et le début du fondu au noir.")]
        [SerializeField, Min(0f)] float attenteAvantNoir = 2f;
        [Tooltip("Secondes du fondu au noir, puis de l'apparition du titre.")]
        [SerializeField, Min(0.1f)] float fonduNoir = 2.5f;
        [SerializeField, Min(0.1f)] float fonduTitre = 3f;
        [Tooltip("La scène qui s'ouvre après le titre (chemin dans le projet). Vide : le titre reste à l'écran.")]
        [SerializeField] string sceneSuivante = "Assets/Ranch/Scenes/CartePrincipale.unity";
        [Tooltip("Secondes pendant lesquelles le titre reste affiché avant d'ouvrir la scène suivante.")]
        [SerializeField, Min(0f)] float attenteTitre = 4f;

        int arret = -1;
        bool chefMarche, bagarreFaite, auSol, escorte = true;

        void Reset()
        {
            explication = new[]
            {
                new Replique("Hill", "Bienvenue au Hill Ranch, John. Suis-moi, et ouvre bien les yeux."),
            };
            rappels = new[]
            {
                new Replique("Hill", "Par ici, petit. La visite n'est pas finie."),
                new Replique("Garde du corps", "Tu suis le patron."),
            };
            fin = new[]
            {
                new Replique("Hill", "Voilà la différence entre ton père et moi, John. Retiens-la bien."),
                new Replique("Hill", "Et ne lève plus jamais la voix devant moi."),
                new Replique("Hill", "Mes gars ne te ramènent pas. Le retour, ce sera à pied. Ça te fera réfléchir."),
            };
        }

        protected override void Debloquer()
        {
            if (zone) zone.enabled = true;
        }

        protected override bool Reussie() => arret >= (arrets?.Length ?? 0);
        protected override string Mission => "Suivre Hill";
        // [F9] marche aussi quand John est à terre (il est figé).
        protected override bool PeutPasser => true;
        protected override Vector3 But => chef ? chef.position : transform.position;
        protected override bool AuBut(Vector3 but) => DistanceAPlat(joueur.transform.position, but) < distanceSuivi;
        bool PresDuChef => chef && DistanceAPlat(joueur.transform.position, chef.position) < distanceEcoute;

        protected override IEnumerator Deroulement()
        {
            // La visite. Dès que John a frappé Hill (sa réplique, où qu'elle soit : PendantReplique), elle s'arrête là.
            yield return Dire(explication, () => PresDuChef || auSol, interruptions);
            ui.Taire();
            for (arret = 0; arrets != null && arret < arrets.Length && !bagarreFaite; arret++)
            {
                var a = arrets[arret];
                if (!a.point) continue;
                // Hill marche jusqu'à l'arrêt ; John le suit (rappels s'il va ailleurs ou traîne).
                chefMarche = true;
                bool arrive = false;
                avancee = StartCoroutine(Avancer(a.point, () => arrive = true));
                yield return AttendreEnRappelant(() => bagarreFaite || (arrive && AuBut(chef.position)), rappels, () => chef.position);
                ui.Taire();
                if (bagarreFaite) break;
                yield return Dire(a.repliques, () => PresDuChef || auSol, interruptions);
                ui.Taire();
            }
            // La fin : Hill conclut, John l'insulte et le frappe, les gardes le jettent à terre.
            if (!bagarreFaite) yield return Dire(fin, () => PresDuChef || auSol, interruptions);
            if (!bagarreFaite) yield return Dire(new[] { insulte }, () => true);
            ui.Taire();
            if (zone) zone.enabled = false;
            // À terre, Hill continue de parler, puis s'en va avec ses gardes ; peu après, l'écran noir.
            yield return new WaitUntil(() => auSol || !bagarreFaite);
            yield return Dire(parTerre, () => true);
            ui.Taire();
            Partir();
            yield return new WaitForSeconds(attenteAvantNoir);
            yield return Generique();
        }

        Coroutine avancee;

        // Hill tourne les talons et s'en va (vers sa maison, le premier arrêt), ses gardes derrière lui ; John, à terre,
        // le regarde partir.
        void Partir()
        {
            if (!chef) return;
            Vector3 john = joueur.transform.position;
            Vector3 loin = arrets != null && arrets.Length > 0 && arrets[0].point && DistanceAPlat(arrets[0].point.position, john) > 10f
                ? arrets[0].point.position
                : chef.position + Vector3.ProjectOnPlane(chef.position - john, Vector3.up).normalized * 25f;
            chefMarche = true;
            StartCoroutine(Marcher(chef, () => loin, vitesseChef));
            for (int i = 0; i < gardes.Length; i++)
            {
                if (!gardes[i]) continue;
                var garde = gardes[i];
                float cote = i % 2 == 0 ? -1.2f : 1.2f;
                StartCoroutine(Marcher(garde, () => chef.position - chef.forward * 2f + chef.right * cote, vitesseChef * 1.05f));
            }
        }

        // ───── La bagarre ─────

        protected override IEnumerator PendantReplique(Replique replique) =>
            !bagarreFaite && chef && !string.IsNullOrEmpty(motDeLaBagarre) && replique.texte != null
            && replique.texte.IndexOf(motDeLaBagarre, StringComparison.OrdinalIgnoreCase) >= 0 ? Bagarre() : null;

        // John se tourne vers Hill et le frappe ; Hill recule ; les gardes se ruent sur John, qui tombe. À terre, il
        // regarde Hill d'en bas ; Hill et ses gardes se tiennent au-dessus de lui.
        IEnumerator Bagarre()
        {
            bagarreFaite = true;
            escorte = false;
            // Hill marchait vers un arrêt : il s'arrête net.
            if (avancee != null) StopCoroutine(avancee);
            chefMarche = false;
            if (zone) zone.enabled = false;
            FigerJoueur();
            var camera = mains.CameraJoueur;
            var corps = joueur.transform;

            // Il se tourne vers Hill, les yeux dans les siens.
            Quaternion corpsDepart = corps.rotation, regardDepart = camera.localRotation;
            Vector3 versChef = chef.position - corps.position;
            versChef.y = 0f;
            Quaternion corpsVise = Quaternion.LookRotation(versChef.sqrMagnitude > 0.01f ? versChef : corps.forward);
            for (float t = 0f; t < 0.3f; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / 0.3f);
                corps.rotation = Quaternion.Slerp(corpsDepart, corpsVise, k);
                camera.localRotation = Quaternion.Slerp(regardDepart, Quaternion.identity, k);
                yield return null;
            }

            // Le coup : le poing part du bas de l'écran vers le visage de Hill, la tête suit l'élan.
            Vector3 yeux = camera.localPosition;
            if (poing)
            {
                poing.SetParent(camera, false);
                poing.gameObject.SetActive(true);
            }
            Vector3 armee = new Vector3(0.28f, -0.32f, 0.2f), frappe = new Vector3(0.03f, -0.04f, 0.6f);
            for (float t = 0f; t < 0.12f; t += Time.deltaTime)
            {
                float k = t / 0.12f;
                if (poing) poing.localPosition = Vector3.Lerp(armee, frappe, k * k);
                camera.localPosition = yeux + Vector3.forward * 0.15f * k;
                camera.localRotation = Quaternion.Euler(0f, 0f, -6f * k);
                yield return null;
            }
            StartCoroutine(Recul(chef));
            for (float t = 0f; t < 0.25f; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / 0.25f);
                if (poing) poing.localPosition = Vector3.Lerp(frappe, armee + Vector3.down * 0.3f, k);
                camera.localPosition = Vector3.Lerp(yeux + Vector3.forward * 0.15f, yeux, k);
                camera.localRotation = Quaternion.Euler(0f, 0f, -6f * (1f - k));
                yield return null;
            }
            if (poing) poing.gameObject.SetActive(false);

            // Les gardes se ruent sur lui.
            float limite = Time.time + 0.7f;
            while (Time.time < limite)
            {
                bool tousLa = true;
                for (int i = 0; i < gardes.Length; i++)
                {
                    if (!gardes[i]) continue;
                    Vector3 place = corps.position + corps.right * (i % 2 == 0 ? -0.7f : 0.7f) - corps.forward * 0.3f;
                    gardes[i].position = Vector3.MoveTowards(gardes[i].position, place, vitesseRuee * Time.deltaTime);
                    Regarder(gardes[i], corps.position, 720f);
                    tousLa &= DistanceAPlat(gardes[i].position, place) < 0.2f;
                }
                if (tousLa) break;
                yield return null;
            }

            // La chute : les yeux tombent au ras du sol, la tête part en arrière, puis le choc.
            Quaternion avantChute = camera.localRotation;
            Vector3 sol = new Vector3(0.25f, yeuxAuSol, -0.4f);
            for (float t = 0f; t < 0.45f; t += Time.deltaTime)
            {
                float k = t / 0.45f;
                k *= k;
                camera.localPosition = Vector3.Lerp(yeux, sol, k);
                camera.localRotation = Quaternion.Slerp(avantChute, Quaternion.Euler(-35f, 15f, 18f), k);
                yield return null;
            }
            for (float t = 0f; t < 0.25f; t += Time.deltaTime)
            {
                float secousse = (1f - t / 0.25f) * 0.04f;
                camera.localPosition = sol + new Vector3(UnityEngine.Random.Range(-secousse, secousse), UnityEngine.Random.Range(-secousse, secousse), 0f);
                yield return null;
            }
            camera.localPosition = sol;
            auSol = true;

            // Hill et ses gardes au-dessus de lui.
            Vector3 devant = corps.position + corps.forward * 1.4f;
            var placesDessus = new System.Collections.Generic.List<IEnumerator> { Marcher(chef, () => devant, vitesseChef) };
            for (int i = 0; i < gardes.Length; i++)
            {
                if (!gardes[i]) continue;
                Vector3 place = corps.position + corps.right * (i % 2 == 0 ? -1.1f : 1.1f) + corps.forward * 0.3f;
                placesDessus.Add(Marcher(gardes[i], () => place, vitesseChef));
            }
            StartCoroutine(Ensemble(placesDessus.ToArray()));
        }

        // Hill encaisse : il recule d'un pas en basculant la tête en arrière, puis se redresse.
        IEnumerator Recul(Transform qui)
        {
            Vector3 depart = qui.position;
            Quaternion droit = qui.rotation;
            Vector3 arriere = depart - Vector3.ProjectOnPlane(qui.forward, Vector3.up).normalized * 0.6f;
            for (float t = 0f; t < 0.18f; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / 0.18f);
                qui.SetPositionAndRotation(Vector3.Lerp(depart, arriere, k), droit * Quaternion.Euler(-20f * k, 0f, 8f * k));
                yield return null;
            }
            for (float t = 0f; t < 0.8f; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / 0.8f);
                qui.rotation = droit * Quaternion.Euler(-20f * (1f - k), 0f, 8f * (1f - k));
                yield return null;
            }
            qui.rotation = droit;
        }

        // ───── Le générique ─────

        // Écran noir, la musique, puis le nom du jeu. John reste à terre (on ne joue plus).
        IEnumerator Generique()
        {
            Debug.Log($"Ranch : tutoriel : générique (musique : {(musique && musique.clip ? musique.clip.name : "aucune")}).", this);
            if (musique) musique.Play();
            yield return ui.Fondu(1f, fonduNoir);
            yield return ui.Titre(titreJeu, sousTitreJeu, fonduTitre);
            // Le titre reste un moment, puis la carte principale s'ouvre : la suite du jeu.
            if (string.IsNullOrWhiteSpace(sceneSuivante)) yield break;
            yield return new WaitForSeconds(attenteTitre);
            OuvrirSceneSuivante();
        }

#if UNITY_EDITOR
        // La scène déplacée (Assets/Ranch/Scenes, 2026-11-25) : retrouvée par son nom.
        static string CheminActuel(string chemin)
        {
            if (System.IO.File.Exists(chemin)) return chemin;
            string nom = System.IO.Path.GetFileNameWithoutExtension(chemin);
            foreach (var guid in UnityEditor.AssetDatabase.FindAssets(nom + " t:Scene"))
            {
                string p = UnityEditor.AssetDatabase.GUIDToAssetPath(guid);
                if (System.IO.Path.GetFileNameWithoutExtension(p) == nom) return p;
            }
            return chemin;
        }
#endif

        void OuvrirSceneSuivante()
        {
            Debug.Log($"Ranch : tutoriel : ouverture de « {sceneSuivante} ».", this);
            // La partie du tutoriel continue dans la carte principale (argent, terrain, poules, objets…) : elle y est transmise et reprise.
            // (Attention : elle remplace la sauvegarde automatique de la carte.) Échec : la carte s'ouvre quand même, sur une partie neuve.
            string cible = System.IO.Path.GetFileNameWithoutExtension(sceneSuivante);
            if (!Sauvegarde.TransmettreA(cible))
                Debug.LogError($"Ranch : tutoriel : la partie du tutoriel n'a PAS été transmise à « {cible} » (pas de Sauvegarde dans la scène du " +
                               "tutoriel, sauvegarde coupée dans les réglages, ou fichier impossible à écrire : voir la console). " +
                               "La carte s'ouvre sur une partie neuve : argent, terrain, poules et objets du tutoriel sont perdus.", this);
            // John commencera devant « Ton terrain » dans la carte (ArriveeApresTutoriel).
            ArriveeApresTutoriel.EnAttente = true;
            ArriveeApresTutoriel.SuiteActive = true;
#if UNITY_EDITOR
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(CheminActuel(sceneSuivante),
                new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
#else
            UnityEngine.SceneManagement.SceneManager.LoadScene(System.IO.Path.GetFileNameWithoutExtension(sceneSuivante));
#endif
        }

        void LateUpdate()
        {
            // À terre : il regarde Hill, au-dessus de lui.
            if (!auSol || !chef) return;
            var camera = mains.CameraJoueur;
            Vector3 visage = chef.position + Vector3.up * 1.8f;
            Quaternion vise = Quaternion.LookRotation(visage - camera.position) * Quaternion.Euler(0f, 0f, 14f);
            camera.rotation = Quaternion.Slerp(camera.rotation, vise, 1f - Mathf.Exp(-4f * Time.deltaTime));
        }

        IEnumerator Avancer(Transform point, Action arrive)
        {
            yield return Marcher(chef, () => point.position, vitesseChef);
            chef.rotation = point.rotation;
            chefMarche = false;
            arrive();
        }

        protected override void Update()
        {
            base.Update();
            if (!Commencee || Terminee) return;
            // Hill regarde John quand il lui parle ; les gardes le suivent de près, derrière lui.
            // Pendant le coup, il encaisse (Recul) ; une fois John à terre, il le toise de nouveau.
            if (chef && !chefMarche && (!bagarreFaite || auSol)) Regarder(chef, joueur.transform.position, 90f);
            if (!escorte) return;
            var john = joueur.transform;
            for (int i = 0; i < gardes.Length; i++)
            {
                var garde = gardes[i];
                if (!garde) continue;
                Vector3 place = john.position - john.forward * distanceGardes + john.right * (i % 2 == 0 ? -1.2f : 1.2f);
                if (DistanceAPlat(garde.position, place) > 1f)
                {
                    Vector3 position = Vector3.MoveTowards(garde.position, place, vitesseGardes * Time.deltaTime);
                    position = TrajetVoiture.AuSol(position, garde.position.y);
                    garde.position = position;
                }
                Regarder(garde, john.position, 180f);
            }
        }

        // [F9] : la visite est finie ; l'écran noir, la musique et le titre viennent quand même.
        protected override void Passer()
        {
            arret = arrets?.Length ?? 0;
            chefMarche = false;
            escorte = false;
            if (zone) zone.enabled = false;
            if (!mains.MiniJeuEnCours) FigerJoueur();
            StartCoroutine(Generique());
        }
    }
}
