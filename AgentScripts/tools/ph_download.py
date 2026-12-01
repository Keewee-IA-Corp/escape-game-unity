# Téléchargement d'assets CC0 Poly Haven (données uniquement, rien n'est exécuté).
import json, os, sys, urllib.request
OUT = sys.argv[1]
UA = {"User-Agent": "unity-escape-game-asset-fetch/1.0"}
def get(url):
    with urllib.request.urlopen(urllib.request.Request(url, headers=UA), timeout=120) as r:
        return r.read()
def save(url, path):
    os.makedirs(os.path.dirname(path), exist_ok=True)
    if os.path.exists(path): return os.path.getsize(path)
    data = get(url); open(path, "wb").write(data); return len(data)
TEX = ["forest_ground_04","mossy_rock","rock_surface","japanese_cedar_planks","dark_wooden_planks",
       "hinoki_planks","sakura_bark","japanese_zelkova_bark","grey_roof_tiles","tatami_mat","white_plaster_rough_01",
       "lichen_rock","coast_sand_01"]
MODELS = ["rock_moss_set_01","rock_moss_set_02","shrub_02","fern_02"]
HDRI = ["table_mountain_2_puresky"]
credits = {}
total = 0
for a in TEX + MODELS + HDRI:
    info = json.loads(get("https://api.polyhaven.com/info/" + a))
    files = json.loads(get("https://api.polyhaven.com/files/" + a))
    credits[a] = {"name": info.get("name"), "authors": list(info.get("authors", {}).keys()), "type": info.get("type")}
    d = os.path.join(OUT, a)
    if a in HDRI:
        total += save(files["hdri"]["2k"]["hdr"]["url"], os.path.join(d, a + "_2k.hdr"))
        continue
    for m in ["Diffuse", "nor_gl", "arm"]:
        if m in files and "1k" in files[m]:
            f = files[m]["1k"].get("jpg") or files[m]["1k"].get("png")
            if f: total += save(f["url"], os.path.join(d, os.path.basename(f["url"])))
    if a in MODELS:
        f = files["fbx"]["1k"]["fbx"]
        total += save(f["url"], os.path.join(d, os.path.basename(f["url"])))
        for rel, inc in f.get("include", {}).items():
            if rel.endswith(".exr"): continue  # normale déjà prise en JPG
            total += save(inc["url"], os.path.join(d, os.path.basename(rel)))
    print(a, "ok", flush=True)
json.dump(credits, open(os.path.join(OUT, "credits.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=1)
print("TOTAL MB", round(total / 1048576, 1))
