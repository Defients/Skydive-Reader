# 🎙️ Skydive Reader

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

**ChatGPT writes. This thing talks. You keep cooking.**

Tired of stopping what you're doing to read a novel every time Skydive replies?

Skydive Reader turns the reply on your screen into actual speech — automatically, with the voice YOU pick.

**Windows 11 x64 · Portable · 72 neural voice choices · No API key**

## ⚡ [CHECK DOWNLOADS / RELEASES →](https://github.com/Defients/Skydive-Reader/releases)

Look for the **portable ZIP** (`KlyzReader-Portable.zip`), not GitHub's source-code ZIP. You need the whole folder, not just the EXE.

## 🏎️ HOW TO USE IT

1. **Extract** the entire portable ZIP.
2. **Run `Reader.exe`.** No install. No admin.
3. **Voice studio →** pick a voice, hit **Test voice**.
4. **Reader → Select area →** drag a box around Skydive's reply text.
5. Hit **Start reading**. Ask Skydive something.

**That's it. Go back to whatever you were doing.**

> Not sure if you selected the right thing? Hit **Silent preview** first. If the text looks right, start reading.

## 🧠 FOR THE "I'M NOT READING ALL THAT" CROWD

- **Hands busy?** Listen instead of staring at the reply.
- **AI yapping too slowly?** Crank the speech speed.
- **AI yapping about something irrelevant?** Skip it.
- **Missed something?** Repeat the last phrase.
- **Moving the chat window?** The reader can follow it.
- **Don't want another thing on your desktop?** Minimize to the tray.

It reads **new** text by default. Want it to read what's already on screen? Enable **Read text already visible when starting**.

## 🔊 PICK YOUR YAPPER

| Voice engine | Why use it? | Internet? |
| :--- | :--- | :---: |
| **Kokoro** | 28 local neural voice options. Great if you want natural speech and privacy. | ❌ |
| **Edge** | 44 English neural voice choices, lots of personalities and accents. | ✅ |
| **Windows** | Built-in voices on your PC. Simple, local fallback. | ❌ |

**Try these first:** Kokoro `af_heart` or `am_michael`; Edge Brian or Ava.

Adjust speed and volume for all three engines. Edge additionally supports pitch. Kokoro may take a few seconds to warm up the first time.

## 🛑 EMERGENCY SHUT-UP BUTTON

| Press anywhere | What happens |
| :--- | :--- |
| `Ctrl + Alt + F8` | Toggle reading / pause |
| **`Ctrl + Alt + F9`** | **STOP. IMMEDIATELY.** |
| `Ctrl + Alt + F10` | Skip phrase |
| `Ctrl + Alt + F11` | Repeat last phrase |

If another program already owns a hotkey, use the reader's buttons instead.

## 🔴 STREAMER MODE

Not just for your own ears.

- **OBS:** Send speech to a separate audio device or capture the app's audio.
- **Discord:** Route to an installed virtual audio cable.
- **Stream Deck:** Ready-made start, pause, stop, skip, repeat and toggle shortcuts.
- **Live captions:** Show the currently spoken phrase on stream.
- **Profiles:** Save different voices, capture targets and audio routes.

<details>
<summary>🎛️ OBS / Discord / Stream Deck setup</summary>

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

## 🎮 THE EXTRAS

- Custom pronunciation rules: stop the AI from absolutely butchering names.
- Clean URLs and Markdown symbols out of spoken text.
- Adjustable OCR interval and text stability.
- Window tracking, fixed-region capture and occlusion guard.
- In-memory spoken session transcript, with copy and clear.
- Always-on-top option and tray controls.
- Named profiles for different setups.

<details>
<summary>🛠️ Something not working?</summary>

- **Reading nothing?** Use **Silent preview**, reselect just the reply text, and ensure the area is visible. With an empty region, let capture settle before asking a question.
- **Reading old text?** Disable **Read text already visible when starting**.
- **Window moves?** Enable window following or use **Pick window**. If tracking is unreliable, switch to a fixed region.
- **Kokoro voices missing?** Ensure the full `offline` folder (including model and voice files) is present, then hit **Refresh** in Voice studio.
- **Kokoro slow on the first phrase?** Model startup takes a few seconds; subsequent phrases reuse a warm worker.
- **Edge voice failing?** Check your internet and the bundled runtime/FFmpeg. The underlying online service can change. Kokoro or Windows voices are fallbacks.
- **Hotkey doesn't work?** Check **Profiles & control** for hotkey registration status.

</details>

<details>
<summary>🔒 Privacy / how this works</summary>

This is a standalone screen reader, not a Skydive plugin. It uses OCR to read **visible pixels** within your chosen capture area and speaks the recognized text.

- **Kokoro and Windows voices:** synthesis stays local.
- **Edge voices:** spoken text is sent to Microsoft's online speech service using unofficial edge-tts 7.4.2. No API key is required, but the service can change.
- **Silent preview:** local OCR only; nothing is spoken or sent to the speech service.
- Settings, profiles and pronunciation rules are saved locally. By default, reply text is not saved; the spoken session is held in memory.
- Optional OBS captions write text to a local file and clear it on normal stop. Temporary generated audio is removed after synthesis. An abrupt shutdown may leave caption text or temporary audio files behind.
- Window tracking checks for obstruction and rebinds only an unambiguous exact title/process/class match. It cannot reliably detect every overlay or obstruction. OCR can misread, repeat or miss fragments when scrolling or moving quickly. Stop capture before exposing private text.
- It does not connect to Skydive's private internals, send messages to chat or modify the host app.

</details>

<details>
<summary>👨‍💻 Developer stuff / diagnostics</summary>

Source is included. Builds target Windows 11 x64 using the Windows SDK and .NET Framework compiler (`build.ps1`). `package.ps1` creates the portable archive and bundles the Python runtime, voice assets and FFmpeg (FFmpeg is needed on the build machine).

Run these commands from the actual app's folder:

```powershell
.\Reader.exe --self-test
.\Reader.exe --edge-test
.\Reader.exe --kokoro-test
```

- Self-test: OCR, window geometry, deduplication, progressive sentences, pronunciation, profiles, PCM playback and local control channel.
- Edge test: Aria synthesis and WAV conversion (online).
- Kokoro test: af_heart and am_michael synthesis, including worker reuse (local).

Diagnostics write local results and use fixed sample text; they do not establish a live Skydive capture test. The complete portable folder is required for both neural engines. The ONNX model in this repository is tracked with Git LFS.

See [README.txt](README.txt) for the plain-text instructions included with the app.

</details>

---

Built by [Deffy](https://github.com/Defients). INTEN edition.

**Less reading. More cooking. PYAH!**

