"""Releve l'auteur, la licence et la description de chaque modele d'animal sur sa page Sketchfab -> donnees/animaux/licences.json"""
import json, pathlib, sys, time, urllib.request, gzip
sys.path.insert(0, str(pathlib.Path(__file__).parent)); from animaux import L, OUT
ch = json.loads(gzip.open(OUT / "object-paths.json.gz").read()); J = OUT / "licences.json"; d = json.loads(J.read_text(encoding="utf8")) if J.exists() else {}
sys.stdout.reconfigure(encoding="utf8", errors="replace")
for nom, uid in L.items():
    if nom in d: continue
    u = [k for k in ch if k.startswith(uid)][0]
    try: r = json.load(urllib.request.urlopen(urllib.request.Request(f"https://api.sketchfab.com/v3/models/{u}", headers={"User-Agent": "curl"}), timeout=30)); d[nom] = dict(uid=u, nom=r["name"], auteur=r["user"]["displayName"], page=r["viewerUrl"], licence=(r.get("license") or {}).get("label"), texte=(r.get("description") or "")[:500]); print(nom, "|", r["name"], "|", d[nom]["auteur"], "|", d[nom]["licence"], "|", d[nom]["texte"][:160].replace("\n", " "), flush=True)
    except Exception as e: print(nom, u, "ECHEC", e, flush=True)
    time.sleep(.7)
J.write_text(json.dumps(d, ensure_ascii=False, indent=1), encoding="utf8")
