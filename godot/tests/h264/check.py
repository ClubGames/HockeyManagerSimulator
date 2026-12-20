"""Checks the replay video encoder (godot/Game/H264Intra.cs) against FFmpeg: every stream decodes without errors and,
with deblocking off, the decoded picture equals the encoder's reconstruction bit for bit; the MP4 plays with all its
frames; the colour conversion matches BT.709 limited range."""
import os, subprocess, sys, math
import imageio_ffmpeg
FF = imageio_ffmpeg.get_ffmpeg_exe()
d = sys.argv[1] if len(sys.argv) > 1 else 'h264-out'
fail = 0
def note(msg):
    global fail; fail += 1; print('::error::' + msg)
for line in open(os.path.join(d, 'cases.txt')):
    name, w, h, qp, deblock, frames = line.split(); w, h, frames, deblock = int(w), int(h), int(frames), deblock == '1'
    src = os.path.join(d, name if name.endswith('.mp4') else name + '.h264')
    r = subprocess.run([FF, '-v', 'error', '-i', src, '-f', 'rawvideo', '-pix_fmt', 'yuv420p', '-'], capture_output=True)
    err = r.stderr.decode(errors='replace').strip()
    size = w * h * 3 // 2
    got = len(r.stdout) // size
    if err or r.returncode: note(f'{name}: ffmpeg: {err[:400]}')
    if got != frames: note(f'{name}: {got} frames decoded, {frames} expected')
    if name.endswith('.mp4'):
        probe = subprocess.run([FF, '-hide_banner', '-i', src], capture_output=True).stderr.decode(errors='replace')
        if 'h264 (Constrained Baseline)' not in probe or f'{w}x{h}' not in probe or '30 fps' not in probe: note(f'{name}: unexpected stream info: {probe[-600:]}')
        print(f'{name}: {got} frames, {os.path.getsize(src)} bytes')
        continue
    rec = open(os.path.join(d, name + '.yuv'), 'rb').read()
    bad = sum(1 for a, b in zip(r.stdout, rec) if a != b)
    se = sum((a - b) ** 2 for a, b in zip(r.stdout, rec)); n = max(1, min(len(rec), len(r.stdout)))
    psnr = 99 if se == 0 else 10 * math.log10(255 * 255 * n / se)
    print(f'{name} {w}x{h} qp{qp} deblock={deblock}: {got} frames, {bad} samples differ from the reconstruction (PSNR {psnr:.1f} dB), {os.path.getsize(src)} bytes')
    if not deblock and bad: note(f'{name}: the decoder and the encoder disagree in {bad} samples')
    if deblock and psnr < 35: note(f'{name}: deblocked picture too far from the reconstruction ({psnr:.1f} dB)')
want = {(255, 0, 0): (63, 102, 240), (0, 255, 0): (173, 42, 26), (0, 0, 255): (32, 240, 118), (255, 255, 255): (235, 128, 128), (0, 0, 0): (16, 128, 128), (128, 128, 128): (126, 128, 128)}
for line in open(os.path.join(d, 'colours.txt')):
    R, G, B, Y, U, V = map(int, line.split())
    e = want[(R, G, B)]
    if max(abs(Y - e[0]), abs(U - e[1]), abs(V - e[2])) > 1: note(f'colour {R},{G},{B} → {Y},{U},{V}, expected about {e}')
print('h264 check:', 'FAILED' if fail else 'ok')
sys.exit(1 if fail else 0)
