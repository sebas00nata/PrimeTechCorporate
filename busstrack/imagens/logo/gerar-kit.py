"""Gera o kit da marca BussTrack: SVG, PNG, favicons, redes sociais e guia (HTML + PDF)."""
import base64, json, os, struct, subprocess, sys
from itertools import count

OUT = sys.argv[1]
TMP = sys.argv[2]
EDGE = r"C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe"
PROF = os.path.join(TMP, "edge-prof")
FONT = "font-family=\"Inter, 'Segoe UI', Arial, sans-serif\""
IMPORT = '<style>@import url("https://fonts.googleapis.com/css2?family=Inter:wght@600;800&amp;display=swap");</style>'
TAGLINE = "O SEU AUTOCARRO, EM TEMPO REAL"
UID = count(1)

BODY = "M28 30H104C113 30 119 36 121 44L124 56V64C124 67.5 121.5 70 118 70H28C24.7 70 22 67.3 22 64V36C22 32.7 24.7 30 28 30Z"
PIN = "M88 32C84 27 78 21 78 14a10 10 0 0 1 20 0c0 7-6 13-10 18z"

# ---------------------------------------------------------------- cores
COLORS = [
    ("Azul BussTrack", "#0D4F6D", "Cor principal: autocarro, nome e fundos de marca."),
    ("Ciano Rota", "#00B4D8", "Destaque: pin, faixa e linhas de movimento."),
    ("Ciano Texto", "#00A3C4", "\u201cTrack\u201d e textos em ciano sobre branco."),
    ("Céu", "#38BDF8", "Destaque sobre fundos escuros."),
    ("Noite", "#0B1B2A", "Fundo escuro do site e da versão negativa."),
    ("Aço", "#5B7A8C", "Slogan e textos secundários."),
]

VARIANTS = {
    "cor":        dict(body="#0D4F6D", accent="#00B4D8", t1="#0D4F6D", t2="#00A3C4", tag="#5B7A8C", mono=False, bg="#FFFFFF", label="Cor — fundo claro"),
    "negativo":   dict(body="#FFFFFF", accent="#38BDF8", t1="#FFFFFF", t2="#38BDF8", tag="#94A3B8", mono=False, bg="#0B1B2A", label="Negativo — fundo escuro"),
    "mono-azul":  dict(body="#0D4F6D", accent="#0D4F6D", t1="#0D4F6D", t2="#0D4F6D", tag="#0D4F6D", mono=True, bg="#FFFFFF", label="Monocromático azul"),
    "mono-preto": dict(body="#000000", accent="#000000", t1="#000000", t2="#000000", tag="#000000", mono=True, bg="#FFFFFF", label="Monocromático preto"),
    "mono-branco": dict(body="#FFFFFF", accent="#FFFFFF", t1="#FFFFFF", t2="#FFFFFF", tag="#FFFFFF", mono=True, bg="#0D4F6D", label="Monocromático branco"),
}
ICONS = {
    "icone":        dict(bg="#0D4F6D", body="#FFFFFF", accent="#38BDF8"),
    "icone-escuro": dict(bg="#0B1B2A", body="#FFFFFF", accent="#38BDF8"),
    "icone-claro":  dict(bg="#FFFFFF", body="#0D4F6D", accent="#00B4D8"),
}


# ---------------------------------------------------------------- desenho
def circle_path(cx, cy, r):
    return f"M{cx - r} {cy}a{r} {r} 0 1 0 {2 * r} 0a{r} {r} 0 1 0 {-2 * r} 0Z"


