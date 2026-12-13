def rank_trees(n):
    groups=list(range(n))
    adj=[[] for _ in groups]
    def find(x):
        while groups[x]!=x:
            x=groups[x]
        return x
    def generate(d):
        if d==0:
            yield adj
            return
        for x in range(n-d):
            y=x+d
            a,b=find(x),find(y)
            if a==b:
                continue
            groups[a]=b
            adj[x].append(y)
            adj[y].append(x)
            yield from generate(d-1)
            adj[y].pop()
            adj[x].pop()
            groups[a]=a
    yield from generate(n-1)

from functools import lru_cache


def shape(n, edges):
    adj = [[] for _ in range(n)]
    for x, y in edges:
        adj[x].append(y)
        adj[y].append(x)

    def rooted(x, p):
        return tuple(sorted(rooted(y, x) for y in adj[x] if y != p))

    degrees = list(map(len, adj))
    fringe = [x for x in range(n) if degrees[x] == 1]
    count = n
    while count > 2:
        count -= len(fringe)
        more = []
        for v in fringe:
            for w in adj[v]:
                degrees[w] -= 1
                if degrees[w] == 1:
                    more.append(w)
        fringe = more
    assert len(fringe) in (1, 2)
    return min(rooted(x, -1) for x in fringe)


@lru_cache(None)
def rooted_count(n):
    if n == 1:
        return 1
    return sum(
        rooted_count(n - i)
        * sum(d * rooted_count(d) for d in range(1, i + 1) if i % d == 0)
        for i in range(1, n)
    ) // (n - 1)


def free_count(n):
    doubles = sum(rooted_count(i) * rooted_count(n - i) for i in range(1, n))
    return (
        rooted_count(n) - (doubles - (rooted_count(n // 2) if n % 2 == 0 else 0)) // 2
    )
