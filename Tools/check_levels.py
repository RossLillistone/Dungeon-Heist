"""Checks every level file: layout is valid, everything is reachable, and a path
exists that takes the treasure and gets out without any guard ever seeing you."""
import sys, glob, math, heapq
import numpy as np
CELL = 2.0; SUB = 2              # solver works on a 1-unit grid
STEP = 1.0; SPEED = 5.0; DT = STEP / SPEED

def parse(p):
    L = {"guards": [], "map": []}; m = False
    for line in open(p).read().split("\n"):
        if m:
            if line.strip(): L["map"].append(line.rstrip())
            continue
        if line.strip() == "map:": m = True
        elif line.startswith("guard:"):
            a, b = line[6:].split("|")
            pts = [tuple(map(int, q.split(","))) for q in a.split()]
            o = dict(zip(b.split()[::2], map(float, b.split()[1::2])))
            L["guards"].append((pts, o))
        elif ":" in line:
            k, v = line.split(":", 1); L[k] = v.strip()
    w = max(map(len, L["map"])); L["map"] = [r.ljust(w) for r in L["map"]]
    return L

SOLID = set("# oc")
def check(p):
    L = parse(p); M = L["map"] = [r.replace("t", "#") for r in L["map"]]; H = len(M); W = len(M[0])
    at = lambda ch: [(c, r) for r in range(H) for c in range(W) if M[r][c] == ch]
    for ch in "PET": assert len(at(ch)) == 1, (p, ch, at(ch))
    for r in range(H):
        for c in range(W):
            if M[r][c] not in "# ":
                for dr in (-1, 0, 1):
                    for dc in (-1, 0, 1):
                        rr, cc = r + dr, c + dc
                        assert 0 <= rr < H and 0 <= cc < W and M[rr][cc] != " ", (p, "leak", c, r)
    door, key = at("D"), at("K")
    assert bool(door) == bool(key)
    # half-cell grid of walkable points (0.5 clearance from solids)
    N, Q = H * 2 * 2, W * 2 * 2   # 0.5-unit sampling for solidity
    def solid_at(x, y, closed):
        c, r = int(x // CELL), int(y // CELL)
        if not (0 <= r < H and 0 <= c < W): return True
        ch = M[r][c]
        if ch in "# ": return True
        fx, fy = x - (c + .5) * CELL, y - (r + .5) * CELL
        if ch == "o": return max(abs(fx), abs(fy)) < .7
        if ch == "c": return max(abs(fx), abs(fy)) < .8
        if ch == "D": return closed
        return False
    def walk(closed):
        g = np.zeros((H * 2, W * 2), bool)
        for j in range(H * 2):
            for i in range(W * 2):
                x, y = i + .5, j + .5
                # radius 0.5 body: check corners slightly inside
                g[j, i] = not any(solid_at(x + a, y + b, closed) for a in (-.45, .45, 0) for b in (-.45, .45, 0))
        return g
    wc, wo = walk(True), walk(False)
    def cellpt(c): return (c[1] * 2, c[0] * 2)   # node index j,i (either half works)
    def bfs(g, s, clear=False):
        D = {s: 0}; q = [s]
        while q:
            n = []
            for (j, i) in q:
                for a in (-1, 0, 1):
                    for b in (-1, 0, 1):
                        k = (j + a, i + b)
                        if (a or b) and g[k] and g[j + a, i] and g[j, i + b] and k not in D:
                            D[k] = D[(j, i)] + math.hypot(a, b); n.append(k)
            q = n
        return D
    def path(g, s, t):   # dijkstra
        D = {s: 0}; P = {}; h = [(0, s)]
        while h:
            d, u = heapq.heappop(h)
            if u == t: break
            if d > D[u]: continue
            j, i = u
            for a in (-1, 0, 1):
                for b in (-1, 0, 1):
                    k = (j + a, i + b)
                    if (a or b) and g[k] and g[j + a, i] and g[j, i + b]:
                        nd = d + math.hypot(a, b)
                        if nd < D.get(k, 1e9): D[k] = nd; P[k] = u; heapq.heappush(h, (nd, k))
        assert t in D, (p, "guard cannot reach", s, t)
        out = [t]
        while out[-1] != s: out.append(P[out[-1]])
        return out[::-1]
    start, exit_, tre = [cellpt(at(c)[0]) for c in "PET"]
    R0 = bfs(wc, start)
    if door:
        assert cellpt(key[0]) in R0, (p, "key unreachable")
        assert tre not in R0, (p, "door can be bypassed")
    assert tre in bfs(wo, start)
    # guard timelines
    T = int(150 / DT); tl = []
    for pts, o in L["guards"]:
        for c, r in pts: assert M[r][c] not in "# ocD", (p, "waypoint in solid", c, r, M[r][c])
        nodes = [cellpt(q) for q in pts]; sp = o.get("patrol", 2)
        poly = []
        for k in range(len(nodes)):
            seg = path(wc, nodes[k], nodes[(k + 1) % len(nodes)])
            poly += seg[:-1]
        poly.append(poly[0])
        X = np.array([(i + .5, j + .5) for j, i in poly])
        sl = np.hypot(*np.diff(X, axis=0).T); cum = np.concatenate([[0], np.cumsum(sl)])
        t = np.arange(T) * DT * sp % cum[-1]
        px = np.interp(t, cum, X[:, 0]); py = np.interp(t, cum, X[:, 1])
        k = np.clip(np.searchsorted(cum, t, "right") - 1, 0, len(sl) - 1)
        d = np.diff(X, axis=0); ang = np.arctan2(d[k, 1], d[k, 0])
        # turn at 180 deg/s
        a = ang[0]; A = np.zeros(T); mx = math.pi * DT
        for n in range(T):
            df = (ang[n] - a + math.pi) % (2 * math.pi) - math.pi
            a += max(-mx, min(mx, df)); A[n] = a
        tl.append((px, py, A, o.get("view", 5) , o.get("angle", 90), cum[-1] / sp))
    JJ, II = np.nonzero(wo); PX, PY = II + .5, JJ + .5
    # line of sight table via sampling
    fine = np.array([[solid_at((i + .5) / 4, (j + .5) / 4, True) for i in range(W * 8)] for j in range(H * 8)])
    def seen(n, margin=.25):
        bad = np.zeros(len(PX), bool)
        for px, py, A, v, an, _ in tl:
            dx, dy = PX - px[n], PY - py[n]; d = np.hypot(dx, dy)
            df = np.abs((np.arctan2(dy, dx) - A[n] + math.pi) % (2 * math.pi) - math.pi)
            cand = ((d < v + margin) & (df < math.radians(an / 2 + 5))) | (d < 1.4)
            for q in np.nonzero(cand & ~bad)[0]:
                s = np.linspace(0, 1, max(2, int(d[q] * 5)))
                if not fine[((py[n] + dy[q] * s) * 4).astype(int), ((px[n] + dx[q] * s) * 4).astype(int)].any(): bad[q] = True
        return bad
    # time-expanded flood, stages: 0 none, 1 key, 2 treasure
    need = [cellpt(key[0])] if key else []
    need += [tre]
    grids = ([wc, wo, wo] if key else [wo, wo])
    F = [np.zeros_like(wo) for _ in range(len(need) + 1)]; F[0][start] = True
    near = lambda g, n: g[max(0, n[0] - 1):n[0] + 2, max(0, n[1] - 1):n[1] + 2].any()
    ok = None; cover = 0; cells = len(PX)
    for n in range(T):
        b = seen(n); cover += b.mean(); mask = np.ones_like(wo); mask[JJ, II] = ~b
        for s in range(len(F)):
            f = F[s]; g = f.copy()
            g[1:] |= f[:-1]; g[:-1] |= f[1:]; g[:, 1:] |= f[:, :-1]; g[:, :-1] |= f[:, 1:]
            F[s] = g & grids[s] & mask
            if s < len(need) and F[s][need[s]]: F[s + 1][need[s]] = True
        if F[-1][exit_]: ok = n * DT; cover /= n + 1; break
    walkd = bfs(wo, start)[tre]
    print(f"{L['name']:22s} {W*2}x{H*2}u guards {len(tl)} route laps {[round(x[5]) for x in tl]}s  unseen run {'IMPOSSIBLE' if ok is None else f'{ok:.0f}s'}  watched {cover*100:.0f}%  distance {walkd:.0f}u")
    return ok is not None
if __name__ == "__main__":
    fs = sys.argv[1:] or sorted(glob.glob(__file__.replace("Tools/check_levels.py", "Assets/Levels/Level_*.txt")))
    sys.exit(not all([check(f) for f in fs]))
