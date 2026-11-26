import errno
import http.server
import socketserver
import sys
import webbrowser


class LumosHTTPHandler(http.server.SimpleHTTPRequestHandler):
    extensions_map = {
        **http.server.SimpleHTTPRequestHandler.extensions_map,
        ".js": "application/javascript",
        ".mjs": "application/javascript",
        ".css": "text/css",
        ".wasm": "application/wasm",
    }


class ReusableTCPServer(socketserver.ThreadingTCPServer):
    allow_reuse_address = True


def _parse_page(argv: list[str]) -> str:
    if "--page" in argv:
        idx = argv.index("--page")
        if idx + 1 < len(argv) and not argv[idx + 1].startswith("-"):
            return argv[idx + 1].lstrip("/")
    return "index.html"


def main():
    print("Hello from webcam-workout-tracker!")
    PORT = 8080
    no_open = "--no-open" in sys.argv
    page = _parse_page(sys.argv)
    url = f"http://localhost:{PORT}/{page}"

    try:
        httpd = ReusableTCPServer(("", PORT), LumosHTTPHandler)
    except OSError as e:
        winerr = getattr(e, "winerror", None)
        if e.errno == errno.EADDRINUSE or winerr == 10048:
            print(f"Port {PORT} already in use — opening {url}")
            if not no_open:
                webbrowser.open(url)
            return
        raise

    with httpd:
        print(f"Serving HTTP server at port {PORT}")
        print(f"  Lumos 3D Game:  http://localhost:{PORT}/index.html")
        print(f"  Rep Counter:    http://localhost:{PORT}/bicep-tracker.html")
        print(f"  Opening:        {url}")
        if not no_open:
            webbrowser.open(url)
        httpd.serve_forever()


if __name__ == "__main__":
    main()
