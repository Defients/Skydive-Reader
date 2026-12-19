SKYDIVE READER // INTEN EDITION
ChatGPT writes. This thing talks. You keep cooking.

WINDOWS 11 x64 | PORTABLE | NO API KEY | 72 NEURAL VOICE CHOICES

QUICK START (THE ONLY PART YOU NEED)
1. Extract the ENTIRE portable ZIP.
2. Run Reader.exe. No install. No admin. Starts idle.
3. Voice studio: pick a voice and audio output, hit Test voice.
4. Reader > Select area: drag a box around Skydive's reply text.
5. Start reading. Ask Skydive something.

That's it. Go back to whatever you were doing.
Use Silent preview first if you're unsure what the reader is seeing.
It reads new text by default. To hear existing text, enable
"Read text already visible when starting" in Profiles & control.

EMERGENCY SHUT-UP BUTTON
Ctrl+Alt+F8   Toggle reading / pause
Ctrl+Alt+F9   STOP
Ctrl+Alt+F10  Skip phrase
Ctrl+Alt+F11  Repeat last phrase
If another program owns a key, use the reader's buttons.

PICK YOUR YAPPER
- Kokoro: 28 local neural voices (try af_heart or am_michael). No internet.
  First model load takes a few seconds; later phrases use a warm worker.
  Refresh the voice list if needed. Keep the entire offline folder.
- Edge: 44 English neural voice choices (try Brian or Ava). Internet required.
  Python and FFmpeg are bundled in the full portable package. Uses unofficial
  edge-tts 7.4.2; Microsoft's speech service can change. Only spoken text goes
  to the service. Silent preview remains local.
- Windows: local voices installed on your PC.
All three engines support speed and volume. Edge also supports pitch.
Stop interrupts synthesis/playback; a canceled Kokoro worker warms up again.

STREAMER MODE
- OBS/Discord: select an installed VB-CABLE or VoiceMeeter playback endpoint
  in Voice studio. Select its matching recording endpoint in OBS or Discord
  (e.g., CABLE-D Output for CABLE-D Input). OBS can also capture app audio.
- Captions: enable caption output in Profiles & control, then add an OBS Text
  (GDI+) source using Read from file and select obs-caption.txt once created.
  Captions reflect the current spoken phrase and clear on normal stop.
- Stream Deck: add System > Open actions targeting the .cmd files in StreamDeck.
  Reader.exe must already be running. Commands use a short-lived local file
  with a per-session token. No network use or text transmission.
- Tray: Show, Start/Pause, Stop, Skip, Exit.

THE EXTRAS
Custom pronunciation, URL/Markdown cleanup, named profiles, adjustable
OCR interval and stability, window following, fixed-region capture,
occlusion guard, always-on-top, and a copyable/clearable spoken transcript.

SOMETHING NOT WORKING?
- Use Silent preview and reselect just the reply text. Keep it visible.
- With an empty region, wait a moment before asking a new question.
- Pick window is an alternative to Select area. Use fixed-region mode
  if window tracking is unreliable.
- Kokoro missing? Check the full offline folder (model and voice files),
  then Refresh in Voice studio.
- Edge failing? Check internet and bundled runtime/FFmpeg. Try Kokoro or Windows.
- Check Profiles & control for hotkey registration status.

PRIVACY / HOW IT WORKS
The reader uses OCR on visible screen pixels. It does not access private
Skydive internals, send messages to chat or modify OBS/Windows defaults.
Window tracking follows position/size, checks sampled points for occlusion,
and rebinds only an exact unambiguous title/process/class match. It cannot
guarantee detection of all overlays. OCR may misread, duplicate or miss
fragments, especially when scrolling or moving quickly.
Stop before exposing private text.
Kokoro and Windows speak locally. Edge sends spoken text to its online service.
Settings.xml and profiles store settings locally, including capture coordinates,
window identity, voice, routing, timings and pronunciation rules.
No reply text is saved by default. The spoken transcript is in memory.
Optional captions persist locally until normal stop. Temporary audio files
are removed after synthesis. Abrupt termination may leave temporary audio
or caption text behind.

DEVELOPER STUFF
Reader.exe --self-test: OCR, window geometry, deduplication, progressive
sentences, pronunciation, profiles, native PCM playback, local commands
and silent audio playback (where endpoints are available).
Reader.exe --edge-test: real Aria synthesis and WAV conversion.
Reader.exe --kokoro-test: af_heart and am_michael synthesis, warm worker.
Tests use fixed sample text and write local results. No live Skydive
capture test is implied. Build.ps1 requires Windows SDK and the .NET
Framework compiler. Package.ps1 builds the portable archive.

GitHub: https://github.com/Defients/Skydive-Reader
Built by Deffy. Less reading. More cooking. PYAH!

