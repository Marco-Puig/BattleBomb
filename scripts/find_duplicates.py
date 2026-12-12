"""Function bodies that are identical or nearly identical, in C# and Python.

  python scripts/find_duplicates.py            every pair in the repo (the sweep's inventory)
  python scripts/find_duplicates.py --staged   only pairs a staged body joins; fails if any
"""
import sys
from collections import defaultdict

from source import bodies, files, git, read, tokens

MIN_LINES = 5
NEAR = 0.8


def shingles(toks, k=5):
    return {tuple(toks[i:i + k]) for i in range(max(1, len(toks) - k + 1))}


def collect(staged):
    items = []
    for path in files(".cs", ".py", staged=staged):
        for name, line, body, length in bodies(path, read(path, staged)):
            if length >= MIN_LINES:
                toks = tokens(body)
                items.append((path, line, name, length, tuple(toks), shingles(toks)))
    return items


def touched(staged_paths):
    """Bodies in staged files that the HEAD version of the file did not already have."""
    new = set()
    for path in staged_paths:
        before = {tuple(tokens(b)) for _, _, b, _ in bodies(path, git("show", "HEAD:" + path))}
        new |= {(path, line) for _, line, b, _ in bodies(path, read(path, True)) if tuple(tokens(b)) not in before}
    return new


def pairs(items):
    exact = defaultdict(list)
    for item in items:
        exact[item[4]].append(item)
    for group in exact.values():
        for other in group[1:]:
            yield 1.0, group[0], other
    index = defaultdict(set)
    for i, item in enumerate(items):
        for s in item[5]:
            index[s].add(i)
    for i, a in enumerate(items):
        shared = defaultdict(int)
        for s in a[5]:
            for j in index[s]:
                if j > i:
                    shared[j] += 1
        for j, n in shared.items():
            b = items[j]
            score = n / len(a[5] | b[5])
            if NEAR <= score < 1.0 or (score == 1.0 and a[4] != b[4]):
                if not (a[0] == b[0] and abs(a[1] - b[1]) < max(a[3], b[3])):
                    yield score, a, b


def main(args):
    staged = "--staged" in args
    items = collect(staged)
    scope = touched([p for p in git("diff", "--cached", "--name-only", "--diff-filter=d").splitlines()
                     if p.endswith((".cs", ".py"))]) if staged else None
    found = sorted((p for p in pairs(items)
                    if scope is None or (p[1][0], p[1][1]) in scope or (p[2][0], p[2][1]) in scope),
                   key=lambda p: (-p[0], -p[1][3]))
    for score, a, b in found:
        print(f"{score:4.0%}  {a[0]}:{a[1]} {a[2]}  ~  {b[0]}:{b[1]} {b[2]}  ({a[3]} / {b[3]} lines)")
    print(f"{len(found)} pairs")
    return 1 if staged and found else 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
