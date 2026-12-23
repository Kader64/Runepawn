// Renders the pictures made from 3D models. Usage: npm install && node render.js <output folder>
const {chromium} = require('playwright');
const fs = require('fs');
const http = require('http');
const path = require('path');

const root = path.resolve(__dirname, '../../../..');
const output = path.resolve(process.argv[2] ?? '.');
const types = {'.html': 'text/html', '.js': 'text/javascript', '.glb': 'model/gltf-binary'};

(async () => {
  const server = http.createServer((request, response) => {
    const file = path.join(root, path.normalize(decodeURIComponent(request.url)));
    if (!fs.existsSync(file)) return response.writeHead(404).end();
    response.writeHead(200, {'Content-Type': types[path.extname(file)] ?? 'application/octet-stream'});
    fs.createReadStream(file).pipe(response);
  }).listen(0, '127.0.0.1');
  await new Promise(resolve => server.once('listening', resolve));

  const browser = await chromium.launch({args: ['--use-gl=angle', '--use-angle=swiftshader', '--enable-unsafe-swiftshader', '--ignore-gpu-blocklist']});
  const page = await browser.newPage();
  page.on('pageerror', error => console.error(error.message));
  await page.goto(`http://127.0.0.1:${server.address().port}/Assets/Ui/Tools/pictures/scene.html`);
  await page.waitForFunction('window.ready');
  for (const [scene, file] of [['podium', 'podium.png'], ['die', 'icon_battle.png'], ['pawnOutline', 'pawn_outline.png']]) {
    const image = await page.evaluate(name => window[name](), scene);
    fs.writeFileSync(path.join(output, file), Buffer.from(image.split(',')[1], 'base64'));
  }
  await browser.close();
  server.close();
})();
