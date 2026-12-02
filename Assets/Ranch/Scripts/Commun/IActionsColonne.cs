using System;
using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // Une action proposée en plus de l'habituelle, dans la COLONNE des actions à côté de [E] (ChoixActions ; 2026-11-14, elle a remplacé la
    // roue d'actions) : son nom, son image, et si le joueur peut la faire (sinon elle est grisée, avec la raison).
    public class ActionColonne
    {
        public string nom;
        public Sprite icone;
        public bool possible = true;
        public string raison;
        public Action agir;
    }

    // Une jauge (0-100) montrée par un anneau qui se remplit autour de son image : les jauges du cheval monté (JaugesMonture).
    // Rouge au plus bas (≤ 20), orange sous le seuil. Le nom ne s'affiche pas (l'image suffit) : il nomme les objets d'interface.
    public class Jauge
    {
        public string nom;
        public Sprite icone;
        public Func<float> valeur;
        public float seuil;
        // Faux : une jauge d'effort (l'endurance), pas de soin : elle ne compte pas dans l'état de la bête (le prix d'un cheval vendu ;
        // audit 2026-12-02 : on la reconnaissait à son nom).
        public bool etat = true;
    }

    // Ce qu'on vise et qui propose plusieurs actions : [E] ouvre leur colonne (l'habituelle d'abord, puis celles-ci), la molette choisit, [E]
    // fait l'action ; une seule action : [E] la fait tout de suite. Voir Interaction.GererColonne et ChoixActions.
    public interface IActionsColonne
    {
        List<ActionColonne> ActionsColonne(Mains mains);

        // Vrai : la colonne s'ouvre même pour une seule action ([E] la montre, [E] la fait) au lieu de la faire tout de suite
        // (Benjamin, 2026-11-15 : la portière passager s'ouvrait « direct, aucun message d'interaction »).
        bool ColonneMemeSeule => false;
    }
}
