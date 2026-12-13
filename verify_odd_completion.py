"""Direct checks of the odd completion lemmas. Run with Python 3.10+."""

from collections import Counter
from itertools import product
from random import Random

from trees import rank_trees


def lifted_forests(n):
    h = n // 2
    for J in rank_trees(n - h):
        edges = [(i, j) for i, a in enumerate(J) for j in a if i < j]
        for bits in product(*[range(1 if j >= h else 2) for i, j in edges]):
            yield [(2 * i + b, 2 * j + b) for (i, j), b in zip(edges, bits)]


def candidates(n, restricted=False):
    rows = []
    for d in range(2 * (n // 2) - 1, 0, -2):
        row = []
        for i in range(n - d):
            if not restricted or -4 <= 2 * i + d - (2 * (n // 2) - 1) <= 2:
                row.append((i, i + d))
        rows.append(row)
    return rows


def root(p, x):
    while p[x] != x:
        x = p[x]
    return x


def put(p, x, y):
    i, j = root(p, x), root(p, y)
    if i == j:
        return -1
    p[i] = j
    return i


def join(n, edges):
    p = list(range(n))
    for x, y in edges:
        assert put(p, x, y) >= 0
    return p


def possible(p, rows):
    """Independent backtracking, without rank or subset tests."""
    if not rows:
        return True
    for x, y in rows[0]:
        i = put(p, x, y)
        if i >= 0:
            ok = possible(p, rows[1:])
            p[i] = i
            if ok:
                return True
    return False


def prefixes(p, rows):
    if not rows:
        return 0
    count = 1
    for x, y in rows[0]:
        i = put(p, x, y)
        if i >= 0:
            count += prefixes(p, rows[1:])
            p[i] = i
    assert count > 1 or len(rows) == 1 and possible(p, rows)
    return count


def ranks(p, rows, full):
    h = len(rows)

    def visit(P, start, t, r):
        for b in range(start, h):
            Q = P.copy()
            R = r + sum(put(Q, x, y) >= 0 for x, y in rows[b])
            assert R >= t + 1
            if full:
                assert R >= min(h, 2 * t)
                assert R >= min(b + 1, (h + 2) // 2)
            visit(Q, b + 1, t + 1, R)

    visit(p, 0, 0, 0)


def single_pins(p, rows):
    c = Counter()
    for b, row in enumerate(rows):
        for x, y in row:
            i = put(p, x, y)
            assert i >= 0
            all_rows = [row1 for a, row1 in enumerate(rows) if a != b]
            top = [row1 for a, row1 in enumerate(rows[:2]) if a != b]
            ok = possible(p, all_rows)
            assert possible(p, top) == ok
            c["pins"] += 1
            c["blocked"] += not ok
            p[i] = i
    return c


def verify(n):
    h = n // 2
    total = Counter()
    rows = candidates(n)
    short = candidates(n, True)
    for f in lifted_forests(n):
        p = join(n, f)
        assert sorted(y - x for x, y in f) == list(range(2, n, 2))
        ranks(p, rows, True)
        ranks(p, short, False)
        assert possible(p, short)
        total["forests"] += 1
        total["sets"] += 2**h - 1
        if n <= 11:
            total["prefixes"] += prefixes(p, rows)
            if h >= 4:
                total.update(single_pins(p, rows))
    return total


def sample_pins():
    rng = Random(871)
    counts = Counter()
    for n in range(16, 26):
        h = n // 2
        rows = candidates(n)
        for _ in range(250):
            # Grow a smaller graceful caterpillar in descending lengths.
            lo, hi = 0, n - h - 1
            J = [(lo, hi)]
            while hi - lo > 1:
                if rng.randrange(2):
                    hi -= 1
                else:
                    lo += 1
                J.append((lo, hi))
            F = []
            for x, y in J:
                b = rng.randrange(1 if y >= h else 2)
                F.append((2 * x + b, 2 * y + b))
            p = join(n, F)
            k = rng.randrange(2, h // 4 + 1)
            picked = set(rng.sample(range(h), k))
            if any(put(p, *rng.choice(rows[i])) < 0 for i in sorted(picked)):
                continue
            rest = [r for i, r in enumerate(rows) if i not in picked]
            top = [r for i, r in enumerate(rows[: 2 * k]) if i not in picked]
            ok = possible(p, rest)
            assert ok == possible(p, top)
            counts["multiple"] += 1
            counts["blocked_multiple"] += not ok
    return counts


def small_radius_failure():
    F = [(0, 12), (1, 11), (1, 9), (1, 7), (0, 4), (3, 5)]
    assert sorted(y - x for x, y in F) == list(range(2, 13, 2))
    join(7, [(x // 2, y // 2) for x, y in F])
    p = join(13, F)
    rows = [[(x, y) for x, y in row if abs(x + y - 12) <= 1] for row in candidates(13)]
    assert not possible(p, [rows[i] for i in (0, 3, 4)])
    assert possible(p, candidates(13, True))


if __name__ == "__main__":
    small_radius_failure()
    all_stats = Counter()
    for n in range(2, 15):
        stats = verify(n)
        all_stats.update(stats)
        print(n, dict(stats), flush=True)
    all_stats.update(sample_pins())
    print("Total", dict(all_stats), flush=True)
