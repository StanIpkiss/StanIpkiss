using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // Les matériaux des formes provisoires faites par code (objets des séances d'éducation, ballons, faux taureau, traits de la carrière, corde de selle) : un seul par couleur
    // (ou un seul pour tous les traits) au lieu d'un nouveau à chaque forme, jamais détruit. Aucun de ces matériaux n'est modifié après coup : une forme qui voudrait changer de
    // couleur prend le matériau de cette couleur (`Lit`), elle ne touche pas à celui-ci. Un matériau détruit à la sortie du Play est refait au premier besoin.
    // Depuis le 2026-11-08, les objets des séances ont leurs prefabs (matériaux en assets, Genere/Materiaux/SeancesCheval) : `Lit` ne sert plus qu'à leur forme de secours (prefab
    // absent) ; les traits restent ici.
    public static class MateriauxPartages
    {
        static readonly Dictionary<Color, Material> lits = new Dictionary<Color, Material>();
        static Shader shaderLit, shaderTrait;
        static Material trait;

        // Un matériau éclairé de cette couleur (Universal Render Pipeline/Lit, sinon Sprites/Default), comme avant.
        public static Material Lit(Color couleur)
        {
            if (lits.TryGetValue(couleur, out var materiau) && materiau) return materiau;
            if (!shaderLit) shaderLit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Sprites/Default");
            materiau = new Material(shaderLit);
            materiau.color = couleur;
            if (materiau.HasProperty("_BaseColor")) materiau.SetColor("_BaseColor", couleur);
            lits[couleur] = materiau;
            return materiau;
        }

        // Le matériau des traits (LineRenderer) : blanc, la couleur vient du LineRenderer (startColor, endColor).
        public static Material Trait()
        {
            if (trait) return trait;
            if (!shaderTrait) shaderTrait = Shader.Find("Sprites/Default");
            trait = new Material(shaderTrait);
            return trait;
        }
    }
}
