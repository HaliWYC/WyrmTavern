"""Draw the tavern's HUD fittings, trade stationery and menu stamps on their native grids."""
from pathlib import Path
from PIL import Image, ImageDraw

UI = Path(__file__).resolve().parents[2] / "Assets" / "Art" / "UI"
TRANSPARENT = (0, 0, 0, 0)


def canvas(width, height):
    return Image.new("RGBA", (width, height), TRANSPARENT)


def bevel(draw, box, corner, color):
    x, y, r, b = box
    draw.polygon([(x + corner, y), (r - corner, y), (r, y + corner), (r, b - corner),
                  (r - corner, b), (x + corner, b), (x, b - corner), (x, y + corner)], fill=color)


def grain(draw, paths, color):
    for path in paths:
        draw.line(path, fill=color)


def dark_wood_band():
    im = canvas(256, 48)
    d = ImageDraw.Draw(im)
    d.rectangle((0, 0, 255, 47), fill="#231b17")
    for y, color in [(0, "#855b3b"), (1, "#543823"), (2, "#34251a"), (44, "#1d1613"),
                     (45, "#3a291f"), (46, "#795439"), (47, "#38281e")]:
        d.line((0, y, 255, y), fill=color)
    # Broken long-grain runs leave the date, time and coin text legible against the wood.
    grain(d, [[(0, 10), (28, 10), (31, 9), (49, 9)], [(61, 9), (82, 9), (85, 8), (143, 8)],
              [(171, 8), (185, 8), (190, 10), (203, 10)], [(0, 23), (23, 23), (29, 25), (74, 25)],
              [(91, 25), (114, 25)], [(112, 19), (129, 19), (134, 17), (159, 17), (164, 18), (201, 18)],
              [(220, 23), (255, 23)], [(0, 38), (65, 38)], [(77, 38), (107, 38), (111, 36), (158, 36)],
              [(192, 38), (255, 38)], [(219, 10), (255, 10)]], "#2a201a")
    grain(d, [[(38, 11), (75, 11)], [(113, 33), (144, 33), (149, 32), (180, 32)],
              [(159, 20), (193, 20)], [(18, 28), (54, 28)]], "#1d1714")
    return im


def hud_plate(green):
    # Slots 16–23 are the lacquered wood; both plates share the same engraved copper fittings.
    plate = Image.open(Path(__file__).parent / "status-bar" / "plate-indexed.png")
    if green:
        palette = plate.getpalette()
        stain = ["19201d", "1c2821", "212c24", "243027", "29342c", "2c3930", "323e33", "394338"]
        palette[16 * 3:24 * 3] = [channel for color in stain for channel in bytes.fromhex(color)]
        plate.putpalette(palette)
    return plate.convert("RGBA")


def button(state):
    im = canvas(88, 27)
    d = ImageDraw.Draw(im)
    palette = {
        "normal": ("#67402a", "#52321f", "#5c3924", "#452a1d", "#a36e43"),
        "hover": ("#805131", "#694329", "#764c2f", "#583623", "#bd8756"),
        "pressed": ("#4e3022", "#3f281c", "#492e20", "#352218", "#825336")
    }
    rim, face, wood_light, wood_dark, glint = palette[state]
    bevel(d, (0, 0, 87, 26), 4, "#291b16")
    bevel(d, (1, 1, 86, 24), 3, rim)
    bevel(d, (3, 3, 84, 22), 2, wood_dark)
    bevel(d, (4, 4, 83, 21), 2, face)
    grain(d, [[(5, 1), (82, 1)], [(1, 4), (4, 1)]], glint)
    grain(d, [[(7, 6), (35, 6)], [(39, 6), (51, 6), (55, 7), (77, 7)],
              [(16, 15), (32, 15), (36, 14), (48, 14)], [(56, 16), (72, 16)]], wood_light)
    grain(d, [[(15, 10), (29, 10)], [(39, 18), (64, 18), (68, 17), (77, 17)]], wood_dark)
    for x in (9, 78):
        y = 13 if state != "pressed" else 14
        bevel(d, (x - 2, y - 2, x + 2, y + 2), 1, "#322018")
        d.rectangle((x - 1, y - 1, x + 1, y), fill=rim)
        d.line((x - 1, y - 1, x, y - 1), fill=glint)
    return im