def symbol(body, accent, lines=True, mono=False):
    """Autocarro de perfil + pin + linhas de movimento, em 0 0 126 82. Os recortes são transparentes."""
    u = next(UID)
    stripe_cut = '<rect x="20" y="54" width="106" height="4"/>' if mono else ""
    stripe = "" if mono else f'<rect x="20" y="54" width="106" height="4" fill="{accent}" clip-path="url(#c{u})"/>'
    ln = (f'<g stroke="{accent}" stroke-width="3.5" stroke-linecap="round"><path d="M8 41H16"/><path d="M2 51H16"/><path d="M10 61H16"/></g>'
          if lines else "")
    return (
        f'<defs><clipPath id="c{u}"><path d="{BODY}"/></clipPath>'
        f'<mask id="m{u}" maskUnits="userSpaceOnUse" x="0" y="-4" width="130" height="90">'
        f'<rect x="0" y="-4" width="130" height="90" fill="#fff"/>'
        f'<g fill="#000"><rect x="29" y="36" width="20" height="13" rx="2.5"/><rect x="53" y="36" width="20" height="13" rx="2.5"/>'
        f'<rect x="77" y="36" width="20" height="13" rx="2.5"/><path d="M101 36H104C109 36 113 39.5 114.6 44L116.4 49H101Z"/>'
        f'<rect x="117" y="60" width="5" height="3.5" rx="1.2"/><circle cx="42" cy="70" r="10"/><circle cx="102" cy="70" r="10"/>{stripe_cut}</g>'
        f'<path d="{PIN}" fill="#000" stroke="#000" stroke-width="3" stroke-linejoin="round"/></mask></defs>'
        f'{ln}<g mask="url(#m{u})"><path d="{BODY}" fill="{body}"/>{stripe}</g>'
        f'<path fill="{body}" fill-rule="evenodd" d="{circle_path(42, 70, 8)}{circle_path(42, 70, 3)}{circle_path(102, 70, 8)}{circle_path(102, 70, 3)}"/>'
        f'<path fill="{accent}" fill-rule="evenodd" d="{PIN}{circle_path(88, 14, 3.6)}"/>'
    )


def sym_v(v, lines=True):
    return symbol(v["body"], v["accent"], lines=lines, mono=v["mono"])


def wordmark(v, x, y, size, anchor="start", tagsize=10.5, tagdy=26, spacing=2.3, tagx=None):
    a = f' text-anchor="{anchor}"' if anchor != "start" else ""
    tx = x + 2 if tagx is None else tagx
    return (f'<text x="{x}" y="{y}"{a} {FONT} font-size="{size}" font-weight="800" letter-spacing="-0.8" fill="{v["t1"]}">Buss<tspan fill="{v["t2"]}">Track</tspan></text>'
            f'<text x="{tx}" y="{y + tagdy}"{a} {FONT} font-size="{tagsize}" font-weight="600" letter-spacing="{spacing}" fill="{v["tag"]}">{TAGLINE}</text>')


def svg(vb, inner, imp=False, attrs=""):
    return f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="{vb}"{attrs}>{IMPORT if imp else ""}{inner}</svg>'


def logo_h(v, imp=False, attrs=""):
    return svg("0 0 420 100", f'<g transform="translate(0 9)">{sym_v(v)}</g>{wordmark(v, 142, 58, 46)}', imp, attrs)


def logo_v(v, imp=False, attrs=""):
    return svg("0 0 320 230", f'<g transform="translate(72 10) scale(1.4)">{sym_v(v)}</g>'
               f'{wordmark(v, 160, 178, 50, anchor="middle", tagsize=11, tagdy=28, spacing=2.4, tagx=160)}', imp, attrs)


def simbolo(v, attrs=""):
    return svg("0 0 126 82", sym_v(v), attrs=attrs)


def icone(i, attrs=""):
    return svg("0 0 64 64", f'<rect width="64" height="64" rx="14" fill="{i["bg"]}"/>'
               f'<g transform="translate(-6.4 10.2) scale(0.52)">{symbol(i["body"], i["accent"], lines=False)}</g>', attrs=attrs)


SOC_NEG = VARIANTS["negativo"]
SOCIAL = {
    "perfil-1080x1080": (1080, 1080, f'<rect width="1080" height="1080" fill="#0D4F6D"/>'
                         f'<g transform="translate(225 335) scale(5)">{symbol("#FFFFFF", "#38BDF8")}</g>'),
    "partilha-1200x630": (1200, 630, '<defs><radialGradient id="g" cx="30%" cy="20%" r="90%"><stop offset="0" stop-color="#0D4F6D"/>'
                          '<stop offset="1" stop-color="#0B1B2A"/></radialGradient></defs><rect width="1200" height="630" fill="url(#g)"/>'
                          f'<g transform="translate(138 205) scale(2.2)"><g transform="translate(0 9)">{sym_v(SOC_NEG)}</g>{wordmark(SOC_NEG, 142, 58, 46)}</g>'),
    "capa-1500x500": (1500, 500, '<defs><linearGradient id="g" x1="0" y1="0" x2="1" y2="1"><stop offset="0" stop-color="#0D4F6D"/>'
                      '<stop offset="1" stop-color="#0B1B2A"/></linearGradient></defs><rect width="1500" height="500" fill="url(#g)"/>'
                      f'<g transform="translate(288 140) scale(2.2)"><g transform="translate(0 9)">{sym_v(SOC_NEG)}</g>{wordmark(SOC_NEG, 142, 58, 46)}</g>'),
}


