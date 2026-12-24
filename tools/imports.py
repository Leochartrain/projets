"""Ecrit les reglages d'import Godot (compression, mipmaps) pour les images qui n'en ont pas encore.
Usage : py -I tools/imports.py [--force] [--fin]   (--fin : compression BC7, plus lente et plus fine)"""
import pathlib, sys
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
compress/normal_map=2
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
n = 0
for f in (R / "assets").rglob("*"):
    if f.suffix not in (".png", ".webp", ".jpg"): continue
    i = f.with_name(f.name + ".import")
    if i.exists() and not force: continue
    numero = f.stem.endswith("_rameau_i"); brut = numero or f.stem in ("taches", "bruit"); i.write_text((M.replace("mipmaps/generate=true", "mipmaps/generate=false") if numero else M) % (f.relative_to(R).as_posix(), 0 if brut else 2, "true" if fin and not brut else "false")); n += 1
print(n, "reglages ecrits")
