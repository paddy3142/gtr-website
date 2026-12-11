"""Route trail segments along OpenStreetMap paths where the GPX tracks are wrong or missing.

Writes osm-paths.json: {"a|b": [[lat, lon, ele], ...]}. build.ps1 uses these paths in place of the GPX for those segments.
Station positions are read from the C lines of build.ps1, so both scripts use the same coordinates.

  python osm-paths.py           route with the cached OSM extract (downloads it the first time)
  python osm-paths.py --fresh   download a new OSM extract first

Heights come from the SRTM 30 m terrain model (api.opentopodata.org) and are kept in osm-paths.json,
so a rerun only looks up points it has not seen.
"""
import heapq, json, math, os, re, sys, time, urllib.parse, urllib.request

HERE = os.path.dirname(os.path.abspath(__file__))
CACHE = os.path.join(HERE, 'osm-cache.json')          # git-ignored, about 2 MB
OUT = os.path.join(HERE, 'osm-paths.json')
BBOX = (-37.33, 142.46, -37.05, 142.63)
UA = {'User-Agent': 'gtr-trail-map-build/1.0'}

# Segments routed on OSM: (a, b, via, prefer, avoid)
#   via: points the route must pass, in order (lat, lon)
#   prefer: ways whose name contains one of these cost less, so the route keeps to them
#   avoid: OSM way ids the route may not use
ROUTES = [
    # Wonderland: the station is in the carpark; runners reach it on the Loop Walk, not the unnamed shortcut (way 397756999)
    ('j9', 'won', [], ['Wonderland Loop Walk'], [397756999]),
    ('won', 'j10', [(-37.151118, 142.503785)], ['Grand Canyon', 'Wonderland Loop Walk'], [397756999]),
    ('won', 'tur', [(-37.150753, 142.502628)], ['Turret Falls'], [397756999]),
    # Mt Rosea carpark: Mt Rosea Track from the trailhead, and Dellys Dell then the path north towards Sundial
    ('rosl', 'rosc', [], ['Mt Rosea Track'], []),
    ('rosc', 'j12', [(-37.178969, 142.504046)], ['Dellys Dell'], []),
    # Venus Baths: a short spur from the junction where the bridge path meets Wonderland Loop Walk
    ('j5', 'j6', [], [], []),
    ('j7', 'j6', [], [], []),
    ('j6', 'j8', [], ['Wonderland Loop Walk'], []),
    ('j6', 'ven', [], ['Venus Baths'], []),
    # Tandara Rd: the footbridge station is 50 m off the Boronia loop, which turns north on the path to Boronia Trail
    ('tan', 'jx', [], ['Fyans Creek Loop'], []),
    ('bmf', 'jx', [], ['Fyans Creek Loop'], []),
    ('jx', 'j15', [(-37.148761, 142.531158)], ['Boronia Trail'], []),
    ('jx', 'j16', [(-37.15105, 142.53210)], ['Boronia Trail'], []),
    # Boomerang Field to the footbridge on the west bank of Fyans Creek (not over the footbridge, which is the Boronia/Rosea route)
    ('bmf', 'tan', [], [], [420359172]),
    # Grampians Peaks Trail south to Duwul (Mt William carpark)
    ('j18', 'rrt', [], ['Grampians Peaks Trail'], []),
    ('rrt', 'dials', [], ['Grampians Peaks Trail'], []),
    ('dials', 'rmb', [], ['Grampians Peaks Trail'], []),
    ('rmb', 'duw', [], ['Grampians Peaks Trail'], []),
]

def dist(a, b):
    p1, p2 = math.radians(a[0]), math.radians(b[0]); dl = math.radians(b[1] - a[1])
    h = math.sin((p2 - p1) / 2) ** 2 + math.cos(p1) * math.cos(p2) * math.sin(dl / 2) ** 2
    return 2 * 6371000 * math.asin(math.sqrt(h))

def stations():
    st = {}
    for line in open(os.path.join(HERE, 'build.ps1'), encoding='utf-8'):
        m = re.match(r'C (\w+) (-?[\d.]+) (-?[\d.]+)', line)
        if m: st[m[1]] = (float(m[2]), float(m[3]))
    return st

def osm(fresh):
    if fresh or not os.path.exists(CACHE):
        q = '[out:json][timeout:120];(way["highway"](%s,%s,%s,%s););out body;>;out skel qt;' % BBOX
        req = urllib.request.Request('https://overpass-api.de/api/interpreter', urllib.parse.urlencode({'data': q}).encode(), UA)
        open(CACHE, 'wb').write(urllib.request.urlopen(req, timeout=300).read())
    d = json.load(open(CACHE, encoding='utf-8'))
    nodes = {e['id']: (e['lat'], e['lon']) for e in d['elements'] if e['type'] == 'node'}
    adj = {}
    for w in (e for e in d['elements'] if e['type'] == 'way'):
        name = w.get('tags', {}).get('name', '')
        for a, b in zip(w['nodes'], w['nodes'][1:]):
            if a in nodes and b in nodes:
                L = dist(nodes[a], nodes[b])
                adj.setdefault(a, []).append((b, L, w['id'], name)); adj.setdefault(b, []).append((a, L, w['id'], name))
    return nodes, adj

