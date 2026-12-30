# Builds ArtSource/GPT_PROMPTS.md from the briefs, in the order the prompts must be run.
# The briefs stay the only place a prompt is written; rerun this after changing one:
#   python ArtSource/make_gpt_prompts.py          rebuild, ticking steps whose result exists
#   python ArtSource/make_gpt_prompts.py --sort   first move results from the inbox to their folders
import datetime
import glob
import os
import re
import shutil
import sys

ROOT = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.dirname(ROOT)
RAW = 'ArtSource/{}/AI/_raw/{}'
INBOX = 'ArtSource/_raw'
ATTACH = 'ArtSource/_attach'

# (title, note, number of the first step, steps). A finished phase leaves this list; its prompts stay in
# the briefs, and step numbers are never reused.
# In a brief that several assets share, {slot} stands for the folder of the one being made.
MUSIC, SLIMES, CHAMPION = 'audio/music/brief.md', 'enemies/brief.md', 'bosses/champion/brief.md'
PHASES = [
    ('Chapter 1 art handoff', 'The Art lane generates these directly.', 126, [
        ('npcs/swarm-alien/brief.md', 'Swarm alien running', RAW.format('npcs/swarm-alien', 'swarm-alien-run.png')),
        (SLIMES, 'The big slime as scenery', RAW.format('props/big-slime', 'big-slime-scenery-looks.png')),
        (CHAMPION, "The champion's new directions", RAW.format('bosses/champion', 'champion-directions.png')),
        ('environments/pit/ticket-booth.md', 'The ticket booth', RAW.format('environments/pit', 'ticket-booth.png')),
    ]),
    ('Prelude look studies', 'Each sheet offers three choices. The alien designs are still open; leave their space empty.', 130, [
        ('npcs/king/brief.md', 'The king', RAW.format('npcs/king', 'king-looks.png')),
        ('environments/castle-tavern/brief.md', 'The celebration hall', RAW.format('environments/castle-tavern', 'castle-hall-looks.png')),
        ('npcs/butler/brief.md', 'The butler with the crown', RAW.format('npcs/butler', 'butler-looks.png')),
        ('environments/crashed-ship/brief.md', 'The crashed ship', RAW.format('environments/crashed-ship', 'crashed-ship-looks.png')),
    ]),
    ('Opening paintings', 'Three separate paintings for the opening crawl.', 135, [
        ('environments/opening/brief.md', 'A castle on a hill', RAW.format('environments/opening', 'opening-castle.png')),
        ('environments/opening/brief.md', 'The villages around the castle', RAW.format('environments/opening', 'opening-villages.png')),
        ('environments/opening/brief.md', "The Knight Squad's four lowest", RAW.format('environments/opening', 'opening-four-knights.png')),
    ]),
    ('Prelude arrival', 'Compare three carriage designs, each with a horse and red carpet.', 134, [
        ('environments/village/brief.md', 'The tutorial carriage', RAW.format('environments/village', 'carriage-looks.png')),
    ]),
    ('Loot workmanship', 'A study to judge before any item set is drawn.', 138, [
        ('icons/items/brief.md', 'Loot workmanship study', RAW.format('icons/items', 'loot-workmanship.png')),
    ]),
    ('Tutorial village arrival', 'Dress the existing village kit for the calm before the first slime.', 139, [
        ('environments/village/brief.md', 'The arrival carpet', RAW.format('environments/village', 'arrival-carpet.png')),
        ('environments/village/brief.md', 'Someone to talk to', RAW.format('npcs/village-greeter', 'village-greeter-looks.png')),
        ('environments/village/brief.md', 'Festive village dressing', RAW.format('environments/village', 'village-festive-dressing.png')),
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


def gather(number, attach):
    """Copies every picture a step attaches into one folder, numbered in the order to attach them."""
    sources = re.findall(r'`((?:ArtSource|Assets)/[^`]+\.png)`', attach)
    if not sources:
        return '- **Attach:** ' + attach
    folder = '%s/%d' % (ATTACH, number)
    os.makedirs(os.path.join(REPO, folder), exist_ok=True)
    for order, source in enumerate(sources, 1):
        shutil.copyfile(os.path.join(REPO, source), os.path.join(REPO, folder, '%d %s' % (order, os.path.basename(source))))
    return '- **Attach:** everything in the folder `%s/`, in number order. It holds %s' % (folder, attach)


def prompt_of(body):
    match = re.search(r'```\n(.*?)\n```', body, re.S)
    if not match:
        raise SystemExit('No prompt block')
    return match.group(1)


if '--sort' in sys.argv:
    sort_inbox()
for copies in glob.glob(os.path.join(REPO, ATTACH, '*')):
    for copy in glob.glob(os.path.join(copies, '[0-9]* *.png')):
        os.remove(copy)
    if not os.listdir(copies):
        os.rmdir(copies)

steps = []
for title, note, first, entries in PHASES:
    for number, (brief, heading, save_as) in enumerate(entries, first):
        full_heading, body = section(open(os.path.join(ROOT, brief), encoding='utf-8').read(), heading)
        body = body.replace('{slot}', save_as.split('/')[-4])
        steps.append((number, title, note, brief, full_heading, body, save_as, is_done(save_as)))

left = [st for st in steps if not st[7]]
where = '**%d left to make. Next: step %d, %s.**' % (len(left), left[0][0], left[0][4]) if left else '**All done.**'

out = [
    '# GPT prompts: what is left to make',
    '',
    '**Generated by `ArtSource/make_gpt_prompts.py` from the briefs. Do not edit this file;',
    'change the brief and run the script again.**',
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
    '2. For each step: open its folder in `ArtSource/_attach/`, drag every picture in it into the chat, paste',
    '   the prompt, and generate.',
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
        gather(number, field(body, 'Attach') or 'nothing'),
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