# ---------------------------------------------------------------- ficheiros
def write(rel, content, mode="w"):
    p = os.path.join(OUT, rel)
    os.makedirs(os.path.dirname(p), exist_ok=True)
    if mode == "wb":
        open(p, "wb").write(content)
    else:
        open(p, "w", encoding="utf-8", newline="\n").write(content)
    return p


def url(p):
    return "file:///" + p.replace("\\", "/").replace(" ", "%20")


def edge(*args):
    return subprocess.run([EDGE, "--headless=new", "--disable-gpu", "--hide-scrollbars", f"--user-data-dir={PROF}",
                           "--virtual-time-budget=6000", *args], capture_output=True, text=True, timeout=120)


def shot(svg_path, w, h, scale, png_rel):
    out = os.path.join(OUT, png_rel)
    os.makedirs(os.path.dirname(out), exist_ok=True)
    k = 1 if w >= 1000 else 2  # o Edge não aceita janelas muito pequenas: janela maior, escala menor
    edge("--default-background-color=00000000", f"--force-device-scale-factor={scale / k}",
         f"--window-size={w * k},{h * k}", f"--screenshot={out}", url(svg_path))
    assert os.path.exists(out), png_rel


svg_files = {}
for name, v in VARIANTS.items():
    svg_files[f"svg/busstrack-horizontal-{name}.svg"] = (logo_h(v, imp=True), 420, 100)
    svg_files[f"svg/busstrack-vertical-{name}.svg"] = (logo_v(v, imp=True), 320, 230)
    svg_files[f"svg/busstrack-simbolo-{name}.svg"] = (simbolo(v), 126, 82)
for name, i in ICONS.items():
    svg_files[f"svg/busstrack-{name}.svg"] = (icone(i), 64, 64)
for name, (w, h, inner) in SOCIAL.items():
    svg_files[f"redes-sociais/{name}.svg"] = (svg(f"0 0 {w} {h}", inner, imp=True), w, h)

paths = {rel: write(rel, c) for rel, (c, w, h) in svg_files.items()}
write("favicon/favicon.svg", icone(ICONS["icone"]))

