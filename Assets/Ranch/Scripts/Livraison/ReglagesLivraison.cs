using UnityEngine;

namespace Ranch
{
    // LES RÉGLAGES DE LA LIVRAISON À PROTÉGER (Docs/LivraisonProtegee.md, 2026-12-27) : tout ce qui se monte ou se baisse, au même endroit. Un fichier
    // (Assets/Ranch/ReglagesLivraison.asset) : changé en Play, il garde ses valeurs. Aussi dans la fenêtre « Livraison à protéger ».
    public class ReglagesLivraison : ScriptableObject
    {
        [Header("Les dégâts de la remorque")]
        [Tooltip("Un choc : ce que perd la remorque (%) par m/s perdu au-delà d'un petit choc. (2 : un mur à 50 km/h coûte 22 %.)")]
        [Range(0f, 8f)] public float degatsChoc = 2f;
        [Tooltip("Un choc plus doux que ça (km/h) n'abîme rien.")]
        [Range(0f, 30f)] public float chocDoux = 10f;

        // (les barrages posés : refusés au 16e essai, éteints)
        [HideInInspector] public float poidsBlocage = 6f;

        [Header("Les Hill sur la carte")]
        [Tooltip("Combien de groupes sur la carte.")]
        [Range(0, 4)] public int groupesPostes = 3;
        [Tooltip("Parmi eux, combien roulent sur les routes ; les autres attendent, cachés. 0 : personne ne bouge, il reste toujours un trajet sans personne.")]
        [Range(0, 4)] public int groupesQuiRoulent = 2;
        [Tooltip("À quelle vitesse ils roulent quand ils ne t'ont pas vu (km/h).")]
        [Range(20f, 80f)] public float vitesseTournee = 45f;
        [Tooltip("Ceux qui roulent cherchent sur ton chemin, entre toi et l'abattoir (0 : au hasard partout ; plus haut : tu tombes presque toujours sur eux).")]
        [Range(0f, 4f)] public float surTonChemin = 1f;
        [Tooltip("Jusqu'où ils te voient (m).")]
        [Range(15f, 120f)] public float porteeVue = 60f;
        [Tooltip("Le temps pour te reconnaître : de tout près, puis au bout de leur vue (s).")]
        public Vector2 tempsPourVoir = new Vector2(0.4f, 1.6f);

        [Tooltip("Qui ils sont : leurs fiches de personnage (leur corps et leur tenue des Hill). Tirés au sort à chaque livraison. Rempli tout seul s'il est vide.")]
        public ProfilPnj[] visagesHill = new ProfilPnj[0];

        [Header("La poursuite")]
        [Tooltip("Leur moteur (1 : comme le tien). Plus haut : ils te rattrapent plus vite.")]
        [Range(0.8f, 1.8f)] public float moteurHill = 1.2f;
        [Tooltip("Un groupe qui ne te voit plus pendant tant de secondes te perd. Plus bas : plus facile de les semer.")]
        [Range(2f, 60f)] public float secondesSansTeVoir = 12f;
        [Tooltip("Ils ne s'arrêtent qu'à cette distance de l'abattoir (m) : la livraison est gagnée à 16.")]
        [Range(16f, 80f)] public float finDePoursuite = 18f;

        [Header("Comment ils t'arrêtent")]
        [Tooltip("Combien de coups d'épaule dans ta cabine avant de passer devant et de freiner. Le deuxième pick-up, lui, tape sans arrêt.")]
        [Range(0, 6)] public int coupsEpaule = 1;
        [Tooltip("Entre deux coups d'épaule (s), au moins et au plus. Plus bas : ils s'acharnent.")]
        public Vector2 reposCoups = new Vector2(1.2f, 2.2f);
        [Tooltip("La force de ces coups : de combien tu es poussé (1 : un simple contact).")]
        [Range(1f, 4f)] public float forcePercute = 1.7f;
        [Tooltip("Ce que pèse celui qui freine devant toi (toi : 1,8). Plus haut : il t'arrête plus vite.")]
        [Range(0.8f, 6f)] public float poidsBarrage = 2.5f;
        [Tooltip("Tu leur rentres dedans fort (de face 30 km/h, de côté 15) : le moteur cale tant de secondes. 0 : jamais.")]
        [Range(0f, 15f)] public float dureeCale = 2.5f;
        [Tooltip("Un choc à 30 km/h entre un Hill et ta remorque : ce qu'elle perd (%). Un petit choc (« Choc Doux ») : rien.")]
        [Range(0f, 25f)] public float degatsPercute = 5f;
        [Tooltip("Un Hill fonce EXPRÈS dans ta remorque, à 30 km/h : ce qu'elle perd (%). Au moins la moitié, même doucement. 0 : ils ne le font jamais.")]
        [Range(0f, 25f)] public float degatsBelier = 8f;
        [Tooltip("Après avoir foncé dans ta remorque, le même Hill attend tant de secondes avant de recommencer, au moins et au plus.")]
        public Vector2 reposBelier = new Vector2(9f, 15f);

