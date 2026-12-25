// Draws an SVG file in its own size. Usage: node svg_to_png.js <file.svg> <file.png>
const {chromium} = require('playwright');
const path = require('path');
const {pathToFileURL} = require('url');

const [input, output] = process.argv.slice(2);

(async () => {
  const browser = await chromium.launch();
  const page = await browser.newPage();
  await page.goto(pathToFileURL(path.resolve(input)).href);
  const [width, height] = await page.evaluate(() => ['width', 'height'].map(side => document.documentElement[side].baseVal.value));
  await page.setViewportSize({width, height});
  await page.screenshot({path: output});
  await browser.close();
})();
