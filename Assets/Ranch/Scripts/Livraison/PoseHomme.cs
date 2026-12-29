using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // UN HOMME ASSIS DANS LE PICK-UP, SUR LE PC (2026-12-28, Benjamin, la page « Livraison » : « on rentre dans la voiture et on a les sièges »). Par-dessus son
    // animation de repos (il respire), les os sont orientés ici, comme PoseAssisePnj : assis au volant ou à côté ; les mains au volant, sur les cuisses, ou son arme
    // en travers du corps ; une petite arme : le canon en l'air, d'une main. Ce qu'il ne tient pas est posé entre les deux sièges.
    // Réglé sous Blender avec son vrai squelette et le vrai pick-up. Son arme change : il passe d'une pose à l'autre en une demi-seconde.
    [DefaultExecutionOrder(1000)]
    public class PoseHomme : MonoBehaviour
    {
        const float Duree = 0.45f, Paume = 0.085f, Epaisseur = 0.028f;   // s ; m : du poignet au creux de la main ; de l'os à la paume

        class UneMain { public Transform bras, avant, main, majeur, index, auriculaire; public readonly List<Transform> doigts = new List<Transform>(); public float cote; }
        class UneJambe { public Transform cuisse, tibia, pied; public float cote; }

        Transform bassin, haut, cou;
        UneMain droite, gauche;
        UneJambe jambeD, jambeG;
        readonly List<Transform> os = new List<Transform>();
        Quaternion[] repos, derniere, depart;   // l'animation ; la pose de la dernière image ; celle d'où il part (null : tout de suite)
        Vector3 reposBassin;
        bool pose_;            // les os sont dans la pose (à rendre avant la prochaine animation)
        bool conduit, vue;     // (vue : « derniere » est remplie)
        int genre;
        float debut, attention;
        public bool Attentif { get; set; }   // (la souris est sur lui : il se penche et regarde la caméra)
        Transform voiture;     // l'avant : +z
        Vector3 volant;        // dans son repère
        ArmoireLivraison.Arme arme, pistolet, grenade;
        Transform objetArme, objetPistolet, objetGrenade;

        public static PoseHomme De(Transform corps) => corps.TryGetComponent(out PoseHomme p) ? p : corps.gameObject.AddComponent<PoseHomme>();

        void Awake()
        {
            var noms = new Dictionary<string, Transform>();
            foreach (var t in GetComponentsInChildren<Transform>(true)) if (!noms.ContainsKey(t.name)) noms.Add(t.name, t);
            bool entier = true;
            Transform O(string nom)
            {
                if (noms.TryGetValue(nom, out var t)) { if (!os.Contains(t)) os.Add(t); return t; }
                entier = false;
                return null;
            }
            UneMain Main(string c, float cote)
            {
                var m = new UneMain { bras = O("upperarm_" + c), avant = O("lowerarm_" + c), main = O("hand_" + c), majeur = O("middle_01_" + c), index = O("index_01_" + c), auriculaire = O("pinky_01_" + c), cote = cote };
                foreach (var d in new[] { "index", "middle", "ring", "pinky" }) for (int i = 1; i <= 3; i++) m.doigts.Add(O($"{d}_0{i}_{c}"));
                return m;
            }
            bassin = O("pelvis");
            haut = O("spine_03");
            cou = O("neck_01");
            droite = Main("r", 1f);
            gauche = Main("l", -1f);
            jambeD = new UneJambe { cuisse = O("thigh_r"), tibia = O("calf_r"), pied = O("foot_r"), cote = 1f };
            jambeG = new UneJambe { cuisse = O("thigh_l"), tibia = O("calf_l"), pied = O("foot_l"), cote = -1f };
            repos = new Quaternion[os.Count];
            derniere = new Quaternion[os.Count];
            enabled = entier;   // (un autre squelette : il garde son animation)
        }

        void OnEnable() { vue = false; depart = null; }
        void OnDisable() => Rendre();

        // « lui » : pour qu'ils ne tournent pas tous la tête en même temps. « ou » : la voiture ; « volant_ » : son volant, dans le repère de la voiture.
        public void Asseoir(int lui, Transform ou, Vector3 volant_, bool auVolant, ArmoireLivraison.Arme a, ArmoireLivraison.Arme p, ArmoireLivraison.Arme g)
        {
            genre = lui;
            volant = volant_;
            if (ou != voiture || auVolant != conduit) { vue = false; depart = null; }   // (un autre siège : il y est, sans geste)
            voiture = ou;
            conduit = auVolant;
            if (a == arme && p == pistolet && g == grenade) return;
            if (vue && (a != arme || (p != pistolet && a == null)))   // (ce qu'il a en main change)
            {
                depart = (Quaternion[])derniere.Clone();
                debut = Time.unscaledTime;
            }
            Changer(ref arme, a, ref objetArme);
            Changer(ref pistolet, p, ref objetPistolet);
            Changer(ref grenade, g, ref objetGrenade);
        }

        void Changer(ref ArmoireLivraison.Arme avant, ArmoireLivraison.Arme a, ref Transform objet)
        {
            if (avant == a) return;
            avant = a;
            if (objet) Destroy(objet.gameObject);
            objet = a != null && a.modele ? CopieVisuelle.De(a.modele.transform, transform) : null;
            if (objet) objet.gameObject.SetActive(enabled);
        }

        void Update() => Rendre();

        // Les os que l'animation n'écrit pas garderaient la pose, et elle s'ajouterait à elle-même.
        void Rendre()
        {
            if (!pose_) return;
            pose_ = false;
            for (int i = 0; i < repos.Length; i++) if (os[i]) os[i].localRotation = repos[i];
            if (bassin) bassin.localPosition = reposBassin;
        }

        void LateUpdate()
        {
            Rendre();
            if (!voiture) return;
            for (int i = 0; i < repos.Length; i++) repos[i] = os[i].localRotation;
            reposBassin = bassin.localPosition;
            pose_ = true;

            Vector3 u = voiture.up, f = voiture.forward, r = voiture.right;
            float t = Time.unscaledTime;
            // le siège du passager : le même, de l'autre côté
            var v = conduit ? volant : new Vector3(-volant.x, volant.y, volant.z);
            bassin.position = voiture.TransformPoint(v + new Vector3(0f, -0.325f, -0.37f));
            Jambe(jambeD, u, f, r);
            Jambe(jambeG, u, f, r);

            var enMain = arme ?? pistolet;
            var objet = arme != null ? objetArme : objetPistolet;
            bool longue = enMain != null && enMain.ADeuxMains;
            var tourne = Quaternion.AngleAxis(longue ? -8f : 0f, u);
            attention = Mathf.Lerp(attention, Attentif ? 1f : 0f, 1f - Mathf.Exp(-10f * Time.unscaledDeltaTime));
            Tourner(haut, Quaternion.AngleAxis(9f * attention, r) * tourne);
            float regard = Mathf.Lerp(6f * Mathf.Sin(t * 0.55f + genre * 1.7f), conduit ? 14f : -14f, attention);   // (il regarde devant, un peu à gauche, un peu à droite)
            Tourner(cou, Quaternion.AngleAxis(-7f * attention, r) * Quaternion.AngleAxis((longue ? 6f : 0f) + regard, u));
            if (longue) EnTravers(enMain, objet, u, tourne * f, tourne * r);
            else
            {
                AuRepos(gauche, u, f, r);
                if (enMain == null) AuRepos(droite, u, f, r);
                else CanonEnLAir(enMain, objet, u, f, r);
            }

            // d'une pose à l'autre ; l'arme suit la main qui la tient
            Vector3 lieu = Vector3.zero;
            var sens = Quaternion.identity;
            if (objet)
            {
                var inverse = Quaternion.Inverse(droite.main.rotation);
                lieu = inverse * (objet.position - droite.main.position);
                sens = inverse * objet.rotation;
            }
            if (depart != null)
            {
                float k = Mathf.SmoothStep(0f, 1f, (t - debut) / Duree);
                for (int i = 0; i < repos.Length; i++) os[i].localRotation = Quaternion.Slerp(depart[i], os[i].localRotation, k);
                if (k >= 1f) depart = null;
            }
            if (objet) objet.SetPositionAndRotation(droite.main.position + droite.main.rotation * lieu, droite.main.rotation * sens);
            for (int i = 0; i < repos.Length; i++) derniere[i] = os[i].localRotation;
            vue = true;

            // entre les deux sièges : son pistolet à plat, sa grenade
            float cote = conduit ? -1f : 1f;
            if (objetPistolet && objetPistolet != objet) Placer(objetPistolet, pistolet, voiture.TransformPoint(new Vector3(cote * 0.075f, 1.12f, 0.24f)), f, r * cote);
            if (objetGrenade) Placer(objetGrenade, grenade, voiture.TransformPoint(new Vector3(cote * 0.06f, 1.145f, 0.1f)), f, u);
        }

        // ───── Les poses (u : le haut ; f : l'avant de la voiture ; r : sa droite) ─────

        Vector3 Epaules => (droite.bras.position + gauche.bras.position) / 2f;

        // Assis : le pied devant, le genou en haut et un peu dehors, le pied à plat.
        void Jambe(UneJambe j, Vector3 u, Vector3 f, Vector3 r)
        {
            var sens = j.pied.rotation;
            GestePnj.PoserBras(j.cuisse, j.tibia, j.pied, bassin.position + f * 0.5f - u * 0.35f + r * (j.cote * 0.13f), r * (j.cote * 0.25f) + f * 0.3f + u, 1f);
            j.pied.rotation = sens;
        }

        // La main sur le volant ; à côté, sur la cuisse.
        void AuRepos(UneMain m, Vector3 u, Vector3 f, Vector3 r)
        {
            Vector3 dehors = r * m.cote;
            if (conduit) Saisir(m, voiture.TransformPoint(volant) + dehors * 0.18f - f * 0.03f + u * 0.05f, f * 0.6f + u * 0.5f, u * 0.8f - dehors * 0.3f, dehors * 0.8f - u * 0.8f, 40f);
            else Saisir(m, bassin.position + dehors * 0.13f + f * 0.28f + u * 0.15f, f * 0.9f - u * 0.2f, u * 0.2f - dehors * 0.8f, dehors * 0.8f - u * 0.4f, 12f);
        }

        // Son arme en travers du corps, le canon vers le bas et sa gauche.
        void EnTravers(ArmoireLivraison.Arme a, Transform objet, Vector3 u, Vector3 f, Vector3 r)
        {
            Vector3 d = (-r * 0.66f - u * 0.55f + f * 0.34f).normalized, prise = Epaules + r * 0.13f - u * 0.25f + f * 0.22f;
            Vector3 dessus = Vector3.ProjectOnPlane(u + f * 0.15f, d).normalized;
            var sens = Placer(objet, a, prise, d, dessus);
            Vector3 appui = prise + sens * (a.appui - a.poignee);
            Saisir(droite, prise, d * 0.8f - dessus * 0.1f, dessus, r * 0.8f - u * 0.7f - f * 0.3f, 38f);
            Saisir(gauche, appui - dessus * 0.015f, Vector3.Cross(dessus, d) * 0.8f + dessus * 0.35f, d, -r * 0.7f - u * 0.8f, 30f);
        }

        // D'une main, le canon en l'air.
        void CanonEnLAir(ArmoireLivraison.Arme a, Transform objet, Vector3 u, Vector3 f, Vector3 r)
        {
            Vector3 d = (u * 0.95f + r * 0.1f + f * 0.1f).normalized, prise = Epaules + r * 0.25f - u * 0.13f + f * 0.26f;
            Placer(objet, a, prise, d, -f * 0.6f - r * 0.8f);
            Saisir(droite, prise, d * 0.7f + f * 0.45f - r * 0.1f, -f * 0.55f - r * 0.5f + u * 0.25f, r * 0.5f - u * 0.9f, 38f);
        }

        // ───── Les os ─────

        static void Tourner(Transform t, Quaternion q) => t.rotation = q * t.rotation;

        // L'arme : la poignée à cet endroit, le canon vers « canon », son dessus vers « dessus ».
        static Quaternion Placer(Transform objet, ArmoireLivraison.Arme a, Vector3 prise, Vector3 canon, Vector3 dessus)
        {
            var sens = Quaternion.LookRotation(-canon, dessus);
            if (objet) objet.SetPositionAndRotation(prise - sens * a.poignee, sens);
            return sens;
        }

        // La paume sur ce point, les doigts vers « doigts », l'index du côté de « pouce », le coude vers « coude », les doigts pliés de cet angle.
        static void Saisir(UneMain m, Vector3 point, Vector3 doigts, Vector3 pouce, Vector3 coude, float plie)
        {
            doigts.Normalize();
            pouce = Vector3.ProjectOnPlane(pouce, doigts).normalized;
            GestePnj.PoserBras(m.bras, m.avant, m.main, point - doigts * Paume - Vector3.Cross(doigts, pouce) * (m.cote * Epaisseur), coude, 1f);
            Vector3 f = m.majeur.position - m.main.position, a = m.index.position - m.auriculaire.position;
            Tourner(m.main, Quaternion.LookRotation(doigts, pouce) * Quaternion.Inverse(Quaternion.LookRotation(f, a)));
            var plier = Quaternion.AngleAxis(plie, Vector3.Cross(doigts, Vector3.Cross(doigts, pouce) * m.cote));
            foreach (var d in m.doigts) Tourner(d, plier);
        }
    }
}