def scroll():
    im = canvas(114, 146)
    d = ImageDraw.Draw(im)
    left = [(9, 14), (10, 24), (9, 36), (9, 58), (8, 65), (8, 73),
            (9, 78), (9, 92), (8, 99), (8, 106), (9, 114), (9, 132)]
    right = [(105, 132), (105, 119), (106, 116), (106, 97), (105, 91), (105, 75),
             (106, 70), (106, 60), (105, 55), (105, 41), (104, 35), (104, 16)]
    d.polygon(left + right, fill="#ead2a3")
    d.line([(x - 1, y) for x, y in left], fill="#61432e")
    d.line(left, fill="#ad8355")
    d.line([(x + 1, y) for x, y in left], fill="#caa776")
    d.line(right, fill="#a17b50")
    d.line([(x + 1, y) for x, y in right], fill="#6d503b")
    d.line([(x + 2, y) for x, y in right], fill=(66, 43, 32, 153))
    # The wide field stays light enough to read over. Creases only collect near the outer edges.
    d.polygon([(11,19),(37,19),(32,20),(19,20),(15,22),(11,22)], fill="#e1c696")
    d.polygon([(85,124),(94,123),(103,120),(103,127),(72,127)], fill="#e2c798")
    grain(d, [[(12,35),(15,36),(19,36)], [(15,37),(19,38),(22,38)],
              [(99,55),(102,54)], [(99,56),(101,55)], [(11,88),(14,88),(18,90)],
              [(98,109),(101,108),(103,108)]], "#dfc396")
    grain(d, [[(15,35),(19,35)], [(12,87),(15,87)], [(100,108),(102,107)]], "#f0d9ad")
    grain(d, [[(12,28),(12,35)], [(13,56),(13,62)], [(11,99),(11,106)], [(102,116),(102,123)],
              [(102,43),(102,51)]], "#d8b98a")
    grain(d, [[(16,18),(100,18)],[(17,128),(98,128)]], "#dcc192")
    for y in (2, 129):
        # Two coiled ends and four bands of paper turn the same contour into a cylindrical roll.
        pts = [(2,y+7),(6,y+3),(13,y),(101,y),(107,y+2),(111,y+5),(112,y+9),
               (109,y+13),(104,y+15),(9,y+15),(4,y+12)]
        d.polygon(pts, fill="#65422b")
        bevel(d, (5, y+2, 109, y+13), 3, "#b78a53")
        bevel(d, (7, y+2, 107, y+10), 2, "#e0bb7c")
        d.line((12, y+1, 101, y+1), fill="#f1d79d")
        d.rectangle((12, y+3, 102, y+5), fill="#f3dba8")
        d.line((13, y+6, 98, y+6), fill="#e9c88c")
        d.line((10, y+12, 103, y+12), fill="#c79a60")
        d.line((11, y+14, 103, y+14), fill="#8b603b")
        for x in (5, 104):
            d.line([(x, y+8), (x+1, y+5), (x+3, y+4), (x+4, y+6),
                    (x+4, y+9), (x+2, y+11), (x+1, y+9)], fill="#a67745")
            d.point((x+2,y+7), fill="#f0d7a1")
    return im


def wing_divider():
    im = canvas(204, 26)
    left = canvas(102, 26)
    d = ImageDraw.Draw(left)
    ink, copper, paper, gold = "#472b20", "#976946", "#c49c69", "#e0bd82"
    d.line((5,13,61,13), fill=ink)
    d.line((6,14,59,14), fill=copper)
    d.line([(1,9),(4,10),(7,13),(4,16),(1,17)], fill=ink)
    d.line([(4,11),(6,13),(4,15)], fill=paper)
    # Each wing has three membrane cells, bordered by the ribs; mirror around the central rivet.
    wing = [(59,15),(62,11),(66,8),(73,5),(80,4),(92,4),(90,6),(89,9),
            (91,12),(98,13),(98,15),(91,15),(86,17),(83,22),(82,18),
            (80,16),(76,15),(73,16),(71,19),(70,16),(68,14),(64,13)]
    d.polygon(wing, fill=ink)
    d.polygon([(64,11),(70,8),(77,6),(73,9),(70,13),(68,12)],fill=paper)
    d.polygon([(72,14),(76,9),(80,6),(86,6),(83,10),(81,15),(77,13)],fill=gold)
    d.polygon([(83,16),(85,10),(88,7),(87,10),(89,13),(92,14),(86,15),(84,18)],fill=paper)
    d.line([(63,11),(68,8),(74,6),(80,5),(88,5)],fill=copper)
    im.paste(left,(0,0))
    im.paste(left.transpose(Image.Transpose.FLIP_LEFT_RIGHT),(102,0))
    d = ImageDraw.Draw(im)
    d.polygon([(101,8),(107,14),(101,20),(96,14)],fill=ink)
    d.polygon([(101,10),(105,14),(101,18),(98,14)],fill=copper)
    d.polygon([(101,11),(103,14),(101,16),(99,14)],fill=gold)
    return im


def meridians():
    im = canvas(192,320)
    draw = ImageDraw.Draw(im)
    # Coordinates are on the shared injury figure / hit-region grid. Faint ink marks the veins,
    # while the light points locate the original joint markers.
    trunk = [(95,51),(95,77),(96,84),(96,94),(95,104),(95,144)]
    leg = [(95,51),(91,56),(87,60),(80,64),(75,68),(74,72),(75,77),(78,84),
           (82,92),(83,100),(80,115),(81,121),(84,135),(82,144),(77,163),
           (76,172),(77,182),(78,194),(82,215),(82,226),(79,240),(78,247),
           (80,260),(84,277),(85,291),(84,303)]
    arm = [(75,68),(69,66),(65,67),(62,71),(61,76),(61,87),(63,102),
           (63,115),(60,124),(58,141),(58,158),(58,170),(60,176)]
    def mirror(path):
        return [(191 - x, y) for x, y in path]
    for path in [leg, mirror(leg), arm, mirror(arm), trunk]:
        draw.line(path,fill=(216,185,142,115))
    markers = [(74,68),(81,91),(62,115),(80,120),(58,157),(76,180),(81,226),(83,303)]
    middle = [(95,74),(95,104),(95,144)]
    for x,y in markers + mirror(markers) + middle:
        draw.rectangle((x-1,y-1,x+2,y+2),fill=(133,112,88,175))
        draw.rectangle((x,y,x+1,y+1),fill=(237,210,159,220))
    return im


def export():
    assets = {
        "HUD/status-bar-band": dark_wood_band(),
        "HUD/calendar-plate": hud_plate(False),
        "HUD/treasury-plate": hud_plate(True),
        "Trade/parchment": scroll(),
        "Trade/wood-button": button("normal"),
        "Trade/wood-button-hover": button("hover"),
        "Trade/wood-button-pressed": button("pressed"),
        "Menu/Specialization/focus-seal": Image.open(
            Path(__file__).parent / "character-panel" / "focus-seal-indexed.png").convert("RGBA"),
        "Menu/Specialization/dragon-divider": wing_divider(),
        "Menu/injury-meridians": meridians(),
    }
    for name, im in assets.items():
        im.save(UI / (name + ".png"))


if __name__ == "__main__":
    export()
