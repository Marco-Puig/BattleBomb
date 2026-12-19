BATTLEBOMB — HOW TO PLAY IT TOGETHER FROM TWO PCs
=================================================

This is a way to test BattleBomb online before the Steam version exists.
One of you hosts; the other joins. It works in the Unity editor, or in a
development build made from it.


BEFORE YOU START (both of you)
------------------------------
1. Use Unity 6000.7.1f1, exactly that version.
2. Be on the same commit. Pull, then compare the first line of
   "git log -1". The game refuses some mismatches and says so, but two
   different commits can also join and then behave strangely.
3. Be on the same private network. In the same home, you already are. In
   two homes, you both need the same private network app (a "VPN"); which
   one is up to you. Please don't open a port on a router for this.
4. Open the scene "Frontend" and press Play. Stay at the title screen.
   A small "Net" panel is in the top-left corner.


HOSTING
-------
1. Click "Other PCs: off" so that it says "on". It goes back to off every
   time you start the game.
2. Click "Host local". The panel shows a line such as
   "Copy 192.0.2.10:7777#ABC123": your address and a code.
3. Click it to copy it, and send it to your friend. If there are several
   lines, send the one for the network you share. The code is new each
   time you host.
4. When your friend has joined, pick your heroes, ready up and launch.


JOINING
-------
1. Paste the host's line over 127.0.0.1:7777 in the panel, and click "Join".
2. Pick your hero (A/D keys or the stick), then ready (Space or A).
3. If the host is already playing, you appear at the next checkpoint room
   they reach.

You play from a separate test save. Your own game is not used or changed.


CONTROLS
--------
Keyboard: WASD move, Space jump, J attack, K heavy (hold to charge),
L magic, I equipment, Esc settings / back.
Controller: left stick move, A jump, X attack, Y heavy, B magic,
RB equipment, Start settings.


LEAVING
-------
Click "Leave" in the Net panel, or Esc and then "Leave the game". If the
host leaves, the game ends for the guest too.


IF SOMETHING GOES WRONG
-----------------------
The second line of the Net panel says what happened.
- "Refused: ...": you are not on the same commit, or the game is full.
- "The host could not be joined": check the line you pasted. If it is right
  and you waited a while for this, Windows is probably blocking Unity on
  the host's PC. Windows may treat a private network app as a public
  network. The host can look in Windows Security, "Firewall & network
  protection", "Allow an app through firewall". Whether to allow it is
  the host's choice.
Tell Michael what you saw, and on which PC. A photo of the screen helps.
