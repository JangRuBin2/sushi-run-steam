"""맵 광고판 그림 (1024x512) → Assets/SushiRun/Resources/Ads. 가상 브랜드와 자체 홍보만.
실행: python tools/ad-boards/make_ads.py <Pretendard 폴더>  (Pillow 필요, 글꼴은 OFL)"""
import os
import sys
from PIL import Image, ImageDraw, ImageFont

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "Assets", "SushiRun", "Resources")
OUT = os.path.join(ROOT, "Ads")
FONTS = sys.argv[1]
W, H = 1024, 512


def font(weight, size):
    return ImageFont.truetype(os.path.join(FONTS, "Pretendard-%s.otf" % weight), size)


def text(d, xy, s, size, fill, weight="Black", anchor="lm"):
    d.text(xy, s, font=font(weight, size), fill=fill, anchor=anchor)


def nigiri(d, x, y, k, top, stripe):
    d.rounded_rectangle((x, y + 60 * k, x + 300 * k, y + 170 * k), 52 * k, fill="#FFFDF5")
    d.rounded_rectangle((x - 20 * k, y, x + 320 * k, y + 92 * k), 44 * k, fill=top)
    for i in range(4):
        sx = x + (30 + i * 70) * k
        d.line((sx, y + 78 * k, sx + 34 * k, y + 14 * k), fill=stripe, width=int(12 * k))


def save(im, name):
    im.convert("RGB").save(os.path.join(OUT, name + ".png"), optimize=True)


def sushi_run():
    bg = Image.open(os.path.join(ROOT, "Title", "title_bg.jpg")).convert("RGB")
    h = bg.width // 2
    top = (bg.height - h) // 2
    im = bg.crop((0, top, bg.width, top + h)).resize((W, H), Image.LANCZOS)
    logo = Image.open(os.path.join(ROOT, "Title", "logo_ko.png")).convert("RGBA")
    logo = logo.resize((640, 640 * logo.height // logo.width), Image.LANCZOS)
    im.paste(logo, ((W - 640) // 2, max(10, 200 - logo.height // 2)), logo)
    d = ImageDraw.Draw(im)
    d.rectangle((0, 410, W, H), fill="#D8432B")
    text(d, (W / 2, 461), "친구를 불러 한 판 더!", 58, "white", anchor="mm")
    save(im, "ad_1_sushi_run")


def wasabi():
    im = Image.new("RGB", (W, H), "#1F7A43")
    d = ImageDraw.Draw(im)
    d.polygon([(620, 0), (W, 0), (W, H), (470, H)], fill="#BFE35A")
    d.rounded_rectangle((700, 60, 890, 460), 46, fill="#F7FBEF")
    d.rectangle((700, 150, 890, 380), fill="#2E9B57")
    text(d, (795, 230), "코", 110, "white", anchor="mm")
    text(d, (795, 330), "찡", 80, "#E9F7A8", anchor="mm")
    text(d, (56, 170), "코찡소다", 118, "white")
    text(d, (60, 290), "와사비맛 탄산", 60, "#E9F7A8", "Bold")
    text(d, (60, 400), "한 모금에 눈물 한 방울", 42, "white", "SemiBold")
    save(im, "ad_2_wasabi_soda")


def rice_bank():
    im = Image.new("RGB", (W, H), "#FFC83D")
    d = ImageDraw.Draw(im)
    nigiri(d, 660, 170, 0.95, "#FF7F50", "#FFC2A6")
    d.ellipse((90, 70, 170, 150), fill="#7A3B1D")
    text(d, (130, 110), "밥", 52, "#FFC83D", anchor="mm")
    text(d, (56, 225), "밥알은행", 122, "#7A3B1D")
    text(d, (60, 345), "한 톨부터 차곡차곡", 54, "#7A3B1D", "Bold")
    text(d, (60, 425), "이자는 고봉밥으로", 42, "#9A5426", "SemiBold")
    save(im, "ad_3_rice_bank")


def ice_delivery():
    im = Image.new("RGB", (W, H), "#17407A")
    d = ImageDraw.Draw(im)
    d.polygon([(0, 420), (W, 340), (W, H), (0, H)], fill="#A9DDF5")
    d.ellipse((640, 170, 930, 320), fill="#F4F8FB")
    d.polygon([(900, 245), (1000, 170), (1000, 320)], fill="#F4F8FB")
    d.ellipse((700, 215, 728, 243), fill="#17407A")
    d.arc((690, 230, 780, 300), 20, 110, fill="#17407A", width=8)
    for i in range(3):
        d.line((520 + i * 20, 200 + i * 50, 620 + i * 6, 200 + i * 50), fill="#A9DDF5", width=12)
    text(d, (56, 130), "미끌택배", 112, "white")
    text(d, (60, 250), "얼음 위로 쭉—", 60, "#A9DDF5", "Bold")
    text(d, (60, 452), "넘어져도 신선하게", 48, "#17407A", "Bold")
    save(im, "ad_4_ice_delivery")


os.makedirs(OUT, exist_ok=True)
sushi_run()
wasabi()
rice_bank()
ice_delivery()
