import logging

from ordering.bootstrap.composition_root import compose_application
from ordering.presentation.http_server_builder import build_http_server

logging.basicConfig(level=logging.INFO)
app = compose_application()
server = build_http_server(app.routes, app.config.port)
logging.info("ordering service listening on http://localhost:%s", app.config.port)
server.serve_forever()
