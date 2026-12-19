import pathlib, sys, wave, os, base64
root=pathlib.Path(__file__).resolve().parent
offline=root/"offline"
os.environ["ONNX_PROVIDER"]="CPUExecutionProvider"
import numpy as np
from kokoro_onnx import Kokoro

engine=Kokoro(str(offline/"kokoro-v1.0.int8.onnx"),str(offline/"voices-v1.0.bin"))

def speak(text,voice,speed,out):
    speed=max(.5,min(2.0,1+int(speed)/100))
    lang="en-gb" if voice.startswith(("bf_","bm_")) else "en-us"
    samples,sr=engine.create(text,voice=voice,speed=speed,lang=lang)
    pcm=(np.clip(samples,-1,1)*32767).astype("<i2")
    with wave.open(out,"wb") as f:
        f.setnchannels(1)
        f.setsampwidth(2)
        f.setframerate(sr)
        f.writeframes(pcm.tobytes())

if sys.argv[1]=="--server":
    print("READY",flush=True)
    for line in sys.stdin:
        try:
            voice,speed,path,text=line.rstrip("\r\n").split("\t",3)
            speak(base64.b64decode(text).decode("utf-8"),voice,speed,base64.b64decode(path).decode("utf-8"))
            print("OK",flush=True)
        except Exception as e:
            print("ERROR "+str(e).replace("\r"," ").replace("\n"," ")[:300],flush=True)
else:
    speak(sys.stdin.buffer.read().decode("utf-8"),sys.argv[1],sys.argv[2],sys.argv[3])
