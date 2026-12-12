# Aufruf: python3 packaging/icon/icon_erzeugen.py <Zielordner>
# Danach .ico/.png nach src/Iperf3Gui/Assets und .icns nach packaging/macos kopieren.
# Erzeugt das App-Icon (PNG, ICO, ICNS) aus einfachen Formen
import sys
from PIL import Image, ImageDraw
S = 1024
ziel = sys.argv[1]
# Diagonaler Verlauf Blau -> Türkis
verlauf = Image.new("RGB", (S, S))
p = verlauf.load()
a, b = (0x4F, 0x6B, 0xED), (0x14, 0xB8, 0xA6)
for y in range(S):
    for x in range(S):
        t = (x + y) / (2 * S - 2)
        p[x, y] = tuple(int(a[i] + (b[i] - a[i]) * t) for i in range(3))
maske = Image.new("L", (S, S), 0)
ImageDraw.Draw(maske).rounded_rectangle([40, 40, S - 40, S - 40], radius=220, fill=255)
bild = Image.new("RGBA", (S, S), (0, 0, 0, 0))
bild.paste(verlauf, (0, 0), maske)
d = ImageDraw.Draw(bild)
# Dezente Rasterlinien
for y in (380, 560, 740):
    d.line([(200, y), (824, y)], fill=(255, 255, 255, 60), width=10)
# Durchsatzkurve mit Fläche
punkte = [(200, 720), (340, 600), (470, 650), (610, 430), (824, 300)]
flaeche = Image.new("RGBA", (S, S), (0, 0, 0, 0))
ImageDraw.Draw(flaeche).polygon(punkte + [(824, 800), (200, 800)], fill=(255, 255, 255, 70))
bild = Image.alpha_composite(bild, flaeche)
d = ImageDraw.Draw(bild)
d.line(punkte, fill="white", width=56, joint="curve")
for x, y in (punkte[0], punkte[-1]):
    d.ellipse([x - 40, y - 40, x + 40, y + 40], fill="white")
bild.save(f"{ziel}/icon-1024.png")
bild.resize((256, 256), Image.LANCZOS).save(f"{ziel}/Iperf3Gui.png")
bild.save(f"{ziel}/Iperf3Gui.ico", sizes=[(16, 16), (24, 24), (32, 32), (48, 48), (64, 64), (128, 128), (256, 256)])
bild.save(f"{ziel}/Iperf3Gui.icns")
