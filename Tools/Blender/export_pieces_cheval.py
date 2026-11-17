# -*- coding: utf-8 -*-
r"""
EXPORT DES PIÈCES DU CHEVAL VERS UNITY  (Blender 5.x)  -  projet DontTouchMyRanch   (2026-10-26)
==============================================================================================
Les variantes de personnalisation (CLAUDE.md « Le cheval dans Blender : plusieurs variantes ») : chaque pièce (corps, crinière, queue…) est un
objet maillage du .blend, nommé `Piece_<Type>_<Nom>` (ex. `Piece_Criniere_Tressee`, `Piece_Queue_Longue`), pondéré sur l'armature
`Cheval_RigPack`. Ce script exporte CHAQUE pièce dans son propre FBX (le maillage et le squelette, sans animation : les 13 clips restent
dans Cheval.fbx), dans `Horses/exports/pieces/` puis dans `Assets/Ranch/Modeles/Cheval/Pieces/<Type>_<Nom>.fbx` (sans .meta : les réglages
d'import de Unity survivent à un nouvel export).

Dans Unity, `ImportPiecesCheval` (Assets/Ranch/Editor/Outils) règle l'import tout seul (matériaux ChevalPelage / ChevalCrins, normales
des facettes, pas d'animation) et vérifie que la pièce n'utilise que des os du squelette du cheval et qu'elle a ses couleurs de sommets.

USAGE (sans toucher à la scène ouverte : le script travaille sur une COPIE et n'enregistre jamais le .blend) :
    1. dans la scène vivante : bpy.ops.wm.save_as_mainfile(filepath=r"...\QuarterHorse1_pretexport.blend", copy=True)
    2. "C:\Program Files\Blender Foundation\Blender 5.1\blender.exe" -b QuarterHorse1_pretexport.blend --python export_pieces_cheval.py
       (ajouter `-- Piece_Criniere_Tressee Piece_Queue_Longue` pour n'exporter que celles-là)
"""
import shutil
import sys
from pathlib import Path

import bpy

DOSSIER = Path(r"D:\Blender\Projects\MyRanch\Animals\Horses")
SORTIE = DOSSIER / "exports" / "pieces"
UNITY = Path(r"C:\Users\benja\DontTouchMyRanch\Assets\Ranch\Modeles\Cheval\Pieces")
NOM_RIG = "Cheval_RigPack"
PREFIXE = "Piece_"

demandees = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
SORTIE.mkdir(parents=True, exist_ok=True)
rig = bpy.data.objects[NOM_RIG]

# Pose de repos : sans action, sans contraintes (regard), os à zéro. Sinon le maillage serait exporté déformé par la pose du moment.
if rig.animation_data:
    rig.animation_data.action = None
    for d in list(rig.animation_data.drivers):
        rig.animation_data.drivers.remove(d)
for pb in rig.pose.bones:
    for c in list(pb.constraints):
        pb.constraints.remove(c)
    pb.location = (0, 0, 0)
    pb.rotation_quaternion = (1, 0, 0, 0)
    pb.rotation_euler = (0, 0, 0)
    pb.scale = (1, 1, 1)

pieces = [o for o in bpy.data.objects if o.type == 'MESH' and o.name.startswith(PREFIXE) and (not demandees or o.name in demandees)]
# une pièce demandée qui n'est pas exportée (absente du .blend, mal nommée, ou pas un maillage) : on le dit au lieu de l'ignorer
trouvees = {o.name for o in pieces}
for nom in demandees:
    if nom not in trouvees:
        o = bpy.data.objects.get(nom)
        raison = "absente du .blend" if o is None else ("pas un maillage" if o.type != 'MESH' else "son nom ne commence pas par « " + PREFIXE + " »")
        print(f"PIECES>> ATTENTION : « {nom} » demandée mais pas exportée ({raison})")
if not pieces:
    print("PIECES>> aucune pièce : nommer les objets « Piece_<Type>_<Nom> » (ex. Piece_Criniere_Tressee)")

if bpy.context.mode != 'OBJECT':
    bpy.ops.object.mode_set(mode='OBJECT')

bilan = []
for piece in pieces:
    nom = piece.name[len(PREFIXE):]
    problemes = []
    if not any(m.type == 'ARMATURE' and m.object == rig for m in piece.modifiers):
        problemes.append("pas de modificateur Armature sur " + NOM_RIG)
    me = piece.data
    if "Col" in me.color_attributes:
        me.color_attributes.active_color = me.color_attributes["Col"]
        me.color_attributes.render_color_index = me.color_attributes.find("Col")
    else:
        problemes.append("pas de couleurs de sommets « Col »")
    groupes_sans_os = [g.name for g in piece.vertex_groups if g.name not in rig.data.bones]
    if groupes_sans_os:
        problemes.append("groupes de sommets sans os : " + ", ".join(groupes_sans_os[:6]))

    for o in bpy.context.view_layer.objects:
        o.select_set(False)
    for o in (rig, piece):
        o.hide_set(False)
        o.hide_viewport = False
        o.select_set(True)
    bpy.context.view_layer.objects.active = rig
    fbx = SORTIE / (nom + ".fbx")
    bpy.ops.export_scene.fbx(
        filepath=str(fbx),
        use_selection=True,
        object_types={"MESH", "ARMATURE"},
        apply_unit_scale=True,
        apply_scale_options="FBX_SCALE_ALL",
        axis_forward="-Z",
        axis_up="Y",
        bake_space_transform=False,
        mesh_smooth_type="FACE",
        colors_type="LINEAR",
        prioritize_active_color=True,
        use_mesh_modifiers=True,
        add_leaf_bones=False,
        use_armature_deform_only=False,
        armature_nodetype="NULL",
        primary_bone_axis="Y", secondary_bone_axis="X",
        bake_anim=False,
        path_mode="STRIP",
        embed_textures=False,
    )
    if UNITY.parent.exists():
        UNITY.mkdir(exist_ok=True)
        shutil.copyfile(fbx, UNITY / fbx.name)
    tris = sum(len(p.vertices) - 2 for p in me.polygons)
    bilan.append((nom, tris, problemes))

for nom, tris, problemes in bilan:
    print(f"PIECES>> {nom} : {tris} triangles" + ("" if not problemes else "  ATTENTION : " + " ; ".join(problemes)))
print("PIECES>> copiées dans", UNITY if UNITY.parent.exists() else "(dossier Unity introuvable)")
