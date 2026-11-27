using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Ranch
{
    // La séance de désensibilisation, première compétence du cheval de particulier (Benjamin, 2026-11-05) : « avancer, attendre ». Les objets (ObjetEffrayant) sont posés dans la
    // carrière dès le lancement, et disparaissent à la fin. Monté, le joueur amène le cheval à chacun, l'un après l'autre. Plus il avance près de l'objet, plus le cheval se tend :
    // l'écran tremble (« plus ça tremble, plus tu gères pas ») ; à l'arrêt, ou apaisé de la voix, il se détend. À bout, il fait une vraie réaction de peur (PeurCheval) : c'est
    // une erreur ; à `erreursPourPerdre`, la séance est ratée. Tous les objets atteints : séance réussie (EducationCheval : 3 séances = 100 %). Cheval le mène depuis son Update.
    // Une ou deux fois dans la séance, au hasard, en approchant d'un objet, il se cabre : le joueur le calme au clic gauche, comme au lasso (RepereCalme montre où il en est).
    [System.Serializable]
    public class SeanceDesensibilisation
    {
        [Tooltip("Où sont posés les objets, dans la carrière (m autour de son centre) : bâche, drapeau, bidon. Entre les obstacles.")]
        public Vector3[] places = { new Vector3(-4f, 0f, -2f), new Vector3(4f, 0f, 6f), new Vector3(3f, 0f, -6f) };
        [Tooltip("Erreurs qui font perdre la séance : à 2, la deuxième erreur la termine.")]
        [Min(1)] public int erreursPourPerdre = 2;
        [Tooltip("À moins de tant de mètres de l'objet, le cheval le remarque : il se tend s'il avance.")]
        [Min(1f)] public float rayonTension = 9f;
        [Tooltip("À moins de tant de mètres de l'objet, c'est gagné : il le touche du nez (ou marche sur la bâche). Le cerne jaune a ce rayon.")]
        [Min(0.5f)] public float distanceContact = 2.4f;

        [Header("Tension (0 à 1, à 1 il fait un écart)")]
        [Tooltip("Tension gagnée par seconde en avançant : au bord de la zone, et tout près de l'objet. À 0,2 et 0,6, il faut s'arrêter une ou deux fois au pas.")]
        [Min(0f)] public float monteeLoin = 0.2f, monteePres = 0.6f;
        [Tooltip("Plus vite que le pas, sa tension monte tant de fois plus vite.")]
        [Min(1f)] public float facteurVite = 3f;
        [Tooltip("Tension perdue par seconde à l'arrêt.")]
        [Min(0f)] public float descente = 0.6f;
        [Tooltip("Tremblement de l'écran (degrés) à la tension maximale.")]
        [Min(0f)] public float secousseMax = 0.9f;
        [Tooltip("Tension après un écart : il revient sur ses gardes.")]
        [Range(0f, 1f)] public float tensionApresEcart = 0.3f;

        [Header("Il se cabre : le calmer au clic gauche")]
        [Tooltip("Cabrages dans une séance : tirés au sort entre ces deux nombres, chacun sur un objet différent.")]
        public Vector2Int nombreCabrages = new Vector2Int(1, 2);
        [Tooltip("Il se cabre à une distance de l'objet tirée au sort entre ces deux valeurs (m).")]
        public Vector2 distanceCabrage = new Vector2(3.5f, 6.5f);
        [Tooltip("Son calme (0 à 1) quand il se cabre : à 1 il est calmé, à 0 il fait un écart, et c'est une erreur.")]
        [Range(0.05f, 0.95f)] public float calmeDepart = 0.35f;
        [Tooltip("Calme gagné par clic gauche. Il faut plus de clics par seconde que perte / gain pour le calmer : 3 ici.")]
        [Min(0f)] public float gainParClic = 0.08f;
        [Tooltip("Calme perdu par seconde.")]
        [Min(0f)] public float perteParSeconde = 0.22f;
        [Tooltip("Tremblement de l'écran (degrés) pendant qu'il se débat.")]
        [Min(0f)] public float secousseCabrage = 1.5f;

        [Header("Chaque séance réussie durcit un peu la suivante")]
        [Tooltip("Sa tension monte plus vite de tant, par séance déjà réussie (0,1 : +10 % à la 2e séance, +20 % à la 3e).")]
        [Min(0f)] public float tensionParPalier = 0.1f;
        [Tooltip("Son calme se perd plus vite de tant, par séance déjà réussie (0,15 : 3,2 clics par seconde à la 2e séance, 3,6 à la 3e, au lieu de 2,75).")]
        [Min(0f)] public float calmeParPalier = 0.15f;

        [Header("Lui parler doucement")]
        public Key toucheApaiser = Key.H;
        [Tooltip("Secondes entre deux appuis, et secondes que dure l'effet d'un appui : pendant ce temps, sa tension monte deux fois moins vite et descend deux fois plus vite.")]
        [Min(0f)] public float delaiApaiser = 2f, dureeApaise = 1.5f;

        const string ObjLieu = "seance.desensibilisation.lieu", ObjSeance = "seance.desensibilisation";
        const float VitesseArret = 0.3f, SeuilRale = 0.7f, SeuilSoulagement = 0.2f, EcartRale = 3f, MargeVitessePas = 1.2f;
        // Le clip du cabrage : l'ordre tenu un instant, le temps minimum avant de lire s'il joue encore, sa durée au plus ; il se cabre une fois presque arrêté.
        const float TenueOrdreCabrage = 0.15f, AttenteClipCabrage = 0.3f, ClipMax = 3f, VitesseCabrage = 0.5f;

        public bool EnCours { get; private set; }
        public float Tension { get; private set; }
        // Il se cabre : le joueur ne le commande plus, Cheval l'arrête.
        public bool Retenu { get; private set; }
        public float Calme { get; private set; }

        enum Issue { EnCours, Calme, Rate }

        readonly List<ObjetEffrayant> objets = new List<ObjetEffrayant>();
        Carriere carriere;
        // Les séances déjà réussies : elles durcissent celle-ci.
        int palier;
        int indexObjet, erreurs;
        bool surPlace, tendu, clipLance;
        float prochainApaisement, finApaise, debutClip;
        // À quelle distance il se cabre devant chaque objet (0 : pas devant celui-là).
        float[] cabrages;
        Issue issue;
        string nomTouche;
        Key toucheDuNom;
        Cheval chevalRetenu;
        Joueur secoue;

        public void Commencer(Carriere laCarriere, int palierDeLaSeance)
        {
            carriere = laCarriere;
            palier = palierDeLaSeance;
            EnCours = true;
            surPlace = tendu = false;
            indexObjet = erreurs = 0;
            Tension = 0f;
            prochainApaisement = finApaise = 0f;
            var genres = (ObjetEffrayant.Genre[])System.Enum.GetValues(typeof(ObjetEffrayant.Genre));
            for (int i = 0; i < genres.Length && i < places.Length; i++)
                objets.Add(ObjetEffrayant.Creer(genres[i], carriere.transform, places[i], distanceContact));
            TirerCabrages();
            Objectifs.Ajouter(ObjLieu, "Aller à la carrière");
        }

        // Combien de cabrages, devant quels objets, à quelle distance : tiré au sort à chaque séance.
        void TirerCabrages()
        {
            cabrages = new float[objets.Count];
            int restants = Mathf.Min(Random.Range(nombreCabrages.x, nombreCabrages.y + 1), objets.Count);
            for (int i = 0; i < objets.Count && restants > 0; i++)
            {
                // Chaque objet a sa chance, de quoi tomber juste à la fin.
                if (Random.value >= restants / (float)(objets.Count - i)) continue;
                cabrages[i] = Random.Range(distanceCabrage.x, distanceCabrage.y);
                restants--;
            }
        }

        // Une image, la séance en cours.
        public void Suivre(Cheval cheval, float dt)
        {
            if (!surPlace)
            {
                if (!cheval.EnSelle || !carriere.Contient(cheval.transform.position)) return;
                surPlace = true;
                Objectifs.Cocher(ObjLieu);
                objets[indexObjet].Signaler(true);
                EcrireObjectif();
            }
            if (!cheval.EnSelle || cheval.Peur.Active)
            {
                Secouer(null, 0f);
                return;
            }
            var joueur = cheval.Cavalier;
            var objet = objets[indexObjet];
            if (Retenu)
            {
                SuivreCabrage(cheval, joueur, objet, dt);
                return;
            }
            float distance = Vector3.ProjectOnPlane(objet.transform.position - cheval.transform.position, Vector3.up).magnitude;
            if (distance <= distanceContact)
            {
                Atteindre(cheval);
                return;
            }

            bool zone = distance < rayonTension;
            float vitesse = Mathf.Abs(cheval.Vitesse);
            if (cabrages[indexObjet] > 0f && distance <= cabrages[indexObjet] && vitesse >= VitesseArret)
            {
                LancerCabrage(cheval);
                return;
            }
            if (zone && Keyboard.current != null && Keyboard.current[toucheApaiser].wasPressedThisFrame && Time.time >= prochainApaisement)
            {
                prochainApaisement = Time.time + delaiApaiser;
                finApaise = Time.time + dureeApaise;
            }
            if (zone) RepereApaiser.Montrer(NomTouche(), Time.time >= prochainApaisement);
            bool apaise = Time.time < finApaise;
            if (zone && vitesse >= VitesseArret)
            {
                float proche = Mathf.InverseLerp(rayonTension, distanceContact, distance);
                float allure = vitesse > cheval.VitesseAllure(0) * MargeVitessePas ? facteurVite : 1f;
                Tension += Mathf.Lerp(monteeLoin, monteePres, proche) * (1f + tensionParPalier * palier) * allure * (apaise ? 0.5f : 1f) * dt;
            }
            else Tension -= descente * (apaise ? 2f : 1f) * dt;
            Tension = Mathf.Clamp01(Tension);

            // Il prévient, puis souffle quand ça retombe : ça s'entend aussi.
            if (Tension >= SeuilRale && !tendu)
            {
                tendu = true;
                cheval.Raler(false, EcartRale);
            }
            else if (Tension <= SeuilSoulagement && tendu)
            {
                tendu = false;
                cheval.Souffler();
            }
            Secouer(joueur, secousseMax * Mathf.Pow(Tension, 1.5f));
            if (Tension >= 1f) Ecart(cheval, objet);
        }

        // Le nom de la touche, gardé tant qu'elle ne change pas (ToString d'un enum alloue une chaîne à chaque appel).
        string NomTouche()
        {
            if (nomTouche == null || toucheDuNom != toucheApaiser)
            {
                toucheDuNom = toucheApaiser;
                nomTouche = toucheApaiser.ToString();
            }
            return nomTouche;
        }

        void LancerCabrage(Cheval cheval)
        {
            cabrages[indexObjet] = 0f;
            Retenu = true;
            chevalRetenu = cheval;
            Calme = calmeDepart;
            issue = Issue.EnCours;
            clipLance = false;
            cheval.Raler(true, 0f);
            Debug.Log($"Ranch : désensibilisation : il se cabre devant l'objet {indexObjet + 1}, calme {Calme:0.00}, séance {palier + 1}.", cheval);
        }

        // Il se cabre tant qu'il n'est pas calmé (un clip après l'autre). Une fois l'issue connue, le clip en cours va à son terme : un cheval cabré ne repart pas.
        void SuivreCabrage(Cheval cheval, Joueur joueur, ObjetEffrayant objet, float dt)
        {
            if (issue == Issue.EnCours)
            {
                if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame) Calme += gainParClic;
                Calme -= perteParSeconde * (1f + calmeParPalier * palier) * dt;
                if (Calme >= 1f) issue = Issue.Calme;
                else if (Calme <= 0f) issue = Issue.Rate;
                Calme = Mathf.Clamp01(Calme);
                RepereCalme.Montrer(Calme);
                Secouer(joueur, secousseCabrage);
                if (issue != Issue.EnCours)
                {
                    Debug.Log($"Ranch : désensibilisation : cabrage fini : {(issue == Issue.Calme ? "calmé" : "raté")}.", cheval);
                    Secouer(null, 0f);
                    if (issue == Issue.Calme) cheval.Souffler();
                }
            }

            if (!clipLance)
            {
                if (issue != Issue.EnCours)
                {
                    Liberer(cheval, objet);
                    return;
                }
                if (Mathf.Abs(cheval.Vitesse) > VitesseCabrage) return;
                clipLance = true;
                debutClip = Time.time;
                cheval.Cabrage = 1f;
                return;
            }
            float passe = Time.time - debutClip;
            if (passe >= TenueOrdreCabrage) cheval.Cabrage = 0f;
            if (passe < ClipMax && (passe < AttenteClipCabrage || cheval.SeCabreAuClip)) return;
            clipLance = false;
        }

        void Liberer(Cheval cheval, ObjetEffrayant objet)
        {
            Retenu = false;
            chevalRetenu = null;
            Tension = 0f;
            tendu = false;
            if (issue == Issue.Rate) Ecart(cheval, objet);
        }

        void Secouer(Joueur joueur, float force)
        {
            if (joueur) joueur.SecousseCamera = new Vector2(Mathf.Sin(Time.time * 29f), Mathf.Sin(Time.time * 23f + 1f)) * force;
            else if (secoue) secoue.SecousseCamera = Vector2.zero;
            secoue = joueur;
        }

        void Atteindre(Cheval cheval)
        {
            objets[indexObjet].Signaler(false);
            indexObjet++;
            Tension = 0f;
            tendu = false;
            cheval.Souffler();
            Secouer(null, 0f);
            Debug.Log($"Ranch : désensibilisation : objet {indexObjet}/{objets.Count} atteint, {erreurs} erreurs.", cheval);
            if (indexObjet >= objets.Count)
            {
                // Le dernier point passe au vert avant que l'objectif soit coché.
                EcrireObjectif();
                Objectifs.Cocher(ObjSeance);
                Finir(cheval, true);
                return;
            }
            objets[indexObjet].Signaler(true);
            EcrireObjectif();
        }

        void Ecart(Cheval cheval, ObjetEffrayant objet)
        {
            erreurs++;
            Tension = tensionApresEcart;
            tendu = false;
            Secouer(null, 0f);
            cheval.Peur.Effrayer(cheval, PeurCheval.Reaction.Ecart, objet.transform.position);
            Debug.Log($"Ranch : désensibilisation : écart, {erreurs} erreurs ({erreursPourPerdre} font perdre).", cheval);
            if (erreurs >= erreursPourPerdre)
            {
                Objectifs.Echouer(ObjSeance, $"{indexObjet} / {objets.Count}");
                Finir(cheval, false);
                return;
            }
            EcrireObjectif();
        }

        // L'objectif, avec un point par objet (vert fait, blanc en cours, gris à faire), puis un point rouge par erreur.
        void EcrireObjectif()
        {
            var texte = new System.Text.StringBuilder("Amener le cheval ").Append(objets[Mathf.Min(indexObjet, objets.Count - 1)].Cible);
            for (int i = 0; i < objets.Count; i++)
                texte.Append($" <color={(i < indexObjet ? "#5DF05D" : i == indexObjet ? "#FFFFFF" : "#FFFFFF55")}><size=180%><voffset=-0.12em>•</voffset></size></color>");
            for (int i = 0; i < erreurs; i++)
                texte.Append(" <color=#FF594D><size=180%><voffset=-0.12em>•</voffset></size></color>");
            Objectifs.Ajouter(ObjSeance, texte.ToString());
        }

        void Finir(Cheval cheval, bool reussie)
        {
            int faits = indexObjet, total = objets.Count;
            Nettoyer();
            cheval.Education.TerminerDesensibilisation(reussie, faits, total);
        }

        // La sauvegarde : objets déjà atteints, erreurs ; reprise juste après Commencer.
        public (int, int) Avancee => (indexObjet, erreurs);
        public void Reprendre(int atteints, int lesErreurs)
        {
            indexObjet = Mathf.Clamp(atteints, 0, Mathf.Max(0, objets.Count - 1));
            erreurs = Mathf.Clamp(lesErreurs, 0, erreursPourPerdre - 1);
        }

        // Abandon : rien n'est gagné, rien n'est perdu.
        public void Arreter()
        {
            if (!EnCours) return;
            Objectifs.Retirer(ObjLieu);
            Objectifs.Retirer(ObjSeance);
            Nettoyer();
        }

        // Les objets disparaissent avec la séance.
        void Nettoyer()
        {
            EnCours = false;
            if (chevalRetenu) chevalRetenu.Cabrage = 0f;
            chevalRetenu = null;
            Retenu = false;
            Secouer(null, 0f);
            foreach (var objet in objets)
                if (objet) Object.Destroy(objet.gameObject);
            objets.Clear();
        }
    }
}
