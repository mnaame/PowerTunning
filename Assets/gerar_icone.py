"""
Gera os arquivos do ícone a partir de icone-arte.png (a arte do "P" com fundo transparente).
Resultado: icone.ico (16 a 256 px), icone-256.png, icone-32.png e icone-1024.png.

Como rodar (precisa do Pillow: python -m pip install pillow), dentro desta pasta:
    python gerar_icone.py
Para trocar a arte, substitua icone-arte.png (quadrada, fundo transparente) e rode de novo.
"""
import io
import os
import struct

from PIL import Image, ImageDraw, ImageFilter

ASSETS = os.path.dirname(os.path.abspath(__file__))
logo = Image.open(os.path.join(ASSETS, 'icone-arte.png')).convert('RGBA')

COR1, COR2 = (255, 255, 255), (226, 232, 242)  # branco -> cinza-azulado claro (gradiente diagonal)
ESCALA_LOGO = 0.86                               # o "P" ocupa 86% do quadrado


def azulejo(tam):
    """Quadrado arredondado (raio 56/256) com o logo. Desenha 4x maior e reduz: bordas suaves."""
    g = 4 * tam
    fundo = Image.new('RGBA', (g, g))
    d = ImageDraw.Draw(fundo)
    for i in range(2 * g):
        t = i / (2 * g)
        cor = tuple(round(a + (b - a) * t) for a, b in zip(COR1, COR2))
        d.line([(i, 0), (0, i)], fill=cor + (255,), width=2)
    mascara = Image.new('L', (g, g), 0)
    ImageDraw.Draw(mascara).rounded_rectangle([0, 0, g - 1, g - 1], radius=g * 56 // 256, fill=255)
    fundo.putalpha(mascara)
    lt = int(g * ESCALA_LOGO)
    fundo.alpha_composite(logo.resize((lt, lt), Image.LANCZOS), ((g - lt) // 2, (g - lt) // 2))
    img = fundo.resize((tam, tam), Image.LANCZOS)
    if tam <= 24:  # nitidez leve: devolve o contraste que a redução tira
        img = img.filter(ImageFilter.UnsharpMask(radius=0.6, percent=90, threshold=0))
    return img


azulejo(1024).save(os.path.join(ASSETS, 'icone-1024.png'))
azulejo(256).save(os.path.join(ASSETS, 'icone-256.png'))
azulejo(32).save(os.path.join(ASSETS, 'icone-32.png'))

# ---------- .ico: cabeçalho + uma entrada por tamanho, cada imagem guardada como PNG ----------
TAMANHOS = [16, 20, 24, 32, 40, 48, 64, 256]
imagens = []
for t in TAMANHOS:
    buf = io.BytesIO()
    azulejo(t).save(buf, 'PNG')
    imagens.append(buf.getvalue())

cabecalho = struct.pack('<HHH', 0, 1, len(TAMANHOS))  # reservado, tipo 1 = ícone, quantidade
diretorio = b''
deslocamento = 6 + 16 * len(TAMANHOS)
for t, dados in zip(TAMANHOS, imagens):
    lado = 0 if t >= 256 else t  # no formato ICO, "0" significa 256
    diretorio += struct.pack('<BBBBHHII', lado, lado, 0, 0, 1, 32, len(dados), deslocamento)
    deslocamento += len(dados)

with open(os.path.join(ASSETS, 'icone.ico'), 'wb') as f:
    f.write(cabecalho + diretorio + b''.join(imagens))

print('tamanhos no .ico:', sorted(Image.open(os.path.join(ASSETS, 'icone.ico')).info['sizes']))
