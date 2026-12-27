"""Print four plates of the actual handling meshes for the notebook in background Blender."""
import math
from pathlib import Path
import sys
import bpy
from mathutils import Matrix, Vector

if not bpy.app.background:
    raise RuntimeError("Run as a Blender background job")

tools = Path(__file__).resolve().parent
sys.path.insert(0, str(tools))
import ProvisionModels as supplies
from Forge import palette, groups

supplies.cup(True)
supplies.cup(False)
supplies.wraps()
supplies.rattle()
supplies.spoon()

scene = bpy.context.scene
scene.render.engine = "CYCLES"
scene.cycles.device = "CPU"
scene.cycles.samples = 18
scene.cycles.use_denoising = False
scene.cycles.max_bounces = 0
scene.render.film_transparent = True
scene.render.resolution_x = 1024
scene.render.resolution_y = 256
scene.render.resolution_percentage = 100
scene.render.image_settings.file_format = "PNG"
scene.render.image_settings.color_mode = "RGBA"
scene.view_settings.view_transform = "Standard"
scene.render.filepath = str(tools.parent / "Assets/Content/Resources/Frames/Kitchen.png")
cam = bpy.data.cameras.new("Flat plate")
cam.type = "ORTHO"
cam.ortho_scale = 4
camera = bpy.data.objects.new(cam.name, cam)
scene.collection.objects.link(camera)
camera.location = (0,0,10)
scene.camera = camera

def rotate(axis, degrees):
    return Matrix.Rotation(math.radians(degrees), 4, axis)


def ink(hex_color):
    return [pow(value / 255, 2.2) for value in bytes.fromhex(hex_color)] + [1]


colors = {}
def tint(paint):
    if paint in colors:
        return colors[paint]
    m = bpy.data.materials.new(paint)
    if bpy.app.version < (5,0,0):
        m.use_nodes = True
    nodes = m.node_tree.nodes
    wire = m.node_tree.links.new
    nodes.clear()
    light = nodes.new("ShaderNodeVectorMath")
    light.operation = "DOT_PRODUCT"
    light.inputs[1].default_value = Vector((-.46,.69,.56)).normalized()
    geom = nodes.new("ShaderNodeNewGeometry")
    wire(geom.outputs["Normal"], light.inputs[0])
    band = nodes.new("ShaderNodeValToRGB")
    band.color_ramp.interpolation = "CONSTANT"
    rgb = ink(palette[paint][0])
    band.color_ramp.elements.remove(band.color_ramp.elements[1])
    band.color_ramp.elements[0].color = [c*.53 for c in rgb[:3]]+[1]
    for step, size in [(.15,.80), (.46,1.04), (.82,1.22)]:
        element = band.color_ramp.elements.new(step)
        element.color = [min(1,c*size) for c in rgb[:3]]+[1]
    wire(light.outputs["Value"], band.inputs[0])
    surface = nodes.new("ShaderNodeEmission")
    wire(band.outputs[0], surface.inputs[0])
    wire(surface.outputs[0], nodes.new("ShaderNodeOutputMaterial").inputs[0])
    colors[paint] = m
    return m


bpy.context.view_layer.update()
for obj in scene.objects:
    if obj != camera:
        obj.hide_render = True


def model(group, placement):
    for obj, paint in groups[group]:
        obj.hide_render = False
        obj.data.materials.clear()
        obj.data.materials.append(tint(paint))
        obj.matrix_world = placement @ obj.matrix_world


def stamp(name, x, scale, tilt, turn, roll, y=0):
    place = Matrix.Translation((x, y, 0)) @ Matrix.Scale(scale, 4)
    place = place @ rotate('Z',roll) @ rotate('X',tilt) @ rotate('Z',turn)
    model(name, place)
    return place


soup = stamp("BrothCup", -1.46, 5.2, -48, -11, -7, -.04)
ladle = Matrix.Translation((.032,.004,.081)) @ rotate('Y',28) @ rotate('X',-90) @ Matrix.Scale(.62,4)
model("DiningSpoon", soup @ ladle)
stamp("SweetCup", -.55, 5.62, -61, 158, 10)
stamp("DressingRoll", .50, 7.64, -68, -36, 36)
stamp("Rattle", 1.49, 5.98, -65, 16, -18)
scene.render.use_freestyle = True
outline = bpy.context.view_layer.freestyle_settings
outline.crease_angle = math.radians(104)
line = outline.linesets[0] if outline.linesets else outline.linesets.new("Ink")
line.select_crease = False
line.select_border = True
line.select_silhouette = True
line.select_material_boundary = False
line.select_external_contour = True
if not line.linestyle:
    line.linestyle = bpy.data.linestyles.new('Ballpoint')
line.linestyle.thickness = 2.8
line.linestyle.color = (.034,.021,.022)
line.linestyle.caps = "ROUND"
bpy.ops.render.render(write_still=True)
