from __future__ import annotations

import json
from collections.abc import Sequence
from dataclasses import asdict
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer

from ordering.presentation.endpoints.order_router import Route
from ordering.presentation.middlewares.error_handler_middleware import to_error_response


def build_http_server(routes: Sequence[Route], port: int) -> ThreadingHTTPServer:
    class Handler(BaseHTTPRequestHandler):
        def do_GET(self) -> None:
            self._dispatch()

        def do_POST(self) -> None:
            self._dispatch()

        def _dispatch(self) -> None:
            for route in routes:
                match = route.pattern.match(self.path)
                if route.method == self.command and match:
                    try:
                        result = route.handle(match, self._read_json())
                    except Exception as error:  # mapped to a status by the middleware
                        response = to_error_response(error)
                        return self._send(response.status, response.body)
                    return self._send(200, asdict(result))
            return self._send(404, {"code": "NO_ROUTE", "message": "Not found."})

        def _read_json(self) -> object:
            length = int(self.headers.get("content-length") or 0)
            return json.loads(self.rfile.read(length)) if length else None

        def _send(self, status: int, body: object) -> None:
            payload = json.dumps(body).encode()
            self.send_response(status)
            self.send_header("content-type", "application/json")
            self.send_header("content-length", str(len(payload)))
            self.end_headers()
            self.wfile.write(payload)

    return ThreadingHTTPServer(("127.0.0.1", port), Handler)