def nearest(nodes, adj, p):
    n = min((k for k in adj if abs(nodes[k][0] - p[0]) < .005), key=lambda k: dist(p, nodes[k]))
    if dist(p, nodes[n]) > 25: print(f'  warning: nearest OSM path to {p} is {dist(p, nodes[n]):.0f} m away')
    return n

def route(nodes, adj, a, b, prefer, avoid, k=4.0):
    D = {a: 0}; P = {}; h = [(0, a)]
    while h:
        c, u = heapq.heappop(h)
        if u == b: break
        if c > D[u]: continue
        for v, L, wid, name in adj.get(u, []):
            if wid in avoid: continue
            nc = c + L * (1 if any(s in name for s in prefer) else k)
            if nc < D.get(v, 1e18): D[v] = nc; P[v] = u; heapq.heappush(h, (nc, v))
    if b not in D: sys.exit(f'no OSM route between nodes {a} and {b}')
    path = [b]
    while path[-1] != a: path.append(P[path[-1]])
    return path[::-1]

def rdp(pts, tol=3.0):
    kx, ky = math.cos(math.radians(-37.15)) * 111320, 110540
    keep = [False] * len(pts); keep[0] = keep[-1] = True; st = [(0, len(pts) - 1)]
    while st:
        a, b = st.pop()
        if b <= a + 1: continue
        ax, ay, bx, by = pts[a][1] * kx, pts[a][0] * ky, pts[b][1] * kx, pts[b][0] * ky
        L = math.hypot(bx - ax, by - ay); bi, bd = -1, 0
        for i in range(a + 1, b):
            px, py = pts[i][1] * kx - ax, pts[i][0] * ky - ay
            d = math.hypot(px, py) if L < 1e-6 else abs(px * (by - ay) - py * (bx - ax)) / L
            if d > bd: bi, bd = i, d
        if bd > tol: keep[bi] = True; st += [(a, bi), (bi, b)]
    return [p for p, k in zip(pts, keep) if k]

def densify(pts, step=25):
    out = [pts[0]]
    for p, q in zip(pts, pts[1:]):
        n = max(1, math.ceil(dist(p, q) / step))
        out += [(p[0] + (q[0] - p[0]) * i / n, p[1] + (q[1] - p[1]) * i / n) for i in range(1, n + 1)]
    return out

def heights(pts, known):
    key = lambda p: '%.5f,%.5f' % p
    todo = sorted({key(p) for p in pts} - known.keys())
    for i in range(0, len(todo), 100):
        url = 'https://api.opentopodata.org/v1/srtm30m?locations=' + '|'.join(todo[i:i + 100])
        res = json.load(urllib.request.urlopen(urllib.request.Request(url, headers=UA), timeout=60))['results']
        for k, r in zip(todo[i:i + 100], res): known[k] = r['elevation']
        time.sleep(1.1)   # the public API allows one request a second
    return [known[key(p)] for p in pts]

def main():
    st = stations(); nodes, adj = osm('--fresh' in sys.argv)
    old = json.load(open(OUT)) if os.path.exists(OUT) else {}
    known = old.get('_heights', {})
    out = {}
    for a, b, via, prefer, avoid in ROUTES:
        stops = [nearest(nodes, adj, p) for p in [st[a], *via, st[b]]]
        path = []
        for x, y in zip(stops, stops[1:]):
            r = route(nodes, adj, x, y, prefer, set(avoid)); path += r if not path else r[1:]
        pts = [nodes[n] for n in path]
        pts[0], pts[-1] = st[a], st[b]      # end exactly on the stations
        dense = densify(pts)                 # heights every 25 m, so climb is counted along the way
        ele = heights(dense, known)
        simple = rdp([(p[0], p[1], e) for p, e in zip(dense, ele)])
        out[f'{a}|{b}'] = [[round(p[0], 6), round(p[1], 6), round(p[2])] for p in simple]
        km = sum(dist(p, q) for p, q in zip(pts, pts[1:])) / 1000
        print(f'{a}-{b}: {km:.2f} km, {len(simple)} points')
    out['_heights'] = known
    json.dump(out, open(OUT, 'w'), separators=(',', ':'))

if __name__ == '__main__':
    main()
