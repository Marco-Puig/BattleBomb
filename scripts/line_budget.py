"""Lines per folder against scripts/line_budget.json, counted in the git index (what a commit holds).

  python scripts/line_budget.py              fail if any folder is over its budget
  python scripts/line_budget.py --tighten    lower every budget a folder has shrunk below
  python scripts/line_budget.py --raise X    set folder X's budget to its count (say why in the commit)
"""
import json
import sys

from source import ROOT, git

BUDGETS = ROOT / "scripts" / "line_budget.json"
CODE = (".cs", ".shader", ".hlsl", ".uss", ".uxml")
FOLDERS = {
    "Core": ("Assets/_BattleBomb/Core/", CODE),
    "Gameplay": ("Assets/_BattleBomb/Gameplay/", CODE),
    "Presentation": ("Assets/_BattleBomb/Presentation/", CODE),
    "UI": ("Assets/_BattleBomb/UI/", CODE),
    "Platform": ("Assets/_BattleBomb/Platform/", CODE),
    "Editor": ("Assets/_BattleBomb/Editor/", CODE),
    "Tests/EditMode": ("Assets/_BattleBomb/Tests/EditMode/", CODE),
    "Tests/PlayMode": ("Assets/_BattleBomb/Tests/PlayMode/", CODE),
    "ArtSource": ("ArtSource/", (".py",)),
    "design": ("design/", (".py", ".html", ".css", ".md")),
    "docs": ("docs/", (".md",)),
    "scripts": ("scripts/", (".py",)),
}


def counts():
    totals = dict.fromkeys(FOLDERS, 0)
    for line in git("grep", "--cached", "-I", "-c", "-e", "").splitlines():
        path, _, n = line.rpartition(":")
        for name, (prefix, suffixes) in FOLDERS.items():
            if path.startswith(prefix) and path.endswith(suffixes):
                totals[name] += int(n)
    return totals


def main(args):
    now = counts()
    budgets = json.loads(BUDGETS.read_text()) if BUDGETS.exists() else dict(now)
    if "--tighten" in args:
        budgets = {k: min(v, now[k]) for k, v in budgets.items()}
    if "--raise" in args:
        name = args[args.index("--raise") + 1]
        budgets[name] = now[name]
    BUDGETS.write_text(json.dumps(budgets, indent=2) + "\n")
    over = False
    for name, n in now.items():
        budget = budgets.get(name, n)
        mark = "OVER" if n > budget else ("under" if n < budget else "")
        over |= n > budget
        print(f"{name:16} {n:7} / {budget:7}  {mark}")
    print(f"{'total':16} {sum(now.values()):7} / {sum(budgets.values()):7}")
    return 1 if over else 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
