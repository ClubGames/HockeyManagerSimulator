// Review only: screenshots of the original web game (the reference the Godot port copies) in headless Chrome,
// at the Godot layout-capture sizes, so the two can be compared screen by screen.
// Usage: node original-ui-capture.mjs <url> <out dir> <WxH> [chrome path]
import fs from 'node:fs';
import path from 'node:path';
import { createRequire } from 'node:module';
const require = createRequire(path.join(process.env.TOOLS_DIR ?? process.cwd(), 'x.js'));
const puppeteer = require('puppeteer-core');
const [url, out, size = '390x844', chrome = '/usr/bin/google-chrome'] = process.argv.slice(2);
const [W, H] = size.split('x').map(Number);
fs.mkdirSync(out, { recursive: true });
const browser = await puppeteer.launch({
  executablePath: chrome, headless: true,
  args: ['--no-sandbox', '--use-angle=swiftshader', '--enable-unsafe-swiftshader', '--ignore-gpu-blocklist', '--autoplay-policy=no-user-gesture-required'],
});
const page = await browser.newPage();
const portrait = H > W;
await page.setViewport({ width: W, height: H, deviceScaleFactor: 1, isMobile: portrait || H < 500, hasTouch: portrait || H < 500 });
page.on('pageerror', (e) => console.log('pageerror:', String(e).slice(0, 300)));
const sleep = (ms) => new Promise((r) => setTimeout(r, ms));
const shot = async (name) => { await sleep(700); await page.screenshot({ path: path.join(out, `${name}_${size}.png`) }); console.log('captured', name); };
/** Clicks the first visible element (button, link, [role=button], or a selector) whose text contains `text`. */
async function click(text, { selector } = {}) {
  const ok = await page.evaluate((text, selector) => {
    const all = [...document.querySelectorAll(selector ?? 'button, a, [role="button"], [data-menu-item]')];
    const el = all.find((e) => (e.textContent ?? '').replace(/\s+/g, ' ').includes(text) && (e.offsetParent || e.getClientRects().length)) ?? all.find((e) => (e.textContent ?? '').includes(text));
    if (!el) return false;
    el.scrollIntoView({ block: 'center' }); el.click(); return true;
  }, text, selector);
  if (!ok) throw new Error('No element with text: ' + text);
  await sleep(900);
}
async function clickSel(sel) {
  const ok = await page.evaluate((sel) => { const el = document.querySelector(sel); if (!el) return false; el.scrollIntoView({ block: 'center' }); el.click(); return true; }, sel);
  if (!ok) throw new Error('No element: ' + sel);
  await sleep(900);
}
async function home() {
  await page.goto(url, { waitUntil: 'load', timeout: 120000 });
  await page.waitForFunction(() => document.body.innerText.includes('Играть') || document.body.innerText.includes('ИГРАТЬ'), { timeout: 120000 });
  await sleep(1500);
}
async function step(name, fn) {
  try { await fn(); } catch (e) { console.log(`::warning title=original ui ${name}::${String(e).slice(0, 300)}`); }
}
const scrollTo = (y) => page.evaluate((y) => { const s = [...document.querySelectorAll('*')].filter((e) => e.scrollHeight > e.clientHeight + 40 && /(auto|scroll)/.test(getComputedStyle(e).overflowY)); (s.sort((a, b) => b.clientHeight - a.clientHeight)[0] ?? document.scrollingElement).scrollTop = y; window.scrollTo(0, y); }, y);

await step('menu', async () => { await home(); await shot('menu'); });
await step('play', async () => { await home(); await click('Играть'); await shot('play'); });
await step('friendly', async () => { await home(); await click('Играть'); await click('Товарищеский'); await shot('friendly'); await scrollTo(700); await shot('friendly_scrolled'); });
await step('shootout', async () => { await home(); await click('Играть'); await click('Буллиты'); await shot('shootout_setup'); });
await step('settings', async () => { await home(); await click('Настройки'); await shot('settings'); });
await step('online', async () => { await home(); await click('Онлайн'); await shot('online'); });
await step('career', async () => {
  await home(); await click('Играть'); await click('Карьера'); await sleep(1500); await shot('career_start');
  await clickSel('[data-team-card]'); await shot('career_start_picked');
  await click('Начать карьеру'); await sleep(4000); await shot('career_first');
  for (let i = 0; i < 3; i++) { await page.keyboard.press('Escape'); await sleep(400); }
  await shot('career_dashboard');
  for (const view of ['inbox', 'roster', 'lines', 'management', 'schedule', 'standings', 'stats', 'trades', 'market', 'contracts', 'club']) {
    await step('view ' + view, async () => { await clickSel(`[data-nav-view="${view}"]`); await sleep(800); await shot('career_' + view); });
  }
});
await browser.close();
