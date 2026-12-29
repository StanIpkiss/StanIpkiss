using System.Collections;
using UnityEngine;

namespace Ranch
{
    // LE JOUEUR L'EMMÈNE À SON TERRAIN (2026-11-27, Benjamin : « on peut proposer à l'employé de l'emmener au terrain ; une fois au
    // terrain, le PNJ descend de la voiture et va à son poste » ; « quand le joueur est proche de son terrain et arrêté, le PNJ descend » ;
    // toute voiture qui a une place passager ; Docs/Employes.md). Dans le dialogue, après « Sur quel terrain je travaille ? » : « Monte, je
    // t'emmène. » (gris sans voiture tout près) → il marche jusqu'à la portière passager, monte, s'assoit ; le véhicule arrêté près de son
    // terrain, il descend et reprend sa journée (son poste devant la maison du terrain, ou son travail).
    public partial class Employe
    {
        [Header("Emmené en voiture")]
        [Tooltip("Une voiture à moins de cette distance (m) du joueur permet de lui proposer de l'emmener.")]
        [SerializeField, Min(1f)] float distanceVoiturePourEmmener = 30f;
        [Tooltip("Il descend quand la voiture est arrêtée à moins de cette distance (m) du bord de son terrain (ou dessus).")]
        [SerializeField, Min(0f)] float distanceTerrainPourDescendre = 25f;
        [Tooltip("La voiture est « arrêtée » quand elle roule moins vite que ça (m/s) depuis cette durée (s).")]
        [SerializeField, Min(0f)] float vitesseArretee = 0.6f;
        [SerializeField, Min(0f)] float dureeArret = 1f;
        [Tooltip("Il renonce à monter (et y va à pied) s'il n'a pas rejoint la voiture au bout de ce temps (s).")]
        [SerializeField, Min(5f)] float patienceMonter = 60f;

        // Le véhicule où on lui a proposé de monter (null : il va à pied) ; sa place une fois monté.
        Vehicule voitureVoulue;
        PassagerVehicule passager;
        public bool EnVoiture => passager != null && passager.Assis;

        // La voiture qui peut l'emmener : celle du joueur, ou la plus proche de lui, à moins de distanceVoiturePourEmmener, avec une place
        // passager, que personne d'autre ne conduit (null : aucune).
        public Vehicule VoiturePourEmmener()
        {
            var mains = FindAnyObjectByType<Mains>();
            if (!mains) return null;
            if (mains.Vehicule && PassagerVehicule.APlacePassager(mains.Vehicule)) return mains.Vehicule;
            Vehicule choisie = null;
            float plusPres = distanceVoiturePourEmmener;
            var joueur = mains.Joueur ? mains.Joueur.transform.position : mains.transform.position;
            foreach (var v in FindObjectsByType<Vehicule>(FindObjectsSortMode.None))
            {
                if (!v || !v.isActiveAndEnabled || !PassagerVehicule.APlacePassager(v)) continue;
                var pilote = v.GetComponent<PiloteVehicule>();
                if (pilote && pilote.enabled) continue;   // une voiture d'un PNJ (les Hill, la circulation)
                if (v.EstConduite && mains.Vehicule != v) continue;
                float d = Vector3.Distance(v.transform.position, joueur);
                if (d < plusPres) { plusPres = d; choisie = v; }
            }
            return choisie;
        }

        public bool PeutEtreEmmene => Recrute && terrain && passager == null && !voitureVoulue && VoiturePourEmmener();

        // Le dialogue : « Monte, je t'emmène. »
        public void SeFaireEmmener()
        {
            if (!PeutEtreEmmene) return;
            voitureVoulue = VoiturePourEmmener();
            Noter($"accepte d'être emmené dans {voitureVoulue.Nom} (à {voitureVoulue.transform.position:F1}) sur « {terrain.Nom} »");
        }