        [Header("Comme un vrai conducteur (sinon, on ne peut pas les passer)")]
        [Tooltip("Tu donnes un coup de volant : il s'en aperçoit tant de secondes après. Plus haut : plus facile à feinter.")]
        [Range(0f, 2f)] public float tempsReaction = 0.6f;
        [Tooltip("La chance qu'il devine de quel côté tu pars (0 : jamais, tu le passes presque toujours ; 1 : il te suit à chaque fois).")]
        [Range(0f, 1f)] public float chanceDeviner = 0.6f;
        [Tooltip("Comme il accélère près de toi (km/h gagnés par seconde ; ton pick-up à vide : 14, avec la remorque : 10). Il démarre en douceur.")]
        [Range(3f, 30f)] public float repriseHill = 12f;
        [Tooltip("Tu l'as passé : il est surpris tant de secondes avant de repartir. Plus haut : tu prends plus d'avance.")]
        [Range(0f, 6f)] public float repitDepasse = 1f;

        [Header("Comment tu te défends")]
        [Tooltip("Contre leur pick-up, en accélérant : tu le pousses jusqu'à cette vitesse (km/h). Vers un bout, il tourne et te laisse passer. 0 : il ne bouge pas.")]
        [Range(0f, 14f)] public float vitessePousser = 9f;
        [Tooltip("Leur pick-up écarté du passage : il lui faut tant de secondes pour repartir. Plus haut : tu prends plus d'avance.")]
        [Range(0f, 8f)] public float repitEcarte = 2f;
        [Tooltip("Un homme touché plus vite que ça (km/h) est renversé et reste à terre. Moins vite : il est poussé de côté.")]
        [Range(5f, 60f)] public float vitesseEcraser = 10f;
        [Tooltip("La chance qu'un homme se jette de côté quand tu fonces sur lui (0 : jamais ; 1 : toujours).")]
        [Range(0f, 1f)] public float chanceEsquive = 0.35f;

        [Header("La confrontation")]
        [Tooltip("Ton pick-up arrêté tant de secondes près d'eux : ils descendent.")]
        [Range(0.2f, 4f)] public float tempsArrete = 0.7f;
        [Tooltip("Accroché à ta portière ouverte, il lui faut ça pour te sortir (s). Plus haut : tu as plus de temps pour repartir.")]
        [Range(0.2f, 5f)] public float secondesPortiere = 1.2f;
        [Tooltip("Au-dessus de cette vitesse (m/s ; 4 : 14 km/h), celui qui tient ta portière lâche.")]
        [Range(1f, 10f)] public float vitesseSecouer = 4f;
        [Tooltip("Le deuxième homme attend tant de secondes avant de frapper à son tour.")]
        [Range(0f, 15f)] public float attenteDuSecond = 3.5f;
        [Tooltip("Combien te frappent en même temps, au plus ; les autres attendent leur tour, autour.")]
        [Range(1, 6)] public int hommesEnsemble = 2;

        [Header("Si tu livres sans arme (eux non plus n'en ont pas)")]
        [Tooltip("Combien de pick-up dans chaque groupe (deux hommes par pick-up). À deux : un devant, un derrière. À un seul, ils ne t'arrêtent presque jamais.")]
        [Range(1, 2)] public int pickUpSansArme = 2;

