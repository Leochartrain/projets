"""Ecrit les reglages d'import Godot (compression, mipmaps) pour les images qui n'en ont pas encore.
Usage : py -I tools/imports.py [--force] [--fin]   (--fin : compression BC7 partout, plus lente et plus fine)
Un relief (_n) sans canal alpha ne porte que la normale xy : BC5. En BC3, des canaux sans rapport entre eux donnaient des carres visibles au soleil rasant (erreur 15 a 23 sur 255)."""
import pathlib, re, sys
R = pathlib.Path(__file__).resolve().parents[1] / "game"; force = "--force" in sys.argv; fin = "--fin" in sys.argv
M = '''[remap]

importer="texture"
type="CompressedTexture2D"

[deps]

source_file="res://%s"

[params]

compress/mode=%d
compress/high_quality=%s
compress/lossy_quality=0.7
compress/uastc_level=0
compress/rdo_quality_loss=0.0
compress/hdr_compression=1
compress/normal_map=%d
compress/channel_pack=0
mipmaps/generate=true
mipmaps/limit=-1
roughness/mode=1
roughness/src_normal=""
process/channel_remap/red=0
process/channel_remap/green=1
process/channel_remap/blue=2
process/channel_remap/alpha=3
process/fix_alpha_border=false
process/premult_alpha=false
process/normal_map_invert_y=false
process/hdr_as_srgb=false
process/hdr_clamp_exposure=false
process/size_limit=0
detect_3d/compress_to=0
'''
def relief(f):
    if not f.stem.endswith("_n") or f.suffix != ".webp": return False
    b = f.read_bytes()[:25]; return b[12:16] == b"VP8L" and not (int.from_bytes(b[21:25], "little") >> 28) & 1
n = 0
for f in (R / "assets").rglob("*"):
    if f.suffix not in (".png", ".webp", ".jpg"): continue
    i = f.with_name(f.name + ".import")
    if i.exists() and not force:
        if relief(f) and "compress/normal_map=1" not in (t := i.read_text(encoding="utf8")): i.write_text(re.sub("compress/high_quality=\\w+", "compress/high_quality=false", re.sub("compress/normal_map=\\d", "compress/normal_map=1", t)), encoding="utf8"); n += 1
        continue
    numero = f.stem.endswith("_rameau_i"); brut = numero or f.stem in ("taches", "bruit"); i.write_text((M.replace("mipmaps/generate=true", "mipmaps/generate=false") if numero else M) % (f.relative_to(R).as_posix(), 0 if brut else 2, "true" if fin and not brut and not relief(f) else "false", 1 if relief(f) else 2)); n += 1
print(n, "reglages ecrits")
