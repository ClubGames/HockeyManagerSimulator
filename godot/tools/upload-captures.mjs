// Review only (CI): uploads layout captures as JPEG git blobs and prints one notice with the sha of a JSON index
// { name: blobSha }. Nothing references the blobs; artifact downloads are not reachable from the review sandbox.
// usage: SHARP_DIR=/tmp/sharp node upload-captures.mjs <dir>
import fs from 'node:fs'; import path from 'node:path'; import { createRequire } from 'node:module';
const sharp = createRequire(path.join(process.env.SHARP_DIR || '/tmp/sharp', 'x.js'))('sharp');
const dir = process.argv[2], repo = process.env.REPO, token = process.env.GH_TOKEN;
const files = fs.readdirSync(dir).filter(f => f.endsWith('.png')).sort();
const index = {};
async function blob(content) {
  let last = '';
  for (let a = 0; a < 5; a++) {
    const r = await fetch(`https://api.github.com/repos/${repo}/git/blobs`, { method: 'POST',
      headers: { authorization: `Bearer ${token}`, accept: 'application/vnd.github+json', 'content-type': 'application/json' },
      body: JSON.stringify({ content, encoding: 'base64' }) });
    if (r.ok) return (await r.json()).sha;
    last = `${r.status} ${(await r.text()).slice(0, 300)}`;
    await new Promise(res => setTimeout(res, 2000 * (a + 1)));
  }
  throw new Error('blob upload failed: ' + last);
}
try {
  const queue = [...files];
  await Promise.all(Array.from({ length: 4 }, async () => {
    for (let f; (f = queue.shift());) {
      const img = sharp(path.join(dir, f)); const m = await img.metadata();
      const jpg = await sharp(path.join(dir, f)).resize({ width: Math.min(m.width, 1100) }).jpeg({ quality: 74 }).toBuffer();
      index[f.replace(/\.png$/, '')] = await blob(jpg.toString('base64'));
    }
  }));
  const sha = await blob(Buffer.from(JSON.stringify(index)).toString('base64'));
  console.log(`::notice title=captures-index::${sha} ${Object.keys(index).length}`);
} catch (e) {
  console.log(`::error title=captures-upload::${String(e && e.stack || e).replace(/\n/g, '%0A').slice(0, 1500)}`);
  process.exit(1);
}
