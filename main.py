import errno
import http.server
import mimetypes
import posixpath
import socketserver
import sys
import webbrowser
from pathlib import Path
from urllib.parse import unquote


ROOT = Path(__file__).resolve().parent
PUBLIC = ROOT / "public"

_CONTENT_TYPES = {
    ".js": "application/javascript",
    ".mjs": "application/javascript",
    ".css": "text/css",
    ".wasm": "application/wasm",
    ".html": "text/html; charset=utf-8",
    ".svg": "image/svg+xml",
    ".json": "application/json",
}


class LumosHTTPHandler(http.server.SimpleHTTPRequestHandler):
    extensions_map = {
        **http.server.SimpleHTTPRequestHandler.extensions_map,
        ".js": "application/javascript",
        ".mjs": "application/javascript",
        ".css": "text/css",
        ".wasm": "application/wasm",
    }

    def __init__(self, *args, **kwargs):
        super().__init__(*args, directory=str(PUBLIC), **kwargs)


class ReusableTCPServer(socketserver.ThreadingTCPServer):
    allow_reuse_address = True


def _parse_page(argv: list[str]) -> str:
    if "--page" in argv:
        idx = argv.index("--page")
        if idx + 1 < len(argv) and not argv[idx + 1].startswith("-"):
            return argv[idx + 1].lstrip("/")
    return "index.html"


def _content_type(path: Path) -> str:
    return _CONTENT_TYPES.get(path.suffix.lower()) or mimetypes.guess_type(path.name)[0] or "application/octet-stream"


def _relative_public_path(path_info: str) -> str | None:
    raw = unquote(path_info or "/")
    if "\x00" in raw or "\\" in raw:
        return None
    if not raw.startswith("/"):
        raw = "/" + raw
    normalized = posixpath.normpath(raw)
    if not normalized.startswith("/") or normalized.startswith("/.."):
        return None
    if normalized == "/":
        return "index.html"
    relative = normalized.lstrip("/")
    if relative.endswith("/"):
        relative += "index.html"
    return relative


def _public_file(path_info: str) -> Path | None:
    relative = _relative_public_path(path_info)
    if relative is None:
        return None
    public_root = PUBLIC.resolve()
    candidate = (public_root / relative).resolve()
    try:
        candidate.relative_to(public_root)
    except ValueError:
        return None
    if candidate.is_dir():
        candidate = candidate / "index.html"
    if not candidate.is_file():
        return None
    return candidate


def _wsgi_response(start_response, method: str, status: str, body: bytes, content_type: str, extra_headers=()):
    headers = [
        ("Content-Type", content_type),
        ("Content-Length", str(len(body))),
        *extra_headers,
    ]
    start_response(status, headers)
    if method == "HEAD":
        return []
    return [body]


def app(environ, start_response):
    """WSGI entrypoint. Hosted deploys route requests here and serve public/."""
    method = environ.get("REQUEST_METHOD", "GET").upper()
    if method not in ("GET", "HEAD"):
        return _wsgi_response(
            start_response,
            method,
            "405 Method Not Allowed",
            b"Method Not Allowed",
            "text/plain; charset=utf-8",
            (("Allow", "GET, HEAD"),),
        )

    file_path = _public_file(environ.get("PATH_INFO", "/"))
    if file_path is None:
        return _wsgi_response(
            start_response,
            method,
            "404 Not Found",
            b"Not Found",
            "text/plain; charset=utf-8",
        )

    return _wsgi_response(
        start_response,
        method,
        "200 OK",
        file_path.read_bytes(),
        _content_type(file_path),
    )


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
