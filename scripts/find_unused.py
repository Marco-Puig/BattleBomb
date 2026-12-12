"""Code, assets and docs that nothing refers to: the sweep's inventory, to be judged before deleting.

  python scripts/find_unused.py
"""
import re
from collections import Counter

from source import ROOT, bodies, files, read, strip_cs

UNITY_MESSAGES = set("""Awake Start Update LateUpdate FixedUpdate OnEnable OnDisable OnDestroy OnValidate Reset
OnGUI OnDrawGizmos OnDrawGizmosSelected OnApplicationQuit OnApplicationPause OnApplicationFocus OnBecameVisible
OnBecameInvisible OnTriggerEnter OnTriggerExit OnTriggerStay OnCollisionEnter OnCollisionExit OnCollisionStay
OnTransformParentChanged OnBeforeSerialize OnAfterDeserialize OnRenderObject OnWillRenderObject
OnParticleSystemStopped OnAnimatorMove OnRectTransformDimensionsChange CreateGUI OnInspectorGUI
OnSceneGUI OnPreprocessBuild OnPostprocessBuild""".split())
YAML = (".unity", ".prefab", ".asset", ".mat", ".controller", ".anim", ".playable", ".uxml", ".uss", ".lighting")
GUID = re.compile(r"[0-9a-f]{32}")


def main():
    sources = {p: read(p) for p in files(".cs")}
    code = {p: strip_cs(t, keep_strings=True) for p, t in sources.items()}
    yaml = "\n".join(read(p) for p in files(*YAML) if p.startswith(("Assets/", "ProjectSettings/")))
    words = Counter(re.findall(r"[A-Za-z_]\w*", "\n".join(code.values()) + yaml))
    used_guids = set(GUID.findall(yaml))

    declared = Counter()
    types, methods = [], []
    for path, text in code.items():
        for m in re.finditer(r"\b(?:class|struct|interface|enum)\s+([A-Za-z_]\w*)", text):
            declared[m.group(1)] += 1
            types.append((path, text.count("\n", 0, m.start()) + 1, m.group(1)))
        for name, line, _, _ in bodies(path, sources[path]):
            head = "\n".join(text.splitlines()[max(0, line - 4):line])
            if name in UNITY_MESSAGES or "override" in head or re.search(r"\[\w", head):
                continue
            declared[name] += 1
            methods.append((path, line, name))

    print("== types nothing refers to ==")
    for path, line, name in types:
        meta = (ROOT / (path + ".meta"))
        guid = GUID.search(meta.read_text()) if meta.exists() else None
        if words[name] <= declared[name] and not (guid and guid.group(0) in used_guids) \
                and not re.search(r"\[(MenuItem|Test|UnityTest)\b", sources[path]):
            print(f"{path}:{line} {name}")
    print("== methods nothing calls ==")
    for path, line, name in methods:
        if words[name] <= declared[name]:
            print(f"{path}:{line} {name}")

    print("== assets nothing references ==")
    stems = Counter(re.findall(r"[\w\-]+", "\n".join(code.values()) + "\n".join(read(p) for p in files(".py"))))
    for meta in files(".meta"):
        asset = ROOT / meta[:-5]
        if not meta.startswith("Assets/_BattleBomb/") or asset.is_dir() or asset.suffix in (".cs", ".asmdef", ".asmref"):
            continue
        guid = GUID.search((ROOT / meta).read_text())
        if guid and guid.group(0) not in used_guids and not stems[asset.stem] and not stems[asset.name]:
            print(meta[:-5])

    print("== docs nothing links to ==")
    texts = "\n".join(read(p) for p in files(".md", ".cs", ".py"))
    for doc in files(".md"):
        name = doc.rsplit("/", 1)[-1]
        if doc.startswith("docs/") and texts.count(name) == 0:
            print(doc)


if __name__ == "__main__":
    main()
