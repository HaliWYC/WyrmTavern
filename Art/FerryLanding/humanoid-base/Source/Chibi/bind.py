"""Register the chibi motion atlases and their independent wardrobe parts in Unity."""

import argparse
import json
import math
from pathlib import Path
import re
import uuid

from PIL import Image
from prepare_layers import EYE_X, FLOOR, REGISTRATION
from wardrobe_pixels import GRID, check_atlas


SOURCE = Path(__file__).resolve().parent
ROOT = SOURCE.parents[4]
ART = ROOT / "Assets/Art/Characters/HumanoidBase"
DATA = ROOT / "Assets/GameData/Character/Appearance"
MOTIONS = ("Idle", "Walk", "Run", "Strike", "Hit", "Down", "Dodge", "Jump", "Guard")
SLOTS = ("body", "face", "outfit", "beard", "hair")
PRESETS = {
    "BaseHuman": ("Body", None, None, None, None),
    "Hunter": ("Body", "HunterFace", "HunterOutfit", "HunterBeard", "HunterHair"),
    "Veteran": ("Body", "VeteranFace", "VeteranOutfit", "VeteranBeard", "VeteranHair"),
    "Guard": ("Body", None, "VeteranOutfit", None, None),
    "Craftsman": ("Body", "CraftsmanFace", "CraftsmanOutfit", "CraftsmanBeard", "CraftsmanHair"),
}


def meta_for(path):
    return Path(str(path) + ".meta")


def guid_for(path):
    meta = meta_for(path)
    if meta.exists():
        return re.search(r"^guid: ([0-9a-f]{32})$", meta.read_text(), re.M)[1]
    return uuid.uuid5(uuid.NAMESPACE_URL, "WyrmTavern/" + path.relative_to(ROOT).as_posix()).hex


def new_meta(path, template_text, outputs):
    meta = meta_for(path)
    if not meta.exists() or path.suffix == ".png":
        outputs[meta] = re.sub(r"^guid: .+$", "guid: " + guid_for(path),
                               template_text, flags=re.M)


