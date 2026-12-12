"""Shared reading of the repo's source for the lean-codebase checks."""
import ast
import functools
import re
import subprocess
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
TOKEN = re.compile(r"[A-Za-z_]\w*|\d+(?:\.\d+)?[fFdDmM]?|\S")
LEXEMES = re.compile(
    r'//[^\n]*|/\*.*?\*/|(?:\$@|@\$|@)"(?:[^"]|"")*"|\$?"(?:\\.|[^"\\\n])*"|\'(?:\\.|[^\'\\\n])+\'',
    re.S)
NOT_MEMBERS = {"if", "for", "foreach", "while", "switch", "catch", "using", "lock", "fixed", "return",
               "nameof", "typeof", "sizeof", "default", "when", "delegate", "new", "throw", "await"}


def git(*args):
    return subprocess.run(["git", *args], cwd=ROOT, capture_output=True, text=True, encoding="utf-8").stdout


def files(*suffixes, staged=False):
    listing = git("ls-files") if staged else git("ls-files", "-co", "--exclude-standard")
    return [p for p in listing.splitlines() if p.endswith(suffixes) and (ROOT / p).is_file()]


@functools.lru_cache(None)
def _unstaged():
    return set(git("diff", "--name-only").splitlines())


def read(path, staged=False):
    """A file's text in the working tree, or in the index when staged (only differing files are fetched)."""
    if staged and path in _unstaged():
        return git("show", ":" + path)
    return (ROOT / path).read_text(encoding="utf-8-sig", errors="replace")


def strip_cs(text, keep_strings=False):
    """C# with comments blanked, and string contents too unless keep_strings; line numbers survive."""
    def blank(m):
        s = m.group(0)
        if s.startswith("/"):
            return re.sub(r"[^\n]", " ", s)
        if keep_strings:
            return s
        return s[0] + re.sub(r"[^\n]", " ", s[1:-1]) + s[-1]
    return LEXEMES.sub(blank, text)


def _match(code, i, open_, close, step):
    depth = 0
    while 0 <= i < len(code):
        if code[i] == open_:
            depth += 1
        elif code[i] == close:
            depth -= 1
            if depth == 0:
                return i
        i += step
    return -1


def bodies(path, text):
    """(name, first line, body text, line count) for every method, constructor and local function."""
    if path.endswith(".py"):
        yield from _py_bodies(text)
        return
    code = strip_cs(text)
    for m in re.finditer(r"\)\s*(?:where\b[^{;]*)?\{", code):
        start = _match(code, m.start(), ")", "(", -1)
        head = code[:start].rstrip()
        if head.endswith(">"):
            head = code[:_match(code, len(head) - 1, ">", "<", -1)].rstrip()
        words = re.findall(r"[A-Za-z_]\w*", head[-120:])
        if not words or words[-1] in NOT_MEMBERS or (len(words) > 1 and words[-2] == "new"):
            continue
        brace = m.end() - 1
        end = _match(code, brace, "{", "}", 1)
        if end < 0:
            continue
        body = code[brace + 1:end]
        yield words[-1], code.count("\n", 0, brace) + 1, body, body.count("\n")


def _py_bodies(text):
    try:
        tree = ast.parse(text)
    except SyntaxError:
        return
    lines = text.splitlines()
    for node in ast.walk(tree):
        if isinstance(node, (ast.FunctionDef, ast.AsyncFunctionDef)):
            body = "\n".join(re.sub(r"#.*", "", l) for l in lines[node.body[0].lineno - 1:node.end_lineno])
            yield node.name, node.lineno, body, node.end_lineno - node.lineno


def tokens(body):
    return TOKEN.findall(body)