        // Ce qu'il fait tant qu'on l'emmène (appelé par Vivre) : rejoindre la portière, monter, attendre l'arrêt près de son terrain, descendre.
        IEnumerator Voyager()
        {
            var v = voitureVoulue;
            Noter($"va monter dans {(v ? v.Nom : "?")} (à {(v ? DistanceSol(transform.position, PassagerVehicule.Dehors(v)) : 0f):0.0} m de la portière passager)");
            // 1. jusqu'à la portière passager (la voiture peut bouger : il la suit). Arrivé : à moins de 1,6 m À PLAT (2026-11-27 : « il bug sur
            // place » : l'arrivée comptait la hauteur, et le chemin s'arrête jusqu'à 1,2 m avant un point collé à la voiture ; il relançait sa
            // marche à chaque image). Il ne s'approche plus (bloqué contre la voiture) : à moins de 4 m, il monte quand même.
            float limite = Time.time + patienceMonter;
            float meilleure = float.MaxValue;
            int sansProgres = 0;
            bool pret = false;
            while (v && voitureVoulue && Time.time < limite)
            {
                var porte = PassagerVehicule.Dehors(v);
                float d = DistanceSol(transform.position, porte);
                if (d < 1.6f) { pret = true; break; }
                if (d > meilleure - 0.2f)
                {
                    sansProgres++;
                    if (d < 4f || sansProgres >= 4) { pret = d < 4f; Noter($"ne s'approche plus ({d:0.0} m de la portière, {sansProgres} essais)"); break; }
                }
                else sansProgres = 0;
                meilleure = Mathf.Min(meilleure, d);
                Activite = $"va monter dans {v.Nom}";
                Vector3 depart = v.transform.position;
                yield return Rejoindre(porte, null, () => !v || !voitureVoulue || (v.transform.position - depart).sqrMagnitude > 4f);
                yield return new WaitForSeconds(0.2f);
            }
            if (!v || !pret)
            {
                Noter($"n'a pas pu monter ({(!v ? "plus de voiture" : Time.time >= limite ? "trop long" : "bloqué")}) : il y va à pied");
                voitureVoulue = null;
                yield break;
            }
            // 2. il monte
            passager = new PassagerVehicule(v, transform);
            Regarder(v.transform.position);
            yield return passager.Monter();
            if (!passager.Assis)
            {
                passager = null;
                voitureVoulue = null;
                yield break;
            }
            Noter($"assis dans {v.Nom}");
            // 3. assis jusqu'à l'arrêt près de son terrain
            Vector3 avant = v.transform.position;
            float arreteDepuis = -1f;
            while (v && passager != null && passager.Assis)
            {
                Activite = $"en voiture vers « {(terrain ? terrain.Nom : "?")} »";
                yield return null;
                if (!v) break;
                float vitesse = Time.deltaTime > 0f ? Vector3.Distance(v.transform.position, avant) / Time.deltaTime : 0f;
                avant = v.transform.position;
                if (vitesse > vitesseArretee) { arreteDepuis = -1f; continue; }
                if (arreteDepuis < 0f) arreteDepuis = Time.time;
                if (Time.time - arreteDepuis >= dureeArret && PresDeSonTerrain(v.transform.position)) break;
            }
            // 4. il descend, puis sa journée reprend (son poste, son travail)
            if (passager == null) yield break;   // renvoyé en route (il est déjà descendu)
            if (passager.Assis)
            {
                if (v) yield return passager.Descendre();
                else passager.Lever();
            }
            var poste = Poste;
            var attente = PointAttente;
            Noter($"descendu de voiture, près de « {(terrain ? terrain.Nom : "?")} » (terrain au centre {(terrain ? terrain.transform.position.ToString("F0") : "?")}) ; " +
                  $"son PC : {(poste ? $"{poste.name} dans {MaisonDe(poste).name} {MaisonDe(poste).position:F0}" : "aucun")} ; il va à {attente:F0}, " +
                  $"à {DistanceSol(transform.position, attente):0} m ; {(Empechement ?? "il peut travailler")}");
            passager = null;
            voitureVoulue = null;
        }

        static float DistanceSol(Vector3 a, Vector3 b) { a.y = b.y = 0f; return Vector3.Distance(a, b); }

        // Ce qui arrive pendant le trajet : console, événement (journal de l'essai du recrutement) et Logs/Tests/emmener.txt (éditeur).
        void Noter(string quoi)
        {
            Evenement?.Invoke(this, quoi);
            Debug.Log($"Ranch : emmené en voiture : {nom} {quoi}", this);
#if UNITY_EDITOR
            try
            {
                System.IO.Directory.CreateDirectory("Logs/Tests");
                System.IO.File.AppendAllText("Logs/Tests/emmener.txt", $"{System.DateTime.Now:HH:mm:ss} {nom} {quoi} · lui {transform.position:F1}\n");
            }
            catch (System.Exception) { }
#endif
        }

        // Sur son terrain, ou à moins de distanceTerrainPourDescendre de son bord (sans terrain : n'importe où).
        bool PresDeSonTerrain(Vector3 position)
        {
            if (!terrain) return true;
            var local = terrain.transform.InverseTransformPoint(position);
            float dx = Mathf.Max(0f, Mathf.Abs(local.x) - terrain.Taille.x / 2f);
            float dz = Mathf.Max(0f, Mathf.Abs(local.z) - terrain.Taille.y / 2f);
            return dx * dx + dz * dz <= distanceTerrainPourDescendre * distanceTerrainPourDescendre;
        }

        // Sauvegarde : assis en voiture, il est sauvé debout à côté de sa portière (il ira à pied au chargement).
        Vector3 PositionASauver => passager != null && passager.Assis && passager.vehicule ? PassagerVehicule.Dehors(passager.vehicule) : transform.position;
    }
}
