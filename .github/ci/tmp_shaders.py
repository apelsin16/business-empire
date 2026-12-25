# Замінює шейдери TextMesh Pro в проєкті на ті, що йдуть з новою Unity
import os, sys
src, dst = sys.argv[1], "Assets/TextMesh Pro/"
have = {}
for root, _, files in os.walk("Assets"):
    for f in files:
        if f.endswith(".meta"):
            p = os.path.join(root, f)
            for line in open(p, encoding="utf8", errors="replace"):
                if line.startswith("guid:"):
                    have[line.split()[1]] = p[:-5]
for g in sorted(os.listdir(src)):
    d = os.path.join(src, g)
    if not os.path.isfile(d + "/pathname"):
        continue
    path = open(d + "/pathname").read().split("\n")[0]
    old = have.get(g)
    print("TMP", g, path, "|", old)
    if "/Shaders/" not in path or not os.path.isfile(d + "/asset") or not path.endswith((".shader", ".cginc", ".hlsl")):
        continue
    target = old or path
    os.makedirs(os.path.dirname(target), exist_ok=True)
    open(target, "wb").write(open(d + "/asset", "rb").read())
    if not old:
        open(target + ".meta", "wb").write(open(d + "/asset.meta", "rb").read())
    print("  written", target)
