from playwright.sync_api import sync_playwright, expect
from http.server import ThreadingHTTPServer,SimpleHTTPRequestHandler
from threading import Thread
server=ThreadingHTTPServer(('127.0.0.1',0),SimpleHTTPRequestHandler)
Thread(target=server.serve_forever,daemon=True).start()
with sync_playwright() as pw:
 b=pw.webkit.launch()
 page=b.new_page(**pw.devices['iPhone 13'])
 page.goto('http://127.0.0.1:%s/CtrlZed-Web.html'%server.server_port)
 ready=page.locator('ctrlzed-editor[data-ready=true]')
 expect(ready).to_have_count(2)
 a=ready.first
 a.locator('article').fill('WebKit check')
 a.get_by_text('Save',exact=True).tap()
 expect(a.locator('output')).to_have_text('Saved · r2')
 page.reload()
 expect(ready).to_have_count(2)
 expect(ready.last.locator('article')).to_have_text('WebKit check')
 assert page.evaluate('document.body.scrollWidth<=innerWidth')
 b.close()
server.shutdown()