if "--no-png" not in sys.argv:
    # Logótipos com texto: screenshot no Edge (carrega a Inter)
    for rel, (c, w, h) in svg_files.items():
        base = os.path.basename(rel)[:-4]
        if "horizontal" in rel or "vertical" in rel:
            for s in (2, 6):
                shot(paths[rel], w, h, s, f"png/{base}-{w * s}px.png")
        elif rel.startswith("redes-sociais"):
            shot(paths[rel], w, h, 1, f"redes-sociais/{base}.png")
    # Símbolos, ícones e favicons (sem texto): canvas
    jobs = []
    for rel, (c, w, h) in svg_files.items():
        base = os.path.basename(rel)[:-4]
        if "simbolo" in rel:
            for W in (512, 1024):
                jobs.append((f"png/{base}-{W}px.png", c, W, round(W * h / w)))
        elif "icone" in rel:
            for W in (512, 1024):
                jobs.append((f"png/{base}-{W}px.png", c, W, W))
    fav = icone(ICONS["icone"])
    for S in (16, 32, 48, 180, 192, 512):
        name = {180: "apple-touch-icon-180.png", 192: "android-chrome-192.png", 512: "android-chrome-512.png"}.get(S, f"favicon-{S}.png")
        jobs.append((f"favicon/{name}", fav, S, S))
    items = [{"name": n, "svg": c.replace("<svg ", f'<svg width="{W}" height="{H}" ', 1), "w": W, "h": H} for n, c, W, H in jobs]
    page = write("_render.html", "<!DOCTYPE html><html><body><pre id=out></pre><script>const items=" + json.dumps(items) + """;
(async()=>{const o={};for(const it of items){const img=new Image();img.src='data:image/svg+xml;charset=utf-8,'+encodeURIComponent(it.svg);
await img.decode();const c=document.createElement('canvas');c.width=it.w;c.height=it.h;const x=c.getContext('2d');
x.imageSmoothingQuality='high';x.drawImage(img,0,0,it.w,it.h);o[it.name]=c.toDataURL('image/png');}
document.getElementById('out').textContent=JSON.stringify(o);})();</script></body></html>""")
    dom = edge("--dump-dom", url(page)).stdout
    os.remove(page)
    data = json.loads(dom.split("<pre id=\"out\">", 1)[1].split("</pre>", 1)[0].replace("&amp;", "&").replace("&quot;", '"'))
    pngs = {}
    for n, d in data.items():
        b = base64.b64decode(d.split(",", 1)[1])
        write(n, b, "wb")
        pngs[n] = b
    # favicon.ico com PNG de 16, 32 e 48 px
    ico = [pngs[f"favicon/favicon-{s}.png"] for s in (16, 32, 48)]
    head = struct.pack("<HHH", 0, 1, len(ico))
    off = 6 + 16 * len(ico)
    entries = b""
    for s, b in zip((16, 32, 48), ico):
        entries += struct.pack("<BBBBHHII", s, s, 0, 0, 1, 32, len(b), off)
        off += len(b)
    write("favicon/favicon.ico", head + entries + b"".join(ico), "wb")

# ---------------------------------------------------------------- guia da marca
def card(content, bg="#FFFFFF", label="", cls=""):
    return f'<figure class="tile {cls}" style="background:{bg}">{content}<figcaption>{label}</figcaption></figure>'


def rgb(h):
    return ", ".join(str(int(h[i:i + 2], 16)) for i in (1, 3, 5))


def lum(h):
    c = [int(h[i:i + 2], 16) / 255 for i in (1, 3, 5)]
    c = [x / 12.92 if x <= 0.03928 else ((x + 0.055) / 1.055) ** 2.4 for x in c]
    return 0.2126 * c[0] + 0.7152 * c[1] + 0.0722 * c[2]


C = VARIANTS["cor"]
versions = "".join(card(logo_h(v, attrs=' width="100%"'), v["bg"], v["label"]) for v in VARIANTS.values())
verticals = "".join(card(logo_v(VARIANTS[n], attrs=' width="78%"'), VARIANTS[n]["bg"], VARIANTS[n]["label"]) for n in ("cor", "negativo"))
symbols = "".join(card(simbolo(v, attrs=' width="60%"'), v["bg"], v["label"].split(" —")[0]) for v in VARIANTS.values())
icons = "".join(card(icone(i, attrs=' width="96"'), "#F1F5F9", n.replace("icone", "Ícone").replace("-", " ")) for n, i in ICONS.items())
swatches = "".join(
    f'<div class="swatch"><div class="chip" style="background:{h};color:{"#0B1B2A" if lum(h) > 0.35 else "#FFFFFF"}">{n}</div>'
    f'<dl><dt>HEX</dt><dd>{h}</dd><dt>RGB</dt><dd>{rgb(h)}</dd></dl><p>{d}</p></div>' for n, h, d in COLORS)

wrong = [
    ('<div style="transform:scaleX(1.45)">' + logo_h(C, attrs=' width="150"') + "</div>", "Não esticar nem deformar"),
    ('<div style="transform:rotate(-14deg)">' + logo_h(C, attrs=' width="220"') + "</div>", "Não rodar"),
    (logo_h(dict(C, body="#E11D48", accent="#F59E0B", t1="#7C3AED", t2="#16A34A"), attrs=' width="240"'), "Não trocar as cores"),
    ('<div style="filter:drop-shadow(5px 5px 0 #F59E0B) drop-shadow(0 0 8px #E11D48)">' + logo_h(C, attrs=' width="240"') + "</div>", "Não aplicar sombras ou efeitos"),
    ('<div style="background:#0D4F6D;padding:18px 14px;border-radius:8px">' + logo_h(C, attrs=' width="220"') + "</div>", "Não usar sem contraste"),
    (svg("0 0 420 100", f'{wordmark(C, 4, 58, 46)}<g transform="translate(294 9)">{sym_v(C)}</g>', attrs=' width="240"'), "Não reorganizar os elementos"),
]
wrongs = "".join(f'<figure class="tile wrong"><div class="wbox">{c}</div><figcaption><b>✕</b> {t}</figcaption></figure>' for c, t in wrong)

