# Skydive Reader  /  xQc Edition

![Skydive Reader in action](docs/live-reader.webp)

> [!TIP]
> **xQc — a lil' tip from the designer, Ðeffy**
>
> bruv, have your regular ChatGPT create **CUSTOM INSTRUCTIONS** specifically for each game you wanna play with Skydive. Tell it how you play, what you want help with, and when Skydive should actually chime in. Paste them into **Skydive Settings → Custom Instructions**.
>
> Switching games or making a major task swap? Hit **Clear task memory** in Skydive Settings to give it a fresh start without carrying over context you no longer need.
>
> Seriously, give it a shot. Happy to help you cook further(!) xQcL
>
> — **Ðeffy**

**Chat, I’m not reading all that.** Now you can hear it.

Skydive Reader reads replies out loud while you play. A reply can jump from one corner of your monitor to another without making you redraw a box.

**Windows 11 x64** · Portable · Edge online voice by default · No API key

[**Get the portable ZIP from Releases →**](https://github.com/Defients/Skydive-Reader/releases)

Look for **Skydive-Reader-xQc-v1.1…zip** or newer. The original v1.0.0 release only has manual capture. GitHub’s source archive and the standalone EXE lack parts of the portable bundle.

## Get it talking

1. Extract the **whole ZIP** and run **`Reader.exe`**.
2. In **Follow replies**, choose the display where Skydive draws.
3. Click Sample color and pick the purple background of a reply.
   No box yet? Click Use standard purple instead.
4. Click Start reading. Edge sends spoken text to Microsoft.
5. Click Copy setup, then paste it into Skydive and send it.
   Next time, the reader remembers the color. Start reading will glow.

Skydive should show a purple box with **JUICE: Chat, can you hear me?** You'll hear the question once. The reader skips the tag.

**Too much yap?** Hit **Ctrl + Alt + F9** to stop everything.

<details>
<summary>See the reader and voice controls</summary>

![Follow replies, display picker and playback controls](docs/reader.png)

![Edge voice, output and speed controls](docs/voice.png)

</details>

| Ctrl + Alt + | Action |
| --- | --- |
| F8 | Start, pause or resume |
| F9 | Stop and clear the queue |
| F10 | Skip a phrase |
| F11 | Run it back |

## Check it before going live

Ask for two different replies in different corners of the same display. Each should play once. Use **Silent preview** to check what the reader sees without sending text to an online voice.

- **Purple box, no text?** Click **Sample color**, click the purple background away from the letters, then start again.
- **Two tagged boxes?** Clear the old one. The reader waits when a match is ambiguous.
- **Skydive dropped the styling?** Paste the setup again. It asks for large white text starting with `JUICE:` inside one solid `#5712AF` purple box, visible for at least five seconds.
- **Prefer a fixed spot?** Ask Skydive to stay there, then use **Manual area → Select area**. This mode reads any visible text inside the crop. It can track a moving window.
- **Already on screen?** By default, existing text is skipped. Change **Read text already visible when starting** in **Profiles & control**.

## Pick your yapper

| Voice | Good first pick | Where speech runs |
| --- | --- | --- |
| Kokoro · 28 voices | `af_heart` or `am_michael` | On your PC, using the CPU |
| Edge · 44 voice options | Steffan (+34% speed, +5 Hz) | Microsoft’s online service |
| Windows | Your installed voice | On your PC |

Open **Voice studio** for speed, volume, audio output and **Test voice**. A test stops capture. Hit **Start reading** again when ready. Kokoro needs a few seconds to warm up. Pitch is available with Edge.

## Stream setup

<details>
<summary>OBS / Discord / Stream Deck setup</summary>

**Audio routing**

1. Install and configure VB-CABLE or VoiceMeeter separately if you want a virtual audio route.
2. In **Voice studio → Audio output**, select the cable's playback endpoint (for example, CABLE-D Input).
3. In OBS, add **Audio Input Capture** for the corresponding recording endpoint (for example, CABLE-D Output). Alternatively, capture the application's audio directly.
4. For Discord, select the corresponding recording endpoint as its input if desired.

The reader will not change your Windows defaults, OBS settings or Discord settings for you.

**Live captions**

1. Enable **Write current spoken caption to OBS text file** in **Profiles & control**.
2. In OBS, add a **Text (GDI+)** source and select **Read from file**.
3. Browse to `obs-caption.txt` in the reader's folder after the reader has created it.

**Stream Deck**

Add **System → Open** actions targeting the `.cmd` files in the `StreamDeck` folder. Keep Reader.exe running. These commands use a short-lived, session-token-protected local command file; they don't transmit text over the network.

</details>


<details>
<summary>Profiles, pronunciation and fixes</summary>

- Save separate profiles for different monitors, audio routes and voices. Existing profiles with a selected crop open in manual mode.
- Add rules like `xQc=Eks cue see` in **Pronunciation**. Only speech changes. Captions keep the original words.
- The reader can clean URLs and Markdown, minimize to the tray and stay on top. **Profiles & control** shows shortcut conflicts.
- If Kokoro is missing, extract the complete package including `offline` and refresh the voice list. Edge needs internet, the included Python runtime and FFmpeg. Its unofficial client can stop working if the service changes.
- Install Windows English OCR if Windows cannot recognize the text.

</details>

<details>
<summary>What the reader sees and saves</summary>

**Follow replies** samples the selected display in memory and runs Windows OCR on matching purple regions. Only a single recognized, tagged reply is eligible for speech. Other apps can imitate that style. A cropped or hidden reply, a new display, transparency or a missing tag may prevent detection. There is no automatic switch to reading an entire screen. **Manual area** uses visible pixels in the selected crop. Its optional window guard can miss overlays.

**Stop before showing private material.** OCR can make mistakes. The app has no private Skydive connection. **Copy setup** replaces the clipboard. You send the instruction yourself.

Kokoro, Windows and silent preview stay local. Selecting Edge sends speech text, including voice tests, to Microsoft via unofficial edge-tts. App preferences and named profiles stay on disk. The running transcript stays in memory unless copied. Optional OBS captions clear on normal stop. A crash can leave caption text or temporary audio. Normal reading does not save screenshots.

</details>

<details>
<summary>Build and test on Windows</summary>

Use Git LFS for the model, the Windows SDK and the .NET Framework 4.x compiler. Run `build.ps1` to compile. `package.ps1` checks model hashes and stages a fresh portable build with the Gyan FFmpeg binary, vendor notices, Python and voice files. Use a new `-Version` for subsequent builds. It leaves prior archives in place.

From a clean, extracted test folder run each command separately and inspect its result files.

```powershell
.\Reader.exe --self-test
.\Reader.exe --kokoro-test
.\Reader.exe --edge-test
```

The self-test uses generated text, two positions of a layered test window, Windows OCR, the local command channel, silent playback and UI previews. Kokoro tests two offline voices. Edge sends a fixed test line online and checks WAV conversion. These tests do not exercise a live Skydive session.

</details>

---

Made by [Deffy](https://github.com/Defients) for xQc and chat. Independent fan project. No affiliation with xQc or OpenAI.

