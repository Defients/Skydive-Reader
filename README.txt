KLÝZ // SKYDIVE READER — INTEN EDITION
Windows 11 x64, portable. Extract the entire main archive and run Reader.exe.
Starts idle. No admin access or installation required.

QUICK START
1. Voice studio: select your voice, output, speed, volume. Pitch works with Edge.
2. Test voice using your own audition text.
3. Reader: Select area around only Skydive's reply text. It attempts to anchor
   to the visible window. Pick window is an explicit alternative if needed.
4. Silent preview verifies OCR without speaking or online transmission.
5. Start reading. Existing text is skipped unless Include visible is enabled.
   With an empty region wait a moment before asking Skydive a new question.
6. Stop with Ctrl+Alt+F9. Toggle reading with Ctrl+Alt+F8.
   Skip with Ctrl+Alt+F10. Repeat last phrase with Ctrl+Alt+F11.
   If another app already registered a key, see Profiles & control.

VOICE ENGINES
- Windows: fully local; available on your current machine.
- Edge: 44 English neural voices observed in the live service. Requires an
  internet connection, Python 3.15 and FFmpeg (both detected on Deffy's PC).
  Ships edge-tts 7.4.2 and its dependencies. This is an unofficial client;
  Microsoft's service can change. Only spoken text is transmitted to it.
  Silent preview remains local. No API key needed.
- Kokoro: optional offline pack, 28 English voices, CPU neural speech.
  Extract KlyzReader-Kokoro.zip INTO the same main app folder, giving
  Reader.exe alongside offline\python.exe. Refresh the voice list. A
  persistent model process keeps subsequent phrases warm. Initial model load
  can take a few seconds. Pitch is unavailable for Kokoro and Windows.
  Stop interrupts synthesis/playback; a canceled worker will warm up again.

STREAMING
Select an installed VB-CABLE or VoiceMeeter playback endpoint in Voice studio.
In OBS add Audio Input Capture for its corresponding recording endpoint
(e.g., CABLE-D Output for CABLE-D Input) or capture the application audio.
Routing does not alter Windows default devices or OBS settings.
For captions, enable the checkbox in Profiles & control. Add an OBS Text
(GDI+) source and enable Read from file, selecting obs-caption.txt in the
app folder. Captions reflect the phrase being played and are cleared at stop.
For Stream Deck, add System > Open actions for the .cmd files in StreamDeck.
Reader.exe must already be running. Commands use a short-lived local command file with a per-session token. They do not send text or use the network.
Tray menu includes Show, Start/Pause, Stop, Skip, Exit.

PROFILES & PRIVACY
Settings are saved locally beside the executable in settings.xml and profiles.
Named profiles include capture coordinates/window identity, voice, audio
routing, timings, and pronunciation rules. No reply text saved by default.
Spoken session is an in-memory transcript, copy/clear as desired.
Optional captions are the only persistent text output (cleared on normal stop).
Temporary WAV/MP3 files are removed after synthesis. Abrupt termination may
leave a temp file or caption text.
Screen OCR reads visible pixels. Window tracking follows the selected window's
position/size, checks sampled points for occlusion, and rebinds only an exact
unambiguous title/process/class match after recreation. It cannot guarantee
occlusion detection or recognize every transparent/click-through overlay;
if necessary use fixed-region mode. Stop before exposing private text.
OCR mistakes, duplicate or missed fragments are possible, particularly when
moving fast or scrolling. No connection to private Skydive internals.
No automatic sending to chat, changing Windows defaults or modifying OBS.

TESTS
Reader.exe --self-test: OCR, moving/resizing window math, dedupe, progressive
sentence handling, pronunciation, profile serialization, native PCM, local
command channel and silent audio playback (if endpoints are available).
Reader.exe --edge-test: real Aria synthesis and WAV conversion.
Reader.exe --kokoro-test: af_heart and am_michael synthesis, warm process.
The tests use fixed sample text and write local results. No live Skydive
capture test is implied. Source available in main archive. Build.ps1 requires
the Windows SDK and .NET Framework compiler used on this machine.

