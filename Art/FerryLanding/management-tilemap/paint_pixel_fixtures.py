"""Paint the entrance hall's small counter props directly on their pixel grids.

Run with Python and Pillow. --check compares the drawings with the Unity sprites.
The 42 x 45 cask is exported at 2x to match its existing tile footprint.
"""

import argparse
from pathlib import Path

from PIL import Image, ImageDraw

TILES = Path(__file__).resolve().parents[3] / "Assets/Art/FerryTavern/Tiles"


def ale_cask():
    image = Image.new("RGBA", (42, 45))
    brush = ImageDraw.Draw(image)
    ink = "#352324"
    oak_dark = "#64412d"
    oak = "#9e6038"
    honey = "#cd8c50"
    light = "#e4b273"
    iron = "#535052"
    steel = "#827269"
    # Splayed cradle, through-beam and its pegs, behind the barrel.
    for foot in [[(5,33),(12,33),(10,44),(2,44)],[(30,33),(37,33),(39,44),(32,44)]]:
        brush.polygon(foot, fill=oak, outline=ink)
    brush.line([(4,41),(7,35),(10,35)], fill=honey)
    brush.line([(33,35),(35,35),(37,41)], fill=honey)
    brush.rectangle((8,38,33,42), fill=oak_dark, outline=ink)
    brush.line((10,39,31,39), fill=honey)
    for x in (8,34):
        brush.point((x,36), fill=light)
    # Rear hoop is visible above the face; the staves converge around it.
    brush.ellipse((5,1,36,31), fill=iron, outline=ink)
    brush.arc((6,2,35,30), 198,320,fill=steel)
    brush.ellipse((3,4,38,36), fill=oak_dark, outline=ink)
    brush.arc((4,5,37,34), 190,322,fill=honey)
    for x,y,dx in [(8,9,-3),(14,6,-2),(21,5,0),(28,6,2),(34,10,2)]:
        brush.line((x,y,x+dx,y+6),fill=oak)
        brush.point((x+1,y),fill=light)
    brush.ellipse((3,7,38,39), fill=iron, outline=ink)
    brush.arc((4,8,37,38),188,310,fill=steel)
    brush.ellipse((4,10,37,39), fill=honey, outline=ink)
    brush.ellipse((6,12,35,37), fill=oak, outline=oak_dark)
    # Groove endpoints follow the curved inside edge of the cask head.
    for x,top,bottom in [(10,17,32),(15,14,35),(21,13,36),(27,14,35),(32,16,32)]:
        brush.line((x,top,x,bottom),fill=oak_dark)
        brush.line((x+1,top+1,x+1,bottom-1),fill=honey)
    for points in [[(8,24),(8,22),(9,21)],[(18,21),(18,19)],[(24,26),(25,25),(25,22)],
                   [(29,31),(30,30),(30,28)],[(13,30),(13,28),(12,27)]]:
        brush.line(points, fill=oak_dark)
    for x,y in [(7,16),(12,12),(20,11),(29,13),(34,17),(35,25),(6,25),(10,33),(30,34)]:
        brush.point((x,y),fill=light)
    # Brass tap: distinct cross handle, escutcheon and turned spout.
    brass = "#bf8547"
    brush.ellipse((17,29,24,36),fill=ink)
    brush.ellipse((18,30,23,35),fill=brass)
    brush.line((20,27,20,32),fill=ink,width=2)
    brush.line((17,27,24,27),fill=ink,width=2)
    brush.line((17,27,23,27),fill=brass)
    brush.point((20,27),fill="#fae19e")
    brush.line([(20,31),(22,31),(22,35),(21,36)],fill=honey,width=2)
    brush.point((18,31),fill=light)
    brush.line((21,32,21,34),fill=light)
    brush.point((21,36),fill=ink)
    return image.resize((84,90), Image.Resampling.NEAREST)


def pixel_rows(size, rows, colors):
    image = Image.new("RGBA", size)
    brush = ImageDraw.Draw(image)
    for y,row in enumerate(rows):
        if len(row) > size[0]:
            raise ValueError(row)
        for x,cell in enumerate(row):
            if cell != ".":
                brush.point((x,y),fill=colors[cell])
    return image


def stoneware_jug():
    return pixel_rows((18,19), [
        ".....IIII", "....ILHHMI", "....IBDBDI", ".....IhmI.III",
        ".....IhMIIHLmI", "....IhhmMI..ImI", "...IHLhMMII..BI",
        "..IHLHHMMMI..BI", "..ILWHhhMmIBmMI", ".IHLWHHhMMMmBI",
        ".ILWWHHhMmMDBI", ".IHLHHhhMmmBI", "..IHHHhMMmDBI",
        "..IhHhhMMmbBI", "...IhhMMmbBI", "...IhMmmmbBI",
        "....IMmDbBI", "....IhhMmbI", ".....IIIII"
    ], {"I":"#553421","B":"#784327","b":"#94512c","D":"#a85d30","m":"#b56a32",
        "M":"#c57d3d","h":"#d99346","H":"#eca64e","L":"#f6be6e","W":"#ffe1a0"})


def wine_bottle():
    return pixel_rows((14,24), [
        ".....III", ".....LMi", ".....HMi", ".....III", ".....lgi",
        ".....GgI", ".....lgi", ".....GGi", ".....lgi", ".....GGi",
        "....IlGgI", "...IlGggdi", "..IlLGGgDdi", ".IlWlGGgDDdi",
        ".IlLLGGgDDdi", ".IlLGGGgDddi", ".IGlGGggDddi", ".IGGGggDDddi",
        ".IgGggDDdddi", "..IggDDdddi", "..IgDDDdddi", "..IGgDDdddi",
        "...IgGgDDdi", "...IIIIIII"
    ], {"I":"#242b23","i":"#2d3628","d":"#384329","D":"#43522c","g":"#546533",
        "G":"#6b7b3b","l":"#909e53","L":"#c4bf6e","W":"#dfd590","M":"#9c633b",
        "H":"#daa364"})



def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--check",action="store_true")
    args = parser.parse_args()
    for name, painting in [("hall-ale-cask",ale_cask),("hall-stoneware-jug",stoneware_jug),
                           ("hall-wine-bottle",wine_bottle)]:
        path = TILES / (name + ".png")
        image = painting()
        with Image.open(path) as current:
            if image.size != current.size:
                raise ValueError(f"{name}: tile footprint changed")
            if image.tobytes() == current.convert("RGBA").tobytes():
                continue
        if args.check:
            raise ValueError(f"{name}: drawing and export differ")
        image.save(path)


if __name__ == "__main__":
    main()
