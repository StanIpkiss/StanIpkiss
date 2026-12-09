using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Ranch
{
    // La boussole, en haut de l'écran : une bande qui défile quand on tourne la tête, avec les points cardinaux
    // (N, NE, E, SE, S, SW, W, NW) et de petits traits, et une icône orange sur la direction de l'objectif (posé par le
    // tutoriel, plus tard par les objectifs) ; derrière soi, l'icône reste au bord du côté où il faut tourner. À moins
    // de « distanceAffichee » mètres, la distance s'écrit sous l'icône. Le nord est +Z dans la scène.
    public class Boussole : MonoBehaviour
    {
        static readonly (string nom, float angle)[] Cardinaux =
        {
            ("N", 0f), ("NE", 45f), ("E", 90f), ("SE", 135f), ("S", 180f), ("SW", 225f), ("W", 270f), ("NW", 315f),
        };

        [Tooltip("La bande (masquée sur ses bords) où défilent les lettres et l'icône.")]
        [SerializeField] RectTransform bande;
        [SerializeField] RectTransform icone;
        [SerializeField] TMP_Text texteDistance;
        int metresAffiches = -1;
        [Tooltip("La mission en cours, écrite sous la boussole (vide : rien).")]
        [SerializeField] TMP_Text texteMission;
        [Tooltip("Degrés montrés d'un bord à l'autre de la bande.")]
        [SerializeField, Range(60f, 360f)] float champ = 180f;
        [Tooltip("En dessous de ces mètres, la distance de l'objectif s'écrit sous l'icône.")]
        [SerializeField, Min(0f)] float distanceAffichee = 50f;
        [Tooltip("Un petit trait tous les … degrés (entre les lettres).")]
        [SerializeField, Min(5f)] float pasTraits = 15f;

        static Vector3? objectif;
        static string mission;

        // L'objectif à montrer, et la mission écrite sous la boussole (null : la même qu'avant).
        public static void Viser(Vector3 point, string texte = null)
        {
            objectif = point;
            if (texte != null) mission = texte;
        }

        public static void Effacer()
        {
            objectif = null;
            mission = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reinitialiser() => Effacer();

        // Construite avant d'avoir sa ligne de mission (scène faite avant) : le générateur la lui donne.
        public bool AUneMission => texteMission;

        readonly List<(RectTransform rect, Graphic graphique, float angle)> reperes = new List<(RectTransform, Graphic, float)>();
        Camera vue;

        void Awake()
        {
            // Les lettres, puis les traits entre elles.
            foreach (var (nom, angle) in Cardinaux)
            {
                bool principal = nom.Length == 1;
                var lettre = FabriqueUI.Texte(bande, nom, nom, principal ? 22 : 17, TextAnchor.MiddleCenter, Color.white);
                lettre.fontStyle = principal ? FontStyles.Bold : FontStyles.Normal;
                FabriqueUI.Contourer(lettre, new Color(0f, 0f, 0f, 0.8f));
                FabriqueUI.Placer(lettre.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 3f), new Vector2(40f, 30f));
                reperes.Add((lettre.rectTransform, lettre, angle));
            }
            for (float angle = 0f; angle < 360f; angle += pasTraits)
            {
                if (Mathf.Repeat(angle, 45f) < 0.01f) continue;
                var trait = FabriqueUI.Panneau(bande, "Trait", new Color(1f, 1f, 1f, 0.5f));
                FabriqueUI.Placer(trait.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 2f), new Vector2(2f, 8f));
                reperes.Add((trait.rectTransform, trait, angle));
            }
            icone.SetAsLastSibling();
            ConstruireClan();
        }

        // ───── le clan du territoire (2026-11-12, Benjamin : « le joueur se sert de la boussole : quand il entre dans une zone qui
        // appartient à un clan, ça affiche le clan » ; puis « au centre en dessous de la boussole, un effet qui apparaît pendant 3 s et
        // disparaît ») : en ENTRANT dans le territoire d'un clan, son nom, dans sa couleur, centré sous la bande : il descend un peu en
        // grossissant et en apparaissant (0,4 s), reste (dureeNomClan), puis s'efface en remontant (0,6 s). Terre neutre : rien.
        [Tooltip("Secondes pendant lesquelles le nom du clan reste sous la boussole quand on entre dans son territoire (sans l'apparition et le fondu).")]
        [SerializeField, Min(0.5f)] float dureeNomClan = 3f;
        const float ApparitionClan = 0.4f, FonduClan = 0.6f, GlisseClan = 10f;
        TextMeshProUGUI texteClan;
        Clan clanIci = Clan.Aucun;
        float prochainRegard, debutClan = -100f;
        readonly Vector3[] coins = new Vector3[4];

        void ConstruireClan()
        {
            texteClan = FabriqueUI.Texte(bande.parent, "Clan", "", 24, TextAnchor.MiddleCenter, Color.white);
            texteClan.font = StyleRanch.Titre;
            texteClan.textWrappingMode = TextWrappingModes.NoWrap;
            texteClan.characterSpacing = 4f;
            FabriqueUI.Contourer(texteClan, new Color(0f, 0f, 0f, 0.85f));
            var r = texteClan.rectTransform;
            r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f);
            r.pivot = new Vector2(0.5f, 1f);
            r.sizeDelta = new Vector2(420f, 34f);
            texteClan.alpha = 0f;
        }

        void MettreAJourClan(Vector3 position)
        {
            if (!texteClan) return;
            float t = Time.unscaledTime;
            if (t >= prochainRegard)
            {
                prochainRegard = t + 0.5f;
                var ici = TerritoireClan.ClanEn(position);
                if (ici != clanIci)
                {
                    clanIci = ici;
                    if (ici != Clan.Aucun)
                    {
                        texteClan.text = Clans.Nom(ici);
                        var c = Clans.Couleur(ici);
                        texteClan.color = new Color(c.r, c.g, c.b, 0f);
                        debutClan = t;
                    }
                }
            }

            // l'effet : apparition (descend et grossit), tenue, fondu (remonte)
            float age = t - debutClan, total = ApparitionClan + dureeNomClan + FonduClan;
            float alpha = 0f, decalage = 0f, echelle = 1f;
            if (age >= 0f && age < total)
            {
                if (age < ApparitionClan)
                {
                    float k = Mathf.SmoothStep(0f, 1f, age / ApparitionClan);
                    alpha = k;
                    decalage = (1f - k) * GlisseClan;
                    echelle = Mathf.Lerp(0.85f, 1f, k);
                }
                else if (age < ApparitionClan + dureeNomClan) alpha = 1f;
                else
                {
                    float k = Mathf.SmoothStep(0f, 1f, (age - ApparitionClan - dureeNomClan) / FonduClan);
                    alpha = 1f - k;
                    decalage = k * GlisseClan;
                }
            }
            texteClan.alpha = alpha;
            texteClan.gameObject.SetActive(alpha > 0f);
            if (alpha <= 0f) return;

            // centré sous la bande (8 px dessous), glissé de « decalage » px vers le haut
            var r = texteClan.rectTransform;
            bande.GetWorldCorners(coins);
            Vector3 basMilieu = (coins[0] + coins[3]) / 2f;
            r.position = basMilieu - bande.up * ((8f - decalage) * bande.lossyScale.y);
            r.localScale = Vector3.one * echelle;
        }

        // ───── les TÂCHES SUIVIES (2026-11-18, Benjamin : « chaque tâche doit désigner l'endroit dans la boussole avec l'objectif ») : une
        // icône (comme celle de l'objectif) par tâche suivie qui a un lieu (Objectifs.Taches) ; derrière soi, au bord. Celle qu'on regarde
        // (la plus proche du milieu, à moins de « ecartTexteTache » degrés) a son texte et sa distance écrits dessous. ─────
        [Tooltip("Une tâche suivie dont l'icône est à moins de ces degrés du milieu de la boussole : son texte et sa distance s'écrivent dessous.")]
        [SerializeField, Range(1f, 45f)] float ecartTexteTache = 12f;
        readonly List<Objectifs.Tache> taches = new List<Objectifs.Tache>();
        // Chaque icône de tâche a sa distance dessous, TOUJOURS (2026-11-18, Benjamin : « on doit voir à combien de mètres de l'objectif à
        // chaque fois que l'objectif est visible »).
        readonly List<(RectTransform icone, TMP_Text distance)> iconesTaches = new List<(RectTransform, TMP_Text)>();
        readonly List<int> metresIcones = new List<int>();
        TextMeshProUGUI texteTache;
        string texteTacheAffiche;

        static string Distance(int metres) => metres >= 1000 ? $"{metres / 1000f:0.0} km" : $"{metres} m";

        void MontrerTaches(float cap, float demiLargeur, float demiChamp)
        {
            Objectifs.Taches(taches);
            // (2026-12-02) le REPÈRE posé sur la carte du téléphone (CarteTelephone) : une icône de plus, avec sa distance ; arrivé, il s'efface
            CarteTelephone.Verifier(vue.transform.position);
            if (CarteTelephone.ARepere)
                taches.Add(new Objectifs.Tache { cle = "repere_carte", texte = Langue.T(CarteTelephone.NomRepere), suivie = true, aUnLieu = true, lieu = CarteTelephone.Repere });
            int n = 0, regardee = -1;
            float meilleur = ecartTexteTache, xRegardee = 0f;
            for (int i = 0; i < taches.Count; i++)
            {
                var t = taches[i];
                if (!t.suivie || !t.aUnLieu) continue;
                Vector3 vers = t.lieu - vue.transform.position;
                vers.y = 0f;
                float ecart = Mathf.DeltaAngle(cap, Mathf.Atan2(vers.x, vers.z) * Mathf.Rad2Deg);
                float x = Mathf.Clamp(ecart / demiChamp, -1f, 1f) * demiLargeur;
                if (n >= iconesTaches.Count)
                {
                    var copie = Instantiate(icone, icone.parent);
                    copie.name = "Tâche";
                    var d = Instantiate(texteDistance, texteDistance.rectTransform.parent);
                    d.name = "Distance de la tâche";
                    iconesTaches.Add((copie, d));
                    metresIcones.Add(-1);
                }
                var (r, distance) = iconesTaches[n];
                r.gameObject.SetActive(true);
                r.anchoredPosition = new Vector2(x, icone.anchoredPosition.y);
                distance.gameObject.SetActive(true);
                var rd = distance.rectTransform;
                rd.anchoredPosition = new Vector2(x, texteDistance.rectTransform.anchoredPosition.y);
                int metres = Mathf.RoundToInt(vers.magnitude);
                if (metres != metresIcones[n]) { metresIcones[n] = metres; distance.text = Distance(metres); }
                n++;
                if (Mathf.Abs(ecart) < meilleur) { meilleur = Mathf.Abs(ecart); regardee = i; xRegardee = x; }
            }
            for (int i = n; i < iconesTaches.Count; i++)
            {
                iconesTaches[i].icone.gameObject.SetActive(false);
                iconesTaches[i].distance.gameObject.SetActive(false);
            }

            if (!texteTache)
            {
                texteTache = FabriqueUI.Texte(texteDistance.rectTransform.parent, "Tâche regardée", "", 18, TextAnchor.UpperCenter, Color.white);
                texteTache.font = StyleRanch.Moyenne;
                texteTache.textWrappingMode = TextWrappingModes.NoWrap;
                FabriqueUI.Contourer(texteTache, new Color(0f, 0f, 0f, 0.85f));
                var rt = texteTache.rectTransform;
                rt.anchorMin = rt.anchorMax = texteDistance.rectTransform.anchorMin;
                rt.pivot = new Vector2(0.5f, 1f);
                rt.sizeDelta = new Vector2(600f, 26f);
            }
            bool montre = regardee >= 0;
            if (texteTache.gameObject.activeSelf != montre) texteTache.gameObject.SetActive(montre);
            if (!montre) return;
            // Le texte de la tâche, sous sa distance.
            string texte = taches[regardee].texte;
            if (texte != texteTacheAffiche) texteTache.text = texteTacheAffiche = texte;
            var rdist = texteDistance.rectTransform;
            texteTache.rectTransform.anchoredPosition = new Vector2(xRegardee, rdist.anchoredPosition.y - rdist.sizeDelta.y * 0.5f - 2f);
        }

        void LateUpdate()
        {
            if (!vue || !vue.isActiveAndEnabled) vue = Camera.main;
            if (!vue) return;
            float cap = vue.transform.eulerAngles.y, demiLargeur = bande.rect.width / 2f, demiChamp = champ / 2f;
            MettreAJourClan(vue.transform.position);

            foreach (var (rect, graphique, angle) in reperes)
            {
                float ecart = Mathf.DeltaAngle(cap, angle);
                bool visible = Mathf.Abs(ecart) <= demiChamp;
                rect.gameObject.SetActive(visible);
                if (!visible) continue;
                rect.anchoredPosition = new Vector2(ecart / demiChamp * demiLargeur, rect.anchoredPosition.y);
                // Il s'efface vers les bords.
                var couleur = graphique.color;
                couleur.a = Mathf.Clamp01((1f - Mathf.Abs(ecart) / demiChamp) * 3f) * (graphique is TMP_Text ? 1f : 0.5f);
                graphique.color = couleur;
            }

            if (texteMission)
            {
                bool aMission = !string.IsNullOrWhiteSpace(mission);
                if (texteMission.gameObject.activeSelf != aMission) texteMission.gameObject.SetActive(aMission);
                // (écrit seulement si le texte change : un TMP_Text réécrit la même chaîne reconstruit son maillage)
                string texteDeMission = Langue.T(mission) ?? "";
                if (texteMission.text != texteDeMission) texteMission.text = texteDeMission;
            }
            MontrerTaches(cap, demiLargeur, demiChamp);
            bool aObjectif = objectif.HasValue;
            icone.gameObject.SetActive(aObjectif);
            texteDistance.gameObject.SetActive(false);
            if (!aObjectif) return;
            Vector3 vers = objectif.Value - vue.transform.position;
            vers.y = 0f;
            float ecartObjectif = Mathf.DeltaAngle(cap, Mathf.Atan2(vers.x, vers.z) * Mathf.Rad2Deg);
            // Derrière soi : au bord, du côté où il faut tourner.
            float x = Mathf.Clamp(ecartObjectif / demiChamp, -1f, 1f) * demiLargeur;
            icone.anchoredPosition = new Vector2(x, icone.anchoredPosition.y);
            float distance = vers.magnitude;
            if (distance < distanceAffichee)
            {
                texteDistance.gameObject.SetActive(true);
                // Le texte ne change que d'un mètre à l'autre (sinon une chaîne neuve à chaque image).
                int metres = Mathf.RoundToInt(distance);
                if (metres != metresAffiches)
                {
                    metresAffiches = metres;
                    texteDistance.text = $"{metres} m";
                }
                var rect = texteDistance.rectTransform;
                rect.anchoredPosition = new Vector2(x, rect.anchoredPosition.y);
            }
        }
    }
}
