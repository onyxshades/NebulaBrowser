#!/usr/bin/env python3
import json
import sys
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
from urllib.parse import parse_qs, urlparse
from urllib.request import Request, urlopen

HOST = "127.0.0.1"
PORT = 8765

POPULAR = {
    "g": "https://www.google.com",
    "git": "https://github.com",
    "you": "https://www.youtube.com",
    "wiki": "https://www.wikipedia.org",
}


def suggestions(query):
    query = query.strip().lower()
    results = [url for key, url in POPULAR.items() if key.startswith(query)]
    try:
        request = Request(
            "https://duckduckgo.com/ac/?q=" + __import__("urllib.parse").parse.quote(query),
            headers={"User-Agent": "NebulaBrowser/1.0"},
        )
        with urlopen(request, timeout=1.5) as response:
            remote = json.loads(response.read().decode("utf-8", "replace"))
        results.extend(item["phrase"] for item in remote[:5])
    except Exception:
        pass
    return list(dict.fromkeys(results))[:8]


class NebulaHandler(BaseHTTPRequestHandler):
    def do_GET(self):
        parsed = urlparse(self.path)
        if parsed.path == "/health":
            self.send_json(200, {"status": "ok", "service": "Nebula Assistant"})
            return
        if parsed.path == "/suggest":
            query = parse_qs(parsed.query).get("q", [""])[0]
            self.send_json(200, {"query": query, "suggestions": suggestions(query)})
            return
        self.send_json(404, {"error": "Not found"})

    def send_json(self, status, payload):
        body = json.dumps(payload).encode("utf-8")
        self.send_response(status)
        self.send_header("Content-Type", "application/json; charset=utf-8")
        self.send_header("Content-Length", str(len(body)))
        self.send_header("Access-Control-Allow-Origin", "*")
        self.end_headers()
        self.wfile.write(body)

    def log_message(self, format, *args):
        sys.stderr.write("Nebula Assistant: " + (format % args) + "\n")


if __name__ == "__main__":
    server = ThreadingHTTPServer((HOST, PORT), NebulaHandler)
    print(f"Nebula Assistant listening on http://{HOST}:{PORT}")
    server.serve_forever()
