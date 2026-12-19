SKYDIVE READER  /  xQc EDITION
Windows 11 x64  |  Independent fan project by Deffy

Chat, can you hear me?
----------------------
1. Extract the whole portable ZIP. Open Reader.exe.
2. In Follow replies, choose the display where Skydive appears.
3. Click Sample color and pick the purple background of a reply.
   No box yet? Click Use standard purple instead.
4. Click Start reading. Edge sends spoken text to Microsoft.
5. Click Copy setup, then paste it into Skydive and send it.
   Next time, the reader remembers the color. Start reading will glow.

Look for a purple box that says "JUICE: Chat, can you hear me?"
The reader should say the question once, without the tag.
Leave the reader running. New tagged replies can move on that display.

Ctrl + Alt + F9   STOP ALL
Ctrl + Alt + F8   Start / pause / resume
Ctrl + Alt + F10  Skip the current phrase
Ctrl + Alt + F11  Repeat the last phrase

BEFORE GOING LIVE
Try Test voice to check your audio output. Starting a voice test stops
capture. Silent preview shows text without speaking or sending it to Edge.
Check that two different replies in different places are each read once.
If the window is in the way, minimize the reader to the system tray.

NO SPEECH?
- Check the selected display. The purple box must be visible on it.
- Ask Skydive to use one opaque purple (#5712AF) box, with white text
  starting with JUICE: and at least five seconds on screen.
- Wrong shade? Click Sample color, then click inside the purple background
  away from letters. Restart reading. Use standard purple restores the original.
- If two tagged boxes are visible, clear the old one. If the overlay style
  keeps changing, ask Skydive to use one fixed spot. Choose Manual area,
  Select area, then Silent preview to check the crop.
- Already on screen when you hit Start? New text is read by default. Enable
  Read text already visible when starting under Profiles & control to change it.
- If a shortcut conflicts, use the buttons or check Profiles & control.

PICK A VOICE
Edge Steffan starts at +34% speed and +5 Hz.
For offline speech, choose Kokoro af_heart. First use can take a few seconds.
Try am_michael for another local voice. Windows voices are local too.
Edge voices require internet and send spoken text to Microsoft, including
audition text. Only Edge supports pitch. Keep the whole folder together.

ON STREAM
- Route Voice studio > Audio output to an installed virtual cable and
  capture its matching recording endpoint in OBS. Or capture app audio.
- Captions: Enable Write current spoken caption to OBS text file under
  Profiles & control. Add OBS Text (GDI+) > Read from file > obs-caption.txt.
- Stream Deck: System > Open one of the StreamDeck .cmd shortcuts while
  Reader.exe is running. Start, pause, skip, repeat, stop and toggle work.
- Save profiles for different displays, voices, pronunciations and outputs.

PRIVACY
Follow replies checks visible pixels on the selected display in memory.
Only matching color regions go through Windows OCR. A color and tag can
be imitated by another app. Manual area can read ANY text in the crop.
Stop before bringing up private material. OCR may miss or misread text.
The reader never sends messages to chat. Copy setup replaces your clipboard.
Settings and profiles stay beside the app. Session text stays in memory
unless copied or written to captions. Normal stop clears captions. A crash
can leave caption text or temporary speech files. No screenshots are saved
during normal capture.

Windows English OCR is required. If the app is unsigned, verify its source
before running it. Project and support:
https://github.com/Defients/Skydive-Reader

