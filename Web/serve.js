// Chơi thử bản web trên máy: node Web/serve.js rồi mở http://localhost:8123
const http = require('http'), fs = require('fs'), path = require('path');
const root = path.join(__dirname, 'game'), type = { '.html': 'text/html; charset=utf-8', '.js': 'text/javascript', '.wasm': 'application/wasm' };
http.createServer((q, r) => {
  const f = path.join(root, decodeURIComponent(q.url.split('?')[0]).replace(/\/$/, '/index.html'));
  if (!f.startsWith(root) || !fs.existsSync(f)) { r.writeHead(404); return r.end(); }
  r.writeHead(200, { 'Content-Type': type[path.extname(f)] || 'application/octet-stream' }); fs.createReadStream(f).pipe(r);
}).listen(8123, '127.0.0.1', () => console.log('http://localhost:8123'));
