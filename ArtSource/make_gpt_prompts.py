# Builds ArtSource/GPT_PROMPTS.md from the briefs, in the order the prompts must be run.
# The briefs stay the only place a prompt is written; rerun this after changing one:
#   python ArtSource/make_gpt_prompts.py          rebuild, ticking steps whose result exists
#   python ArtSource/make_gpt_prompts.py --sort   first move results from the inbox to their folders
import datetime
import os
import re
import shutil
import sys

ROOT = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.dirname(ROOT)
RAW = 'ArtSource/{}/AI/_raw/{}'
INBOX = 'ArtSource/_raw'

# (title, note, number of the first step, steps). A finished phase leaves this list; its prompts stay in
# the briefs, and step numbers are never reused.
STYLE, WEAPONS, MUSIC = '_style/chapter-1.md', 'weapons/brief.md', 'audio/music/brief.md'
PHASES = [
    ('New aliens, and three small fixes', 'The fixes are edits: go back to the chat that made the picture and paste '
     'them. Save under the new name, so the first version stays.', 80, [
        (STYLE, 'Fix the crown', RAW.format('_style', 'ch1-crown-2.png')),
        (STYLE, 'Aliens again', RAW.format('_style', 'ch1-alien-2.png')),
        (STYLE, 'Fix the slime sizes', RAW.format('_style', 'ch1-slime-family-2.png')),
        (STYLE, 'Fix the knights', RAW.format('_style', 'ch1-knights-a-2.png')),
    ]),
    ('Chapter 1: the slimes and the champion', 'Pictures to pick from, before any real game art. One chat for '
     'these four; each one attaches your pick from the one before.', 66, [
        (STYLE, 'Slime looks', RAW.format('_style', 'ch1-slime-looks.png')),
        (STYLE, 'Slime elements', RAW.format('_style', 'ch1-slime-elements.png')),
        (STYLE, 'Slime family', RAW.format('_style', 'ch1-slime-family.png')),
        (STYLE, 'The champion', RAW.format('_style', 'ch1-champion.png')),
    ]),
    ('Chapter 1: the crown and the alien', 'One chat. The crown first: the alien holds it.', 70, [
        (STYLE, "The king's crown", RAW.format('_style', 'ch1-crown.png')),
        (STYLE, 'The alien soldier', RAW.format('_style', 'ch1-alien.png')),
    ]),
    ('Ash, Quake, Frost and Gust', 'One chat, and nothing to wait for. Run both takes, then choose between them or '
     'mix them.', 72, [
        (STYLE, 'The four knights, take A', RAW.format('_style', 'ch1-knights-a.png')),
        (STYLE, 'The four knights, take B', RAW.format('_style', 'ch1-knights-b.png')),
    ]),
    ('Chapter 1: the places', 'After the slimes, because they are in every picture. The village and the pit share a '
     'chat.', 74, [
        (STYLE, 'The village', RAW.format('_style', 'ch1-village.png')),
        (STYLE, 'Inside the big slime', RAW.format('_style', 'ch1-inside-slime.png')),
        (STYLE, 'The pit', RAW.format('_style', 'ch1-pit.png')),
    ]),
    ('The prelude: the king', 'After the crown.', 77, [
        (STYLE, 'The king and his butler', RAW.format('_style', 'ch1-king.png')),
    ]),
    ('Your own swords, redrawn', 'One chat, and nothing to wait for.', 78, [
        (WEAPONS, "Balon's Sword", RAW.format('weapons', 'balons-sword.png')),
        (WEAPONS, "The gear you can't have", RAW.format('weapons', 'godly-gear.png')),
    ]),
    ('Temporary music (on hold until the story is finished)', 'ChatGPT cannot make audio yet (September 2026). '
     'Paste these into the music tool you use; see the note in ArtSource/audio/music/brief.md.', 51, [
        (MUSIC, 'Title theme', 'ArtSource/audio/music/title-theme/AI/_raw/'),
        (MUSIC, 'Checkpoint room', 'ArtSource/audio/music/checkpoint-room/AI/_raw/'),
        (MUSIC, 'Stage loop', 'ArtSource/audio/music/stage-fixture/AI/_raw/'),
        (MUSIC, 'Boss loop', 'ArtSource/audio/music/boss-temp/AI/_raw/'),
        (MUSIC, 'Sting: stage clear', 'ArtSource/audio/music/sting-stage-clear/AI/_raw/'),
        (MUSIC, 'Sting: wipe', 'ArtSource/audio/music/sting-wipe/AI/_raw/'),
        (MUSIC, 'Sting: level up', 'ArtSource/audio/music/sting-level-up/AI/_raw/'),
    ]),
]


def section(text, heading):
    match = re.search(r'^## ' + re.escape(heading) + r'.*?$(.*?)(?=^## |\Z)', text, re.M | re.S)
    if not match:
        raise SystemExit('No section starting "## %s"' % heading)
    return re.sub(r'^\d+\.\s*', '', match.group(0).splitlines()[0][3:]), match.group(1)


