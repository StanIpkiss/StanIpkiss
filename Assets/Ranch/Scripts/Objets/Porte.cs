using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // Ce qu'un PNJ sait ouvrir en passant (2026-11-13, Benjamin : « quand il est face à quelque chose qui peut s'ouvrir, une porte ou
    // autre chose, qu'il l'ouvre »). Celui qui marche regarde devant lui (OuvrablesPnj.Devant) : fermé → il s'arrête, l'ouvre, attend, passe.
    public interface IOuvrablePnj
    {
        Vector3 Position { get; }
        bool Ouvert { get; }
        // Ouvre en s'écartant de celui qui ouvre (sa position).
        void OuvrirPar(Vector3 depuis);
        // Où poser la main pour l'ouvrir, vu de cette position (la poignée de son côté) ; suit l'objet quand il bouge.
        Vector3 PointDeMain(Vector3 depuis);
    }

    public static class OuvrablesPnj
    {
        public static readonly List<IOuvrablePnj> Tous = new List<IOuvrablePnj>();

        // Le premier objet FERMÉ devant ce point, dans cette direction, à moins de « distance » (m), à peu près à hauteur d'homme.
        public static IOuvrablePnj Devant(Vector3 position, Vector3 direction, float distance)
        {
            direction = Vector3.ProjectOnPlane(direction, Vector3.up);
            if (direction.sqrMagnitude < 0.0001f) return null;
            direction.Normalize();
            IOuvrablePnj meilleur = null;
            float plusPres = float.MaxValue;
            foreach (var o in Tous)
            {
                if (o == null || o.Ouvert) continue;
                var vers = o.Position - position;
                if (Mathf.Abs(vers.y) > 2f) continue;
                vers.y = 0f;
                float d = vers.magnitude;
                if (d > distance || d < 0.05f) continue;
                if (Vector3.Dot(vers / d, direction) < 0.6f) continue;   // devant lui (± 53°)
                if (d < plusPres) { plusPres = d; meilleur = o; }
            }
            return meilleur;
        }
    }

    // Une PORTE très simple (prefab Objets/Porte, « Ranch > Construire la porte (prefab) ») : un battant qui pivote sur ses gonds.
    //  - Le joueur : [E] l'ouvre (en s'écartant de lui) ou la ferme ; fermée, on ne passe pas (le collider du battant).
    //  - Un PNJ (IOuvrablePnj) : il l'ouvre en arrivant devant ; une porte ouverte par un PNJ se referme seule quand plus personne n'est à
    //    côté (`refermeApres` s après).
    public class Porte : MonoBehaviour, IInteractif, IOuvrablePnj
    {
        [Tooltip("Le battant (son origine = l'axe des gonds).")]
        [SerializeField] Transform battant;
        [Tooltip("Angle d'ouverture (degrés).")]
        [SerializeField] float angleOuvert = 95f;
        [Tooltip("Temps (s) pour s'ouvrir ou se fermer.")]
        [SerializeField] float duree = 0.7f;
        [Tooltip("Ouverte par un PNJ : elle se referme quand plus personne n'est à moins de cette distance (m)…")]
        [SerializeField] float distanceLibre = 2.2f;
        [Tooltip("… depuis ce temps (s).")]
        [SerializeField] float refermeApres = 1.5f;
        [Tooltip("La poignée dans le repère du battant (x : depuis les gonds, y : hauteur) ; un PNJ y pose la main, du côté où il est.")]
        [SerializeField] Vector3 poigneeLocale = new Vector3(1.04f, 1f, 0f);

        // La poignée de son côté, à 6 cm du battant (elle suit le battant quand il pivote).
        public Vector3 PointDeMain(Vector3 depuis)
        {
            if (!battant) return Position;
            float cote = Vector3.Dot(depuis - transform.position, transform.forward) >= 0f ? 1f : -1f;
            // le côté se décide à la fermeture : une fois la porte ouverte, la main reste du côté d'où elle a poussé
            if (angleVoulu != 0f) cote = angleVoulu > 0f ? 1f : -1f;
            return battant.TransformPoint(new Vector3(poigneeLocale.x, poigneeLocale.y, cote * 0.06f));
        }

        float angle, angleVoulu, libreDepuis;
        bool parPnj;
        bool poseFaite;     // la pose du battant a été posée au moins une fois
        Mains mainsCache;   // les mains du joueur, cherchées une seule fois (re-cherchées si détruites)

        public Vector3 Position => transform.position + Vector3.up * 1f;
        // ouverte, ou en train de s'ouvrir (un PNJ ne refait pas son geste pendant qu'elle bouge)
        public bool Ouvert => angleVoulu != 0f;

        void OnEnable() => OuvrablesPnj.Tous.Add(this);
        void OnDisable() => OuvrablesPnj.Tous.Remove(this);

        // Le battant s'ouvre du côté opposé à celui qui ouvre (on pousse la porte).
        void Ouvrir(Vector3 depuis, bool pnj)
        {
            float cote = Vector3.Dot(depuis - transform.position, transform.forward);
            angleVoulu = cote >= 0f ? angleOuvert : -angleOuvert;
            parPnj = pnj;
            libreDepuis = Time.time;
        }

        public void OuvrirPar(Vector3 depuis) => Ouvrir(depuis, true);

        public void Fermer()
        {
            angleVoulu = 0f;
            parPnj = false;
        }

        public string Decrire(Mains mains, out bool peutAgir)
        {
            peutAgir = true;
            return angleVoulu == 0f ? "Ouvrir" : "Fermer";   // (pas affiché : aucun texte d'aide)
        }

        public void Interagir(Mains mains)
        {
            if (angleVoulu == 0f) Ouvrir(mains.Joueur ? mains.Joueur.transform.position : mains.transform.position, false);
            else Fermer();
        }

        void Update()
        {
            // immobile (angle atteint) : la pose est déjà posée, on ne la réécrit pas ; la toute première image la pose quand même
            if (battant && (!poseFaite || angle != angleVoulu))
            {
                angle = Mathf.MoveTowards(angle, angleVoulu, angleOuvert / Mathf.Max(0.05f, duree) * Time.deltaTime);
                battant.localRotation = Quaternion.Euler(0f, angle, 0f);
                poseFaite = true;
            }
            // ouverte par un PNJ : se referme quand plus personne n'est à côté
            if (!parPnj || angleVoulu == 0f) return;
            if (QuelquUnPres()) libreDepuis = Time.time;
            else if (Time.time - libreDepuis > refermeApres) Fermer();
        }

        bool QuelquUnPres()
        {
            float d2 = distanceLibre * distanceLibre;
            if (!mainsCache) mainsCache = FindAnyObjectByType<Mains>();
            var joueur = mainsCache;
            if (joueur)
            {
                var p = joueur.Joueur ? joueur.Joueur.transform.position : joueur.transform.position;
                if (Vector3.ProjectOnPlane(p - transform.position, Vector3.up).sqrMagnitude < d2) return true;
            }
            foreach (var regard in RegardConversation.Tous)
                if (regard && Vector3.ProjectOnPlane(regard.transform.position - transform.position, Vector3.up).sqrMagnitude < d2) return true;
            return false;
        }
    }
}