        [Header("Si tu livres avec une arme")]
        [Tooltip("Combien de pick-up dans chaque groupe (deux hommes armés par pick-up). À deux : un devant, un derrière.")]
        [Range(1, 2)] public int pickUpParGroupe = 2;
        [Tooltip("Leur pick-up se pousse moins vite que sans arme (km/h) : sous les balles, pousser ne suffit plus.")]
        [Range(0f, 14f)] public float vitessePousserArme = 4f;
        [Tooltip("Descendus, ils ne tirent pas avant tant de secondes : le temps de te mettre à l'abri.")]
        [Range(0f, 10f)] public float delaiPremiersTirs = 2.5f;
        [Tooltip("Combien sortent de leur abri pour tirer en même temps ; les autres attendent leur tour.")]
        [Range(1, 8)] public int tireursEnsemble = 2;
        [Tooltip("Le nombre de balles qu'il tire avant de retourner se cacher, au moins et au plus.")]
        public Vector2 ballesParSortie = new Vector2(3f, 4f);
        [Tooltip("Le temps qu'il reste caché entre deux sorties (s), au moins et au plus.")]
        public Vector2 tempsCache = new Vector2(1f, 2f);
        [Tooltip("Tu restes caché : au bout de tant de secondes sans te voir, l'un d'eux fait le tour pour t'avoir.")]
        [Range(1f, 30f)] public float patienceContourner = 5f;
        [Tooltip("Comme ils visent (1 : 60 % de près, 15 % à 25 m). Plus bas : ils te ratent plus.")]
        [Range(0.1f, 2f)] public float precisionHill = 1.2f;
        [Tooltip("La même, quand tu bouges : à multiplier (0,5 : ils te touchent deux fois moins).")]
        [Range(0.1f, 1f)] public float precisionSiTuBouges = 0.5f;
        [Tooltip("Tes hommes près de toi : les Hill les touchent tant de fois moins (1 : pareil).")]
        [Range(0.2f, 1f)] public float risqueACoteDeToi = 1f;
        [Tooltip("Tes hommes laissés loin de toi : les Hill les touchent tant de fois plus (1 : pareil).")]
        [Range(1f, 3f)] public float risqueLoinDeToi = 1.8f;
        [Tooltip("Jusqu'où c'est « près de toi », à partir d'où c'est « loin » (m).")]
        public Vector2 distancesHommes = new Vector2(30f, 80f);
        [Tooltip("La même, quand tu restes au volant : la cabine te protège un peu.")]
        [Range(0f, 1f)] public float precisionDansLaCabine = 0.6f;
        [Tooltip("Ce que t'enlève une de leurs balles (ta vie : 100). À 0 : K.O.")]
        [Range(1f, 100f)] public float degatsDeLeursBalles = 25f;

        [Header("Ce qu'ils volent (jamais tout)")]
        [Tooltip("La part des bêtes volées, au moins et au plus. (0,25 à 0,38 : 1 sur 2, 1 ou 2 sur 4, 2 ou 3 sur 8.)")]
        public Vector2 partVolee = new Vector2(0.25f, 0.38f);

        // ───── AVEC UN HOMME DE MAIN (17e essai, Benjamin : « avec les hommes de main, ajouter de la difficulté, peut-être l'IA un peu plus nerveuse, un peu
        // plus nombreux ») : les mêmes réglages, un cran plus dur. LivraisonProtegee le dit à chaque départ. Seul, rien ne change. ─────
        // SELON SES HOMMES (« quand on est tout seul, un peu plus facile », « avec des hommes de main, vraiment plus dur ») : 0, seul ; 1, un homme de main ou une
        // voiture d'escorte ; 2, deux voitures.
        [System.NonSerialized] public int niveau;
        public bool nerveux { get => niveau > 0; set => niveau = value ? Mathf.Max(1, niveau) : 0; }
        // Un autre groupe vient, tant de secondes après que le premier l'a vu ; et combien de groupes après lui à la fois. Seul : un groupe, c'est tout.
        public float AutreGroupe => niveau > 1 ? 6f : niveau > 0 ? 12f : float.MaxValue;
        public int GroupesEnsemble => niveau > 1 ? 3 : 2;
        float Vif(float valeur, float part) => nerveux ? valeur * part : valeur;
        public int Groupes => nerveux ? Mathf.Min(4, groupesPostes + 1) : groupesPostes;
        public int QuiRoulent => Mathf.Min(Groupes, groupesQuiRoulent + niveau);
        public float Reaction => Vif(tempsReaction, 0.65f);
        public float Devine => nerveux ? Mathf.Min(1f, chanceDeviner + 0.15f) : chanceDeviner;
        public float Reprise => Vif(repriseHill, 1.15f);
        public float Repit => Vif(repitDepasse, 0.6f);
        public int Epaules => coupsEpaule + (nerveux ? 1 : 0);
        public float ReposCoups => Vif(Random.Range(reposCoups.x, reposCoups.y), 0.7f);
        public float ReposRafale => Vif(1f, 0.75f);
        public float TempsCache => Vif(Random.Range(tempsCache.x, tempsCache.y), 0.75f);
        public int Tireurs => tireursEnsemble + (nerveux ? 1 : 0);
        // (2026-12-28, Benjamin : « c'est plus facile qu'avant […] trop facile » : ils tirent plus tôt, visent mieux, le contournent plus vite)
        public float Precision => Vif(precisionHill, 1.2f);
        public float PremiersTirs => Vif(delaiPremiersTirs, 0.6f);
        public float Patience => Vif(patienceContourner, 0.6f);

        // Combien de bêtes ils prennent sur « n » : au moins une, jamais toutes. « hasard » : 0 à 1.
        public int Volees(int n, float hasard)
        {
            if (n <= 1) return 0;
            int moins = Mathf.Clamp(Mathf.RoundToInt(n * partVolee.x), 1, n - 1), plus = Mathf.Clamp(Mathf.RoundToInt(n * partVolee.y), moins, n - 1);
            return Mathf.Min(plus, moins + Mathf.FloorToInt(hasard * (plus - moins + 1)));
        }
    }
}
