"""用现行织旗和盾徽的像素母稿重绘同国配对图。"""

from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

from 导出织旗 import FLAG_IDS


HERE = Path(__file__).resolve().parent
NAMES = {
    "empire": "奥索尼亚帝国",
    "nvp-central": "洛格瑞恩",
    "nvp-crown": "波赫洛亚",
    "nvp-crags": "阿拉塔",
    "nvp-gorge": "玛舒拉",
    "nvp-tide": "斯刻里亚",
    "nvp-isles": "克瑞提亚",
    "nvp-mesa": "霍沙兰",
    "nvp-lakes": "阿瓦利恩",
    "nvp-green": "阿卡缇亚",
}


def main():
    fonts = [
        Path("/System/Library/Fonts/Supplemental/Songti.ttc"),
        Path("/usr/share/fonts/opentype/noto/NotoSerifCJK-Regular.ttc"),
        Path("C:/Windows/Fonts/simsun.ttc"),
    ]
    face = next((font for font in fonts if font.is_file()), None)
    if face is None:
        raise SystemExit("请安装宋体或思源宋体以绘制中文题名")
    title = ImageFont.truetype(str(face), 45)
    realm_name = ImageFont.truetype(str(face), 31)
    caption = ImageFont.truetype(str(face), 21)
    sheet = Image.new("RGB", (1392, 1796), "#efeadd")
    pen = ImageDraw.Draw(sheet)
    pen.text((44, 32), "帝国与九国旗徽对照", font=title, fill="#392d25", anchor="lt")
    pen.text((1348, 53), "每组左为通用旗，右为国徽", font=caption, fill="#68584a", anchor="rt")
    pen.line((44, 103, 1348, 103), fill="#aa9a83", width=2)

    for index, realm in enumerate(FLAG_IDS):
        row, column = divmod(index, 2)
        x, y = 44 + 674 * column, 124 + 332 * row
        pen.text((x, y), NAMES[realm], font=realm_name, fill="#382c25", anchor="lt")
        with Image.open(HERE / "织旗像素母稿" / f"{realm}.png") as flag:
            if flag.size != (384, 256):
                raise ValueError(f"{realm} 旗幅尺寸不符")
            sheet.paste(flag.convert("RGB"), (x, y + 49))
        with Image.open(HERE / "国徽像素母稿" / f"{realm}.png") as master:
            if master.size != (384, 512):
                raise ValueError(f"{realm} 盾徽尺寸不符")
            shield = master.convert("RGBA").resize((192, 256), Image.Resampling.NEAREST)
            sheet.paste(shield, (x + 422, y + 49), shield.getchannel("A"))
        if row < 4:
            pen.line((x, y + 320, x + 630, y + 320), fill="#d3c7b3")

    sheet.save(HERE / "帝国与九国旗徽对照.png", optimize=True)


if __name__ == "__main__":
    main()
