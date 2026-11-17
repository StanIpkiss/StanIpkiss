using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // Les matériaux des formes provisoires faites par code (objets des séances d'éducation, ballons, faux taureau, traits de la carrière, corde de selle, mousquetons et
    // cernes des mini-jeux à mousqueton) : un seul par couleur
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

        // Un métal éclairé (Universal Render Pipeline/Lit) de cette couleur, de ce reflet (_Metallic) et de ce lisse (_Smoothness) : les mousquetons des mini-jeux
        // (MiniJeuMousqueton). Null si le shader manque (la forme garde alors son matériau par défaut, comme avant).
        static readonly Dictionary<(Color, float, float), Material> metaux = new Dictionary<(Color, float, float), Material>();

        public static Material LitMetal(Color couleur, float metal, float lisse)
        {
            var cle = (couleur, metal, lisse);
            if (metaux.TryGetValue(cle, out var materiau) && materiau) return materiau;
            var lit = Shader.Find("Universal Render Pipeline/Lit");
            if (!lit) return null;
            materiau = new Material(lit) { color = couleur };
            materiau.SetFloat("_Metallic", metal);
            materiau.SetFloat("_Smoothness", lisse);
            metaux[cle] = materiau;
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
