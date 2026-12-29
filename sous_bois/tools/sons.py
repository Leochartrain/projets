"""Vraies voix : enregistrements de terrain de Wikimedia Commons, dont beaucoup viennent de xeno-canto (numero XC garde).
1) liste   : py -I tools/sons.py liste       -> donnees/sons/commons.json (auteur, licence, type de cri, lieu)
2) prendre : py -I tools/sons.py prendre     -> fichiers choisis dans donnees/sons/<espece>/
Licences ND refusees. Les choix se font dans CHOIX, apres lecture de la liste."""
import json, pathlib, re, sys, time, urllib.error, urllib.parse, urllib.request
R = pathlib.Path(__file__).resolve().parents[1]; OUT = R / "donnees/sons"; UA = {"User-Agent": "forest-walk/0.1 (personal non-commercial project)"}; J = OUT / "commons.json"
ESP = dict(rougegorge="Erithacus rubecula", merle="Turdus merula", grive="Turdus philomelos", troglodyte="Troglodytes troglodytes", pinson="Fringilla coelebs", fauvette="Sylvia atricapilla", pouillot="Phylloscopus collybita", charbonniere="Parus major", bleue="Cyanistes caeruleus", sittelle="Sitta europaea", epeiche="Dendrocopos major", picnoir="Dryocopus martius", coucou="Cuculus canorus", ramier="Columba palumbus", geai="Garrulus glandarius", hulotte="Strix aluco", buse="Buteo buteo", epervier="Accipiter nisus", chevreuil="Capreolus capreolus", cerf="Cervus elaphus", renard="Vulpes vulpes", sanglier="Sus scrofa", ecureuil="Sciurus vulgaris", grimpereau="Certhia brachydactyla", longuequeue="Aegithalos caudatus", corneille="Corvus corone", picvert="Picus viridis", roitelet="Regulus ignicapilla", nonnette="Poecile palustris", grosbec="Coccothraustes coccothraustes")
def ouvrir(url, attente=6.0):
    """Une requete a la fois, espacee, en respectant le delai demande par le serveur (429 / Retry-After)."""
    for k in range(5):
        try:
            time.sleep(attente); return urllib.request.urlopen(urllib.request.Request(url, headers=UA), timeout=90).read()
        except urllib.error.HTTPError as e:
            d = int(e.headers.get("Retry-After") or 30 * (k + 1)); print("  attente", e.code, d, "s", flush=True)
            if e.code not in (429, 503): raise
            time.sleep(d + 5)
    return b"{}"
def api(**p):
    p.update(format="json", maxlag=5); return json.loads(ouvrir("https://commons.wikimedia.org/w/api.php?" + urllib.parse.urlencode(p)))
net = lambda s: re.sub(r"\s+", " ", re.sub("<[^>]+>", " ", s or "")).strip()
def liste():
    d = json.loads(J.read_text(encoding="utf8")) if J.exists() else {}
    for nom, lat in ESP.items():
        if d.get(nom): continue
        L = []
        for q in (f'intitle:"{lat}" filetype:audio', f'"{lat}" XC filetype:audio'):
            r = api(action="query", generator="search", gsrsearch=q, gsrnamespace=6, gsrlimit=50, prop="imageinfo", iiprop="url|size|extmetadata", iiextmetadatafilter="LicenseShortName|Artist|ImageDescription")
            for p in r.get("query", {}).get("pages", {}).values():
                i = p["imageinfo"][0]; m = i["extmetadata"]; g = lambda k: net(m.get(k, {}).get("value"))
                if p["title"] not in [x["titre"] for x in L]: L.append(dict(titre=p["title"], url=i["url"], page=i.get("descriptionurl"), duree=round(i.get("duration", 0)), octets=i["size"], auteur=g("Artist"), licence=g("LicenseShortName"), texte=g("ImageDescription")))
        d[nom] = L; J.write_text(json.dumps(d, ensure_ascii=False, indent=0), encoding="utf8"); print(nom, len(L), flush=True)
CHOIX = {   # espece : enregistrements retenus (numero xeno-canto ou morceau du titre)
 "rougegorge": ["XC124862", "W1CDR0001425", "XC481465", "XC482938", "XC249306", "120401-132827", "XC178578", "XC507922", "XC509839"],
 "merle": ["W1CDR0001425 BD22", "XC125792", "XC483999", "XC561032", "XC541201", "XC550669", "XC546158", "XC546159", "XC479733"],
 "grive": ["XC527483", "XC541754", "XC541198", "Song Trush 6964", "XC107864"],
 "troglodyte": ["W1CDR0001461", "W1CDR0001470", "XC474428", "XC543697", "XC125791", "XC483802", "XC554784"],
 "pinson": ["W1CDR", "XC482887", "XC538284", "XC528744", "XC477972", "XC539300", "XC477974"],
 "fauvette": ["BD11", "XC478471", "XC542954", "XC543219", "XC546697", "W1CDR0001532"],
 "pouillot": ["W1CDR", "XC482888", "XC481470", "XC125867", "XC538928"],
 "charbonniere": ["W1CDR", "XC527981", "XC538934", "XC129643", "XC531168", "XC541197", "XC516949"],
 "bleue": ["XC541811", "XC539315", "XC131316", "W1CDR", "XC538743"],
 "sittelle": ["W1CDR0001520", "W1CDR0001532", "XC433160", "XC528003", "XC466459", "XC528002"],
 "epeiche": ["XC560950", "Dendrocopos major.ogg", "XC47350.mp3", "XC309807", "XC460852", "bettelnd"],
 "picnoir": ["XC108340", "XC311605", "XC407246", "spring call kuikui"],
 "picvert": ["W1CDR", "XC468402"],
 "coucou": ["W1CDR", "XC541195", "XC546155", "XC539049", "Cuculus canorus song"],
 "ramier": ["XC561877", "XC108354"],
 "geai": ["XC538282", "XC538961", "XC541675", "XC493584", "XC206059"],
 "hulotte": ["XC583836", "XC404476", "XC457399", "W1CDR0001427", "W1CDR0001519", "XC583835"],
 "buse": ["XC538277", "XC538678"], "epervier": ["Accipiter nisus.ogg"], "cerf": ["W1CDR"], "renard": ["W1CDR"],
 "grimpereau": ["XC543231", "XC475244"], "longuequeue": ["XC114614.mp3", "XC561015"], "corneille": ["XC24828", "XC483801"], "roitelet": ["XC538253", "XC545837"], "nonnette": ["Poecile palustris"],
}
def prendre():
    d = json.loads(J.read_text(encoding="utf8")); n = 0
    for nom, L in CHOIX.items():
        for cle in L:
            x = next((x for x in d[nom.split(".")[0]] if cle in x["titre"]), None)
            if not x: print("ABSENT", nom, cle); continue
            if "ND" in x["licence"]: print("REFUSE", cle, x["licence"]); continue
            f = OUT / nom.split(".")[0] / (re.sub(r"[^A-Za-z0-9]+", "_", cle) + pathlib.Path(urllib.parse.urlparse(x["url"]).path).suffix.lower()); f.parent.mkdir(exist_ok=True)
            if f.exists(): continue
            try: f.write_bytes(ouvrir(x["url"], 12.0)); n += 1
            except Exception as e: print("ECHEC", nom, cle, e, flush=True); time.sleep(5)
    print(n, "fichiers", flush=True)
if __name__ == "__main__":
    sys.stdout.reconfigure(encoding="utf8", errors="replace"); (liste if "liste" in sys.argv else prendre)()