tree = """svg/            logótipos e símbolo em vetor (cor, negativo, mono azul/preto/branco) e ícones
png/            os mesmos em PNG transparente (logótipos a 2× e 6×, símbolos/ícones a 512 e 1024 px)
favicon/        favicon.svg, favicon.ico, PNG de 16/32/48 px, apple-touch-icon e android-chrome
redes-sociais/  foto de perfil 1080×1080, imagem de partilha 1200×630, capa 1500×500 (SVG + PNG)
guia-da-marca.html / .pdf   este guia"""

guide = f"""<!DOCTYPE html><html lang="pt"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1">
<title>BussTrack — Guia da marca</title>
<link href="https://fonts.googleapis.com/css2?family=Inter:wght@400;500;600;800&display=swap" rel="stylesheet">
<style>
*{{box-sizing:border-box}}
body{{margin:0;font-family:Inter,'Segoe UI',sans-serif;color:#0B1B2A;background:#F8FAFC;line-height:1.55;-webkit-print-color-adjust:exact;print-color-adjust:exact}}
.cover{{background:radial-gradient(circle at 25% 15%,#0D4F6D,#0B1B2A 70%);color:#fff;min-height:min(92vh,720px);display:flex;flex-direction:column;justify-content:center;align-items:center;gap:28px;padding:60px 24px}}
.cover p{{color:#94A3B8;letter-spacing:.3em;text-transform:uppercase;font-size:13px;margin:0}}
section{{max-width:1080px;margin:0 auto;padding:72px 32px 24px}}
h2{{font-size:13px;letter-spacing:.25em;text-transform:uppercase;color:#00A3C4;margin:0 0 6px}}
h3{{font-size:34px;font-weight:800;letter-spacing:-.02em;margin:0 0 14px;color:#0D4F6D}}
.lead{{max-width:680px;color:#475569;margin:0 0 32px}}
.grid{{display:grid;gap:18px;grid-template-columns:repeat(auto-fill,minmax(300px,1fr))}}
.grid.small{{grid-template-columns:repeat(auto-fill,minmax(190px,1fr))}}
.tile{{margin:0;border-radius:16px;padding:34px 28px 18px;display:flex;flex-direction:column;align-items:center;justify-content:center;gap:16px;min-height:190px;border:1px solid #E2E8F0}}
.tile figcaption{{font-size:12px;color:#64748B;align-self:flex-start}}
.tile[style*="#0B1B2A"] figcaption,.tile[style*="#0D4F6D"] figcaption{{color:#94A3B8}}
.parts{{display:grid;grid-template-columns:1fr 1fr 1fr;gap:18px}}
.parts .tile p{{font-size:14px;color:#475569;margin:0;align-self:flex-start}}
.space{{display:flex;justify-content:center;padding:30px;background:#fff;border-radius:16px;border:1px solid #E2E8F0}}
.space .box{{position:relative;padding:34px;outline:2px dashed #00B4D8;outline-offset:0}}
.space .box::after{{content:"";position:absolute;inset:34px;border:1px solid #CBD5E1}}
.space .x{{position:absolute;top:0;left:50%;transform:translateX(-50%);height:34px;display:flex;align-items:center;font-weight:800;color:#00A3C4}}
.min{{display:flex;gap:40px;align-items:flex-end;flex-wrap:wrap;margin-top:18px;background:#fff;border:1px solid #E2E8F0;border-radius:16px;padding:28px}}
.min div{{display:flex;flex-direction:column;gap:10px;font-size:12px;color:#64748B}}
.swatches{{display:grid;grid-template-columns:repeat(auto-fill,minmax(160px,1fr));gap:18px}}
.swatch{{background:#fff;border:1px solid #E2E8F0;border-radius:16px;overflow:hidden}}
.chip{{height:110px;display:flex;align-items:flex-end;padding:12px 14px;font-weight:600;font-size:14px}}
.swatch dl{{display:grid;grid-template-columns:auto 1fr;gap:2px 10px;margin:12px 14px 0;font-size:13px}}
.swatch dt{{color:#94A3B8}} .swatch dd{{margin:0;font-family:ui-monospace,Consolas,monospace}}
.swatch p{{font-size:12px;color:#64748B;margin:8px 14px 14px}}
.type{{background:#fff;border:1px solid #E2E8F0;border-radius:16px;padding:28px 32px;display:grid;gap:22px}}
.type .row{{display:grid;grid-template-columns:170px 1fr;gap:20px;align-items:baseline;border-bottom:1px solid #F1F5F9;padding-bottom:18px}}
.type .row:last-child{{border:0;padding:0}}
.type small{{color:#64748B;font-size:12px}}
.wrong .wbox{{height:120px;display:flex;align-items:center;justify-content:center;overflow:hidden}}
.wrong figcaption b{{color:#E11D48}}
.apps{{display:grid;grid-template-columns:1.4fr 1fr 1fr;gap:18px}}
.browser{{background:#E2E8F0;border-radius:12px;padding:10px 10px 0;width:100%}}
.browser .tab{{background:#fff;border-radius:8px 8px 0 0;display:flex;align-items:center;gap:8px;padding:9px 12px;width:72%;font-size:12px;white-space:nowrap;overflow:hidden}}
.browser .page{{background:#fff;height:70px}}
.phone{{display:flex;flex-direction:column;align-items:center;gap:6px;font-size:12px;color:#fff;background:linear-gradient(160deg,#334155,#0F172A);padding:26px 40px;border-radius:22px}}
.round{{width:120px;height:120px;border-radius:50%;overflow:hidden;box-shadow:0 0 0 4px #fff,0 4px 14px rgba(0,0,0,.15)}}
pre{{background:#0B1B2A;color:#E2E8F0;border-radius:16px;padding:24px 28px;font-size:13px;overflow:auto}}
footer{{text-align:center;color:#94A3B8;font-size:12px;padding:40px 0 60px}}
@media (max-width:760px){{.parts,.apps{{grid-template-columns:1fr}}}}
@page{{size:A4;margin:12mm}}
@media print{{body{{background:#fff}}.cover{{min-height:270mm}}section{{padding:0;break-before:page}}.grid,.swatches{{grid-template-columns:repeat(2,1fr)}}.grid.small{{grid-template-columns:repeat(3,1fr)}}.tile,.swatch{{break-inside:avoid}}}}
</style></head><body>

<header class="cover">{logo_h(VARIANTS["negativo"], attrs=' width="560" style="max-width:90vw"')}<p>Guia da marca · 2026</p></header>

<section><h2>01 · O logótipo</h2><h3>Um autocarro que sabe onde está</h3>
<p class="lead">O logótipo junta três ideias: o <b>autocarro</b> (o serviço), o <b>pin de localização</b> (saber onde ele está) e as <b>linhas de movimento</b> (em tempo real). O nome usa duas cores para separar as duas palavras: “Buss” em azul e “Track” em ciano.</p>
<div class="parts">
{card(svg("0 0 126 82", symbol("#0D4F6D", "#00B4D8"), attrs=' width="70%"'), label="Símbolo")}
{card(svg("0 0 290 50", wordmark(C, 0, 40, 46).split("<text x=\"2\"")[0], attrs=' width="90%"'), label="Nome")}
{card(f'<p style="font-weight:600;letter-spacing:.2em;font-size:12px;color:#5B7A8C;align-self:center">{TAGLINE}</p>', label="Slogan")}
</div></section>

<section><h2>02 · Versões</h2><h3>Horizontal, vertical e símbolo</h3>
<p class="lead">A versão <b>horizontal a cores</b> é a principal. A <b>negativa</b> serve para fundos escuros; as <b>monocromáticas</b> para impressão a uma cor, carimbos, bordados ou fundos de cor forte.</p>
<div class="grid">{versions}</div><div style="height:18px"></div>
<div class="grid">{verticals}</div><div style="height:18px"></div>
<div class="grid small">{symbols}</div><div style="height:18px"></div>
<div class="grid small">{icons}</div></section>

<section><h2>03 · Espaço e tamanho</h2><h3>Deixe o logótipo respirar</h3>
<p class="lead">À volta do logótipo deve haver sempre um espaço livre igual a <b>x</b>, a altura do pin. Nenhum texto, imagem ou margem entra nessa área.</p>
<div class="space"><div class="box"><span class="x">x</span>{logo_h(C, attrs=' width="480"')}</div></div>
<div class="min">
<div>{logo_h(C, attrs=' width="140"')}Horizontal: mín. 140 px · 35 mm</div>
<div>{logo_v(C, attrs=' width="90"')}Vertical: mín. 90 px · 22 mm</div>
<div>{simbolo(C, attrs=' width="32"')}Símbolo: mín. 32 px · 8 mm</div>
<div>{icone(ICONS["icone"], attrs=' width="16"')}Ícone: mín. 16 px</div>
</div></section>

<section><h2>04 · Cores</h2><h3>Paleta</h3>
<p class="lead">O azul e o ciano são as cores da marca. O ciano de texto (#00A3C4) é um pouco mais escuro para ler bem sobre branco.</p>
<div class="swatches">{swatches}</div></section>

<section><h2>05 · Tipografia</h2><h3>Inter</h3>
<p class="lead">Fonte gratuita (SIL Open Font License), disponível no Google Fonts. É a mesma do site.</p>
<div class="type">
<div class="row"><small>ExtraBold 800<br>Logótipo e títulos</small><span style="font-weight:800;font-size:44px;letter-spacing:-.02em;color:#0D4F6D">BussTrack</span></div>
<div class="row"><small>SemiBold 600 · espaçado<br>Slogan e etiquetas</small><span style="font-weight:600;letter-spacing:.22em;font-size:14px;color:#5B7A8C">{TAGLINE}</span></div>
<div class="row"><small>Regular 400<br>Texto corrido</small><span style="font-size:17px">Veja onde está o seu autocarro e quanto tempo falta para chegar à sua paragem.</span></div>
</div></section>

<section><h2>06 · Usos incorretos</h2><h3>O que não fazer</h3>
<p class="lead">Use sempre os ficheiros originais do kit, sem alterações.</p>
<div class="grid">{wrongs}</div></section>

<section><h2>07 · Aplicações</h2><h3>Em uso</h3>
<div class="apps">
{card(f'<div class="browser"><div class="tab">{icone(ICONS["icone"], attrs=' width="16"')} BussTrack — O seu autocarro, em tempo real</div><div class="page"></div></div>', label="Separador do navegador (favicon)")}
{card(f'<div class="phone">{icone(ICONS["icone"], attrs=' width="62"')}BussTrack</div>', label="Ícone da app")}
{card(f'<div class="round">{svg("0 0 1080 1080", SOCIAL["perfil-1080x1080"][2], attrs=' width="120"')}</div>', label="Foto de perfil")}
</div><div style="height:18px"></div>
{card(svg("0 0 1200 630", SOCIAL["partilha-1200x630"][2], attrs=' width="100%" style="border-radius:10px"'), label="Imagem de partilha (Open Graph) 1200×630")}
</section>

<section><h2>08 · Ficheiros</h2><h3>Conteúdo do kit</h3>
<pre>{tree}</pre>
<p class="lead">Os SVG com texto usam a fonte Inter. Para enviar a uma gráfica, converta o texto em contornos (Inkscape: Caminho → Objeto em caminho; Figma: Outline stroke / Flatten) ou use os PNG/PDF.</p>
</section>
<footer>BussTrack · by PrimeTech</footer>
</body></html>"""
gp = write("guia-da-marca.html", guide)
if "--no-png" not in sys.argv:
    edge("--no-pdf-header-footer", f"--print-to-pdf={os.path.join(OUT, 'guia-da-marca.pdf')}", url(gp))
print("ok")
