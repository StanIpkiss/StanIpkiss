using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Ranch
{
    // Le fer à marquer (2026-12-18, Benjamin : « qu'on marque les bêtes qu'on achète » ; « il peut pas se tromper le joueur », « faut que ça
    // soit satisfaisant », pas un mini-jeu ; « le fer offert au départ »). Il vit sur son brasero (Brasero : [E] « Prendre le fer » /
    // « Reposer le fer ») ; en main, CLIC GAUCHE sur une de ses bêtes pas encore marquée : le fer va à sa hanche (du côté du joueur), se
    // pose, ça grésille et fume, elle meugle et sursaute, et la marque du ranch reste sur elle (MarqueFer). On ne peut pas rater. Une bête
    // déjà marquée : rien. Le bout reste rouge tant qu'on le tient (rien à surveiller).
    // Repère : l'origine à la tête (la marque vers +Z), la tige vers −Z.
    public class FerAMarquer : ObjetTenu
    {
        [Tooltip("Comment il est tourné dans la main (degrés, par rapport à la caméra).")]
        [SerializeField] Vector3 rotationEnMain = new Vector3(10f, -8f, 0f);
        [Header("Le geste (clic gauche)")]
        [Tooltip("Jusqu'où on peut marquer une bête (m, des yeux à sa hanche) : le fer reste dans la main, il faut être à portée de bras.")]
        [SerializeField, Min(1f)] float portee = 1.9f;
        [Tooltip("Pendant le geste, de combien (m) le joueur peut s'éloigner de la bête au plus (au-delà, il est retenu : le fer ne quitte pas la main).")]
        [SerializeField, Min(0f)] float reculMax = 0.4f;
        [Tooltip("À cette distance (m) d'une bête pas marquée, le fer en main, elle s'arrête et attend (elle ne s'écarte plus).")]
        [SerializeField, Min(1f)] float distanceCalme = 4f;
        [Tooltip("Secondes pour aller jusqu'à la hanche.")]
        [SerializeField, Min(0.05f)] float dureeAller = 0.35f;
        [Tooltip("Secondes où le fer reste appuyé (ça grésille, ça fume).")]
        [SerializeField, Min(0.05f)] float dureeAppui = 0.6f;
        [Tooltip("Secondes pour revenir dans la main.")]
        [SerializeField, Min(0.05f)] float dureeRetour = 0.45f;
        [Tooltip("La petite secousse de la vue au moment où le fer touche (degrés ; 0 : aucune).")]
        [SerializeField, Min(0f)] float secousse = 0.7f;
        [Header("Ce qu'on voit et entend")]
        [Tooltip("La fumée du poil brûlé, au bout du fer (vide : aucune).")]
        [SerializeField] ParticleSystem fumee;
        [Tooltip("Le grésillement (vide : un grésillement fabriqué par le jeu).")]
        [SerializeField] AudioClip sonGresille;
        [SerializeField, Range(0f, 1f)] float volumeGresille = 0.8f;

        public override TypeObjet Type => TypeObjet.FerAMarquer;
        public override string Nom => "le fer";

        static readonly List<FerAMarquer> tous = new List<FerAMarquer>();
        public static IReadOnlyList<FerAMarquer> Tous => tous;

        Mains mains;
        Bovin bete;
        float distanceDepart;   // joueur ↔ bête (à plat) au clic
        int cote;
        float avance = -1f;   // < 0 : pas de geste ; sinon 0 → 1
        bool pose;
        float finSecousse = -1f;
        public bool Occupe => avance >= 0f;
        public int Marquees { get; private set; }

        protected override void Awake()
        {
            base.Awake();
            tous.Add(this);
        }

        void OnDestroy() => tous.Remove(this);

        // Posé : sur son brasero, il garde l'angle du brasero (la tête dans les braises) ; ailleurs, à plat.
        public override void PoserA(Vector3 position, float rotationY)
        {
            Arreter();
            var brasero = Brasero.Pres(position);
            if (brasero && brasero.PlaceFer)
            {
                base.PoserA(brasero.PlaceFer.position, brasero.PlaceFer.eulerAngles.y);
                transform.rotation = brasero.PlaceFer.rotation;
                return;
            }
            base.PoserA(position, rotationY);
        }

        public override void Sortir(Mains mains)
        {
            this.mains = mains;
            Arreter();
            base.Sortir(mains);
        }

        public override void Ranger()
        {
            Arreter();
            base.Ranger();
        }

        void Arreter()
        {
            avance = -1f;
            bete = null;
            if (fumee) fumee.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            if (finSecousse >= 0f && mains && mains.Joueur) mains.Joueur.SecousseCamera = Vector2.zero;
            finSecousse = -1f;
        }

        protected override void PlacerEnMain()
        {
            transform.localPosition = positionEnMain;
            transform.localRotation = Quaternion.Euler(rotationEnMain);
        }

        bool PeutUtiliser() => mains && Cursor.lockState == CursorLockMode.Locked && !mains.Occupe && !mains.MenuOuvert && !mains.Vehicule && !mains.Monture
                               && !mains.Siege && !DialoguePnj.DialogueBloquant && !PoingsJoueur.KO && ReferenceEquals(mains.Inventaire.EnMain, this);

        // La bête que ce regard désigne, si on peut la marquer (null sinon).
        public Bovin BeteVisee(Ray regard)
        {
            if (!Physics.Raycast(regard, out RaycastHit impact, portee, ~0, QueryTriggerInteraction.Ignore)) return null;
            var b = impact.collider.GetComponentInParent<Bovin>();
            if (!b || !PeutMarquer(b)) return null;
            // à portée de bras : sa hanche (de notre côté) à moins de « portee » des yeux
            int c = Vector3.Dot(regard.origin - b.transform.position, b.transform.right) >= 0f ? 1 : -1;
            MarqueFer.Hanche(b, c, out Vector3 hanche, out _);
            return (hanche - regard.origin).magnitude <= portee ? b : null;
        }

        // (2026-12-18, Benjamin : « la bête fait que bouger, faudrait qu'elle ne bouge plus ») : le fer en main près d'elle, une bête pas
        // encore marquée s'arrête et attend ; celle qu'on marque ne bouge pas tant que dure le geste.
        public static bool Retient(Bovin b)
        {
            foreach (var f in tous)
            {
                if (!f || !f.EnMain || !f.mains) continue;
                if (f.Occupe && f.bete == b) return true;
                if (b.Marquee) continue;
                var joueur = f.mains.Joueur ? f.mains.Joueur.transform.position : f.transform.position;
                Vector3 ecart = b.transform.position - joueur;
                ecart.y = 0f;
                if (ecart.sqrMagnitude <= f.distanceCalme * f.distanceCalme) return true;
            }
            return false;
        }

        public static bool PeutMarquer(Bovin b) => b && b.AuJoueur && !b.Marquee && !b.Sauvage && !b.Transportee;

        void Update()
        {
            if (finSecousse >= 0f && mains && mains.Joueur)
            {
                float reste = Mathf.Clamp01((finSecousse - Time.time) / 0.18f);
                mains.Joueur.SecousseCamera = new Vector2(secousse * reste, 0f);
                if (reste <= 0f) finSecousse = -1f;
            }
            if (!EnMain) return;
            var souris = Mouse.current;
            if (!Occupe && souris != null && souris.leftButton.wasPressedThisFrame && PeutUtiliser())
            {
                var vue = mains.CameraJoueur;
                var b = vue ? BeteVisee(new Ray(vue.position, vue.forward)) : null;
                if (b)
                {
                    MarqueFer.Noter($"clic : {b.Nom} à {(b.transform.position - vue.position).magnitude:0.00} m des yeux");
                    bete = b;
                    distanceDepart = DistanceAPlat(b);
                    enLimite = false;
                    // le côté de la bête qui fait face au joueur
                    cote = Vector3.Dot(vue.position - b.transform.position, b.transform.right) >= 0f ? 1 : -1;
                    avance = 0f;
                    pose = false;
                }
            }
            if (!Occupe) return;
            var tenue = transform.parent;
            if (!tenue || !bete) { Arreter(); PlacerEnMain(); return; }

            float total = dureeAller + dureeAppui + dureeRetour;
            avance += Time.deltaTime / total;
            if (avance >= 1f)
            {
                Arreter();
                PlacerEnMain();
                return;
            }
            float t = avance * total;
            MarqueFer.Hanche(bete, cote, out Vector3 point, out Vector3 normale);
            // la tête à plat sur la peau, la tige qui revient vers la main (pas perpendiculaire : la poignée reste dans la main)
            Vector3 versHanche = point - tenue.position;
            Vector3 axe = Vector3.Slerp(-normale, versHanche.normalized, 0.55f);
            Quaternion contre = Quaternion.LookRotation(axe, Vector3.up);
            Vector3 repos = tenue.TransformPoint(positionEnMain);
            Quaternion reposRot = tenue.rotation * Quaternion.Euler(rotationEnMain);
            float la;
            if (t < dureeAller)
            {
                // il part de la main et arrive droit sur la hanche (le dernier quart, il ralentit)
                la = Mathf.SmoothStep(0f, 1f, t / dureeAller);
            }
            else if (t < dureeAller + dureeAppui)
            {
                la = 1f;
                if (!pose) Poser();
            }
            else la = 1f - Mathf.SmoothStep(0f, 1f, (t - dureeAller - dureeAppui) / dureeRetour);
            // à l'appui, il s'enfonce d'un centimètre (on sent qu'il appuie)
            float enfonce = t >= dureeAller && t < dureeAller + dureeAppui ? 0.01f * Mathf.Sin(Mathf.PI * (t - dureeAller) / dureeAppui) : 0f;
            Vector3 contact = point + normale * (0.005f - enfonce);
            transform.SetPositionAndRotation(Vector3.Lerp(repos, contact, la), Quaternion.Slerp(reposRot, contre, la));
        }

        float DistanceAPlat(Bovin b)
        {
            if (!mains || !mains.Joueur || !b) return 0f;
            Vector3 e = mains.Joueur.transform.position - b.transform.position;
            e.y = 0f;
            return e.magnitude;
        }

        // (2026-12-18, Benjamin : « s'il recule, le fer reste collé sur la bête », « il peut pas reculer au-delà d'un seuil ») : pendant le
        // geste, le joueur ne s'éloigne pas de plus de « reculMax » de là où il a cliqué ; au-delà, il est ramené à cette limite.
        void LateUpdate()
        {
            if (!Occupe || !bete || !mains || !mains.Joueur) return;
            var joueur = mains.Joueur.transform;
            Vector3 e = joueur.position - bete.transform.position;
            e.y = 0f;
            float limite = distanceDepart + reculMax, d = e.magnitude;
            if (d <= limite || d < 0.01f) return;
            Vector3 retour = -e / d * (d - limite);
            var controleur = joueur.GetComponent<CharacterController>();
            if (controleur && controleur.enabled) controleur.Move(retour);
            else joueur.position += retour;
            if (!enLimite) MarqueFer.Noter($"le joueur recule pendant le geste : retenu à {limite:0.00} m (il était à {d:0.00} m)");
            enLimite = true;
        }
        bool enLimite;

        // Le fer touche : la marque, le grésillement, la fumée, le meuglement et le sursaut.
        void Poser()
        {
            pose = true;
            bete.Marquer(cote);
            Marquees++;
            MarqueFer.Noter($"{bete.NomEtPoids} marquée ({(cote > 0 ? "côté droit" : "côté gauche")})");
            AudioSource.PlayClipAtPoint(sonGresille ? sonGresille : Gresillement(), transform.position, volumeGresille);
            if (fumee) fumee.Play(true);
            if (secousse > 0f) finSecousse = Time.time + 0.18f;
        }

        // ───── Le grésillement fabriqué (en attendant un vrai son) : un souffle aigu qui crépite et s'éteint en 1 s ─────
        static AudioClip gresillement;

        static AudioClip Gresillement()
        {
            if (gresillement) return gresillement;
            const int frequence = 44100;
            int n = (int)(1.1f * frequence);
            var donnees = new float[n];
            var hasard = new System.Random(11);
            float avant = 0f, haut = 0f, crepite = 0f;
            float a = 1f / (1f + 2f * Mathf.PI * 2500f / frequence);
            for (int i = 0; i < n; i++)
            {
                float x = (float)(hasard.NextDouble() * 2.0 - 1.0);
                haut = a * (haut + x - avant);
                avant = x;
                if (hasard.NextDouble() < 0.0025) crepite = 0.6f + 0.4f * (float)hasard.NextDouble();
                crepite *= 0.995f;
                float temps = i / (float)frequence;
                float enveloppe = Mathf.Clamp01(temps / 0.02f) * Mathf.Exp(-temps * 2.6f);
                donnees[i] = haut * enveloppe * (0.45f + crepite) * 0.8f;
            }
            gresillement = AudioClip.Create("Grésillement provisoire", n, 1, frequence, false);
            gresillement.SetData(donnees, 0);
            return gresillement;
        }
    }
}