def field(body, name):
    match = re.search(r'\*\*' + name + r'[^*]*?:\*\*\s*(.+?)(?=\n\*\*|\n\n|\Z)', body, re.S)
    return ' '.join(match.group(1).split()) if match else None


def inbox_name(save_as):
    parts = save_as.rstrip('/').split('/')
    return parts[-3] if save_as.endswith('/') else os.path.splitext(parts[-1])[0]


def filed(save_as):
    path = os.path.join(REPO, save_as)
    if save_as.endswith('/'):
        return os.path.isdir(path) and any(os.scandir(path))
    return os.path.exists(path)


def in_inbox(save_as):
    folder = os.path.join(REPO, INBOX)
    if os.path.isdir(folder):
        for entry in os.scandir(folder):
            if entry.is_file() and os.path.splitext(entry.name)[0] == inbox_name(save_as):
                return entry.path
    return None


def is_done(save_as):
    return filed(save_as) or in_inbox(save_as) is not None


def sort_inbox():
    for _, _, _, entries in PHASES:
        for _, _, save_as in entries:
            found = in_inbox(save_as)
            if filed(save_as) or not found:
                continue
            if save_as.endswith('/'):
                dest = os.path.join(REPO, save_as, os.path.basename(found))
            else:
                dest = os.path.join(REPO, os.path.dirname(save_as), inbox_name(save_as) + os.path.splitext(found)[1])
            os.makedirs(os.path.dirname(dest), exist_ok=True)
            shutil.move(found, dest)
            print('filed', os.path.relpath(found, REPO), '->', os.path.relpath(dest, REPO))


def save_line(save_as):
    if save_as.endswith('/'):
        name = '`%s.mp3` (or `.wav`)' % inbox_name(save_as)
    else:
        name = '`%s`' % os.path.basename(save_as)
    return '- **Save as:** %s in `%s/`' % (name, INBOX)


def prompt_of(body):
    match = re.search(r'```\n(.*?)\n```', body, re.S)
    if not match:
        raise SystemExit('No prompt block')
    return match.group(1)


if '--sort' in sys.argv:
    sort_inbox()

steps = []
for title, note, first, entries in PHASES:
    for number, (brief, heading, save_as) in enumerate(entries, first):
        full_heading, body = section(open(os.path.join(ROOT, brief), encoding='utf-8').read(), heading)
        steps.append((number, title, note, brief, full_heading, body, save_as, is_done(save_as)))

left = [st for st in steps if not st[7]]
where = '**%d left to make. Next: step %d, %s.**' % (len(left), left[0][0], left[0][4]) if left else '**All done.**'

out = [
    '# GPT prompts: what is left to make',
    '',
    '**Generated by `ArtSource/make_gpt_prompts.py` from the briefs. Do not edit this file;',
    'ask the Art lane to change a brief or to refresh your progress.**',
    '',
    '## Where you are',
    '',
    where,
    '',
    '**Save every result into one folder, `ArtSource/_raw/`,** named as the step says. A step is',
    'ticked ✓ once its file is there, and its prompt leaves this list. Progress as of %s.' % (
        datetime.date.today().isoformat()),
]
current_phase = None
for number, title, _, _, full_heading, _, _, done in steps:
    if title != current_phase:
        current_phase = title
        out += ['', '**%s**' % title, '']
    out.append('- %s %d. %s' % ('✓' if done else ' ', number, full_heading))
out += [
    '',
    'How to use it:',
    '1. Go down the list in order. Later prompts attach images you approved earlier.',
    '2. For each step: attach what it says, paste the prompt, and generate.',
    "3. If a result is close but wrong, **edit, don't re-roll**: \"Keep everything the same; change only …\".",
    '4. Save the result into `ArtSource/_raw/` with the name the step gives, then tell the Art lane.',
    '   It files it, reviews it against the art bible, cuts sheets into parts, and records it in',
    '   the manifest.',
    '',
    'Paths starting `Assets/` or `ArtSource/` are inside the BattleBomb folder.',
    '',
]
current_phase = None
for number, title, note, brief, full_heading, body, save_as, _ in left:
    if title != current_phase:
        current_phase = title
        out += ['---', '', '## ' + title, '', '*' + note + '*', '']
    judge = field(body, 'Judge')
    out += [
        '### %d. %s' % (number, full_heading),
        '',
        '- **Attach:** ' + (field(body, 'Attach') or 'nothing'),
        *(['- **Judge:** ' + judge] if judge else []),
        save_line(save_as),
        '- *Brief:* `ArtSource/' + brief + '`',
        '',
        '```',
        prompt_of(body),
        '```',
        '',
    ]

open(os.path.join(ROOT, 'GPT_PROMPTS.md'), 'w', encoding='utf-8', newline='\n').write('\n'.join(out))
print('GPT_PROMPTS.md: %d prompts left of %d' % (len(left), len(steps)))
