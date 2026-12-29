using System;
using System.Collections;
using UnityEngine;

namespace Ranch
{
    // UN HOMME DU VOISIN (essai « Le ranch qui grandit », 2026-12-29 ; EquipeVoisin). Le même corps et les mêmes gestes qu'un salarié (il abat, il marche, il passe le portail),
    // mais il n'est pas à John : il ne se recrute pas, ne se paie pas, ne mange pas au ranch. Sa journée : un tronc à tirer d'abord, sinon un arbre ; le morceau fini, une
    // botte à rapporter ; la nuit, ou sans rien à faire, chez lui.
    public partial class Employe
    {
        EquipeVoisin equipe;
        bool tire;   // il tire un tronc ou une botte : la hache n'est pas dans sa main

        public bool DuVoisin => equipe;
        public void EntrerChezLeVoisin(EquipeVoisin e) => equipe = e;

        IEnumerator VivreChezLeVoisin()
        {
            bool Appele() => EnService && equipe.Occupee;
            if (!Appele())
            {
                LacherLeTravail();
                Activite = EnService ? "chez lui" : "chez lui, pour la nuit";
                var place = equipe.PlaceChezEux(this);
                place.y = transform.position.y;
                if ((place - transform.position).sqrMagnitude > 0.25f)
                {
                    yield return Rejoindre(place, null, Appele);
                    if (!Appele()) Regarder(transform.position + equipe.FaceChezEux);
                }
                yield return attenteEmpeche;
                yield break;
            }
            if (!equipe.Morceau) { LacherLeTravail(); yield return RapporterUneBotte(); yield break; }

            var tronc = equipe.UnTronc(this);
            if (tronc) { yield return TirerLeTronc(tronc); yield break; }
            if (equipe.Morceau && !equipe.Morceau.Ouvert)
            {
                travail = equipe.Morceau;
                yield return Travailler();
                yield break;
            }
            // (les autres finissent)
            LacherLeTravail();
            Activite = "attend les autres";
            yield return Attendre(1f, () => false);
        }

        void LacherLeTravail()
        {
            if (travail) travail.Quitter(this);
            travail = null;
        }

        IEnumerator TirerLeTronc(TroncRanch tronc)
        {
            tronc.Reserve = this;
            tire = true;
            Activite = "va chercher un tronc";
            // le bout le plus près du tas, un pas devant
            var tas = ForetRanch.Actuelle.Tas;
            Vector3 axe = tronc.transform.forward;
            if (Vector3.Dot(axe, tas.transform.position - tronc.transform.position) < 0f) axe = -axe;
            yield return Rejoindre(tronc.transform.position + axe * (tronc.Longueur * 0.5f + 0.7f), null, () => !tronc || !tronc.PeutEtreAttrapee);
            if (tronc && tronc.AttraperParUnHomme(transform))
            {
                Activite = "tire un tronc jusqu'au tas";
                yield return Rejoindre(tas.DevantPour(transform.position), null, () => !tronc || !tronc.Tenu);
                if (tronc && tronc.Tenu) tas.Recevoir(tronc);
                yield return Attendre(0.5f, () => false);
            }
            else if (tronc && tronc.Reserve == this) tronc.Reserve = null;
            tire = false;
        }

        IEnumerator RapporterUneBotte()
        {
            tire = true;
            Activite = "va prendre une botte de foin";
            int rang = equipe.Rang(this);
            yield return Rejoindre(equipe.TasDuRanch.Devant(rang), null, () => equipe.TasDuRanch.Promises == 0);
            var botte = equipe.TasDuRanch.Emporter(transform);
            if (botte)
            {
                Activite = "rapporte une botte chez le voisin";
                yield return Rejoindre(equipe.TasDuVoisin.Devant(rang), null, () => !botte);
                equipe.TasDuVoisin.Apporter(botte);
            }
            tire = false;
        }
    }
}
