"""Independent check of every quotient order class in a coverage certificate."""

from collections import defaultdict
from functools import lru_cache
from sys import argv

from trees import rank_trees
from trees import free_count, shape


def edges(n, word):
    assert len(word) == n - 1
    group = list(range(n))
    result = []

    def find(v):
        while group[v] != v:
            v = group[v]
        return v

    for d, c in enumerate(word, 1):
        a = int(c, 24)
        b = a + d
        assert 0 <= a < b < n
        u, v = find(a), find(b)
        assert u != v
        group[u] = v
        result.append((a, b))
    return result


def normalized(n, pairs):
    starts = tuple(min(x, y) for x, y in pairs)
    inverse = tuple(n - 1 - max(x, y) for x, y in pairs)
    assert [abs(y - x) for x, y in pairs] == list(range(1, n))
    return min(starts, inverse)


@lru_cache(None)
def classes(n):
    directory = defaultdict(set)
    lookup = {}
    for adj in rank_trees(n):
        live = {x for x, row in enumerate(adj) if len(row) > 1}
        if any(len(set(adj[x]) & live) > 2 for x in live):
            continue
        E = sorted(
            ((i, j) for i in range(n) for j in adj[i] if i < j),
            key=lambda p: p[1] - p[0],
        )
        f = shape(n, E)
        u = normalized(n, E)
        directory[f].add(u)
        lookup[u] = f
    return directory, lookup


def check(n, file):
    h = n // 2
    q = n - h
    directory, lookup = classes(q)
    covered = set()
    used = set()
    modes = [0, 0]
    with open(file, encoding="utf-8-sig") as source:
        for line in source:
            targets = set()
            claims = set()
            for item in line.split():
                g, mode, word = item.split(".")
                assert mode in ("0", "1") and len(g) == q - 1
                modes[int(mode)] += 1
                T = edges(n, word)
                targets.add(shape(n, T))

                def project(x, mode=mode):
                    if x % 2 == 0 or mode == "0":
                        return x // 2
                    return h - 1 - x // 2

                projected = [(project(x), project(y)) for x, y in T[1::2]]
                u = normalized(q, projected)
                assert u == tuple(int(c, 16) for c in g) and u not in claims
                claims.add(u)
            assert len(targets) == 1
            f = targets.pop()
            assert f not in covered
            covered.add(f)
            source_shape = lookup[next(iter(claims))]
            assert directory[source_shape] == claims
            used.add(source_shape)
    assert len(covered) == free_count(n)
    print(n, len(covered), len(used), modes, flush=True)
    return len(covered), modes


if __name__ == "__main__":
    total = 0
    witnesses = [0, 0]
    for size in range(3, int(argv[2]) + 1):
        count, ways = check(size, argv[1] + str(size) + ".txt")
        total += count
        witnesses = [a + b for a, b in zip(witnesses, ways)]
    print("Total", total, witnesses, sum(witnesses))
