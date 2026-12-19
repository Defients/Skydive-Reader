import sys, pathlib, asyncio
sys.path.insert(0, str(pathlib.Path(__file__).parent / "edge_runtime"))
import edge_tts
async def main():
    if sys.argv[1] == "voices":
        for v in await edge_tts.list_voices():
            if v["Locale"].startswith("en-"):
                print(v["ShortName"])
        return
    text = sys.stdin.buffer.read().decode("utf-8")
    await edge_tts.Communicate(text,sys.argv[1],rate=sys.argv[2],pitch=sys.argv[3],connect_timeout=10,receive_timeout=20).save(sys.argv[4])
asyncio.run(main())
