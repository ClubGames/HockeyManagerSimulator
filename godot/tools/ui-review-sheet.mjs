// Review only: a few layout captures side by side as small JPEG sheets, printed as GitHub notices
// (the artifacts are not always downloadable; annotations are). Usage: node ui-review-sheet.mjs <captures dir> <sheet>...
// Each sheet: name=file1,file2,... (PNG names without extension, joined left to right, scaled to a common height).
import fs from 'node:fs';
import path from 'node:path';
import { createRequire } from 'node:module';
const require = createRequire(path.join(process.env.SHARP_DIR ?? process.cwd(), 'x.js'));
const sharp = require('sharp');
const [dir, ...sheets] = process.argv.slice(2);
for (const spec of sheets) {
  const [name, list] = spec.split('=');
  const files = list.split(',').map(f => path.join(dir, f + '.png')).filter(f => fs.existsSync(f));
  if (!files.length) { console.log(`::warning title=ui ${name}::no captures`); continue; }
  const H = Number(process.env.SHEET_H ?? 520);
  const parts = await Promise.all(files.map(async f => { const img = sharp(f).resize({ height: H }); const b = await img.png().toBuffer(); const m = await sharp(b).metadata(); return { b, w: m.width }; }));
  const W = parts.reduce((s, p) => s + p.w + 6, 0);
  let x = 0; const comp = parts.map(p => { const o = { input: p.b, left: x, top: 0 }; x += p.w + 6; return o; });
  let q = 60, out;
  for (;;) {
    out = await sharp({ create: { width: W, height: H, channels: 3, background: '#ff00ff' } }).composite(comp).jpeg({ quality: q }).toBuffer();
    if (out.length * 4 / 3 <= Number(process.env.SHEET_BYTES ?? 39000) || q <= 18) break;
    q -= 6;
  }
  const b64 = out.toString('base64'), n = Math.ceil(b64.length / 4000);
  for (let i = 0; i < n; i++) console.log(`::notice title=ui ${name} ${i + 1}/${n}::${b64.slice(i * 4000, (i + 1) * 4000)}`);
}