def check_sheet(path, clip):
    count, columns = clip["framesPerFacing"], clip["columns"]
    width, height = clip["cell"]
    timings = clip["frameSeconds"]
    if count < 1 or columns < 1 or len(timings) != count or not all(t > 0 and math.isfinite(t) for t in timings):
        raise ValueError(f"Invalid frame timing in {path}")
    if width != 2 * clip["footInCell"]["x"]:
        raise ValueError(f"Mirror axis misses foot anchor in {path}")
    with Image.open(path) as sheet:
        if (sheet.mode != "RGBA" or sheet.size != (columns * width, math.ceil(4 * count / columns) * height)
                or max(sheet.size) > 4096):
            raise ValueError(f"Incorrect texture size or alpha format in {path}")
        check_atlas(sheet, width, height, clip["footInCell"], path)
        def cell(index):
            x, y = width * (index % columns), height * (index // columns)
            return sheet.crop((x, y, x + width, y + height))

        for frame in range(count):
            left = cell(count + frame)
            right = cell(3 * count + frame).transpose(Image.Transpose.FLIP_LEFT_RIGHT)
            if left.tobytes() != right.tobytes():
                raise ValueError(f"{path}: left/right mismatch on frame {frame}")


def check_head_basis(clip, motion):
    # A foreign beard or hairstyle uses the fitted head's anchor offset.
    # Reflect that offset in the posed head's axes as well as the atlas art.
    count = clip["framesPerFacing"]
    basis = clip["headBasis"]
    if len(basis) != 4 or any(len(poses) != count for poses in basis):
        raise ValueError(f"Missing head transforms for {motion}")
    for frame, (left, right) in enumerate(zip(basis[1], basis[3])):
        a, b, c, d = right
        if len(left) != 4 or any(not math.isclose(value, expected, abs_tol=1e-6)
                                 for value, expected in zip(left, (a, -b, -c, d))):
            raise ValueError(f"{motion}: head fittings do not mirror on frame {frame}")


def bind(check):
    layout = json.loads((SOURCE / "motion-layout.json").read_text())
    clips, parts = layout["motions"], layout["parts"]
    outfit_fits = layout.get("outfitFits", {})
    scale = layout["artworkScale"]
    required = {part for slots in PRESETS.values() for part in slots if part}
    required.update(name + "Body" for name in REGISTRATION if name != "Body")
    if not required.issubset(parts) or not (scale > 0 and math.isfinite(scale)):
        raise ValueError("Missing wardrobe parts or invalid character scale")
    if min(clips[gait]["stridePixels"] for gait in ("Walk", "Run")) <= 0:
        raise ValueError("Walk and run each need a positive two-step stride")
    if set(clips) != set(MOTIONS):
        raise ValueError("Rebake the nine character motions before binding them.")
    texture_template = (SOURCE / "atlas-importer.template").read_text()
    preset = DATA / "BaseHumanAppearance.asset"
    header = preset.read_text().split("  m_Name:", 1)[0]
    part_script = ROOT / "Assets/Scripts/Character/Data/CharacterIdlePartDataSO.cs"
    header = re.sub(r"(m_Script: \{fileID: 11500000, guid: )[a-f0-9]{32}",
                    lambda match: match[1] + guid_for(part_script), header)
    asset_importer = meta_for(preset).read_text()
    data_folder_importer = meta_for(DATA).read_text()
    art_folder_importer = meta_for(ART).read_text()
    outputs = {}
    new_meta(DATA / "Chibi", data_folder_importer, outputs)
    new_meta(ART / "Chibi", art_folder_importer, outputs)
    for part in parts:
        target = DATA / "Chibi" / (part + ".asset")
        new_meta(target, asset_importer, outputs)
        is_body = part == "Body"
        slot = next((suffix for suffix in ("Body", "Face", "Outfit", "Beard", "Hair")
                     if part.endswith(suffix)), None)
        if slot is None:
            raise ValueError(f"Unknown appearance slot for {part}")
        family = part.removesuffix(slot)
        fit_family = outfit_fits.get(family + "Outfit", family + "Outfit").removesuffix("Outfit")
        anchors = fit_family if fit_family in REGISTRATION else "Body"
        lines = [f"  m_Name: {part}", "  m_EditorClassIdentifier: ", f"  artworkScale: {scale:g}",
                 "  mirrorSideGaitsInPhase: 1"]
        if slot == "Body":
            lines.append(f"  artworkPixelSize: {GRID}")
            for field, mark in (("eyeAnchors", 0), ("chinAnchors", 1)):
                lines.append(f"  {field}:")
                for x, marks in zip(EYE_X[anchors], REGISTRATION[anchors][1]):
                    lines.append(f"  - {{x: {x}, y: {FLOOR - marks[-1] + marks[mark]}}}")
        else:
            # New layers registered on the common body use its actual anchors.
            # A full costume can supply a matching underlay for exposed skin.
            fitted_name = family + "Body" if family + "Body" in parts else (
                fit_family + "Body" if fit_family + "Body" in parts else "Body")
            fitted = guid_for(DATA / "Chibi" / (fitted_name + ".asset"))
            lines.append(f"  fittedBody: {{fileID: 11400000, guid: {fitted}, type: 2}}")
        if is_body:
            lines.extend(("  headPortraitBounds: {serializedVersion: 2, x: -157, y: 205, width: 314, height: 370}",
                          "  fullPortraitBounds: {serializedVersion: 2, x: -200, y: -15, width: 400, height: 590}",
                          f'  sideWalkStridePixels: {clips["Walk"]["stridePixels"]:g}',
                          f'  runStridePixels: {clips["Run"]["stridePixels"]:g}'))
        lines.append("  motionSheets:")
        for index, motion in enumerate(MOTIONS):
            clip = clips[motion]
            folder = ART / "Chibi" / motion
            new_meta(folder, art_folder_importer, outputs)
            image = folder / (part + ".png")
            bounds = clip["parts"][part]
            check_sheet(image, {**clip, **bounds})
            new_meta(image, texture_template, outputs)
            foot = bounds["footInCell"]
            lines.extend((f"  - motion: {index}", f"    texture: {{fileID: 2800000, guid: {guid_for(image)}, type: 3}}",
                          f'    framesPerFacing: {clip["framesPerFacing"]}', f'    columns: {clip["columns"]}',
                          f'    footInCell: {{x: {foot["x"]}, y: {foot["y"]}}}'))
            if is_body:
                if "nearContactFrame" in clip:
                    # Zero in Unity means an older sheet with no registered plant.
                    contact = clip["nearContactFrame"]
                    if not 0 <= contact < clip["framesPerFacing"]:
                        raise ValueError(f"Foot contact outside {motion} sheet")
                    lines.append(f"    nearFootContactPose: {contact + 1}")
                lines.append("    frameSeconds:")
                lines.extend(f"    - {t:.8g}" for t in clip["frameSeconds"])
                check_head_basis(clip, motion)
                basis = [b for direction in clip["headBasis"] for b in direction]
                if any(b != [1, 0, 0, 1] for b in basis):
                    lines.append("    headBasis:")
                    lines.extend(f"    - {{x: {a:.8g}, y: {b:.8g}, z: {c:.8g}, w: {d:.8g}}}"
                                 for a, b, c, d in basis)
            else:
                lines.append("    frameSeconds: []")
        outputs[target] = header + "\n".join(lines) + "\n"
    for preset, slots in PRESETS.items():
        path = DATA / (preset + "Appearance.asset")
        contents = path.read_text()
        for field, part in zip(SLOTS, slots):
            value = "{fileID: 0}" if not part else (
                f"{{fileID: 11400000, guid: {guid_for(DATA / 'Chibi' / (part + '.asset'))}, type: 2}}")
            contents, count = re.subn(rf"^    {field}: .*$", f"    {field}: {value}", contents, flags=re.M)
            if count != 1:
                raise ValueError(f"Missing {field} in {path}")
        outputs[path] = contents
    # Validate every sheet before changing the shared presets.
    for path, expected in outputs.items():
        if path.is_file() and path.read_text() == expected:
            continue
        if check:
            raise SystemExit(f"Binding differs: {path.relative_to(ROOT)}")
        path.parent.mkdir(parents=True, exist_ok=True)
        path.write_text(expected)
    print(f"{len(PRESETS)} appearances, {len(parts)} parts and {len(MOTIONS)} motions verified.")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--check", action="store_true", help="Verify textures, left/right reflections and Unity references.")
    bind(parser.parse_args().check)
