import { createServer, type IncomingMessage, type Server } from "node:http";
import { toErrorResponse } from "./middlewares/errorHandler.middleware.ts";
import type { Route } from "./endpoints/order.router.ts";

async function readJson(request: IncomingMessage): Promise<unknown> {
  const chunks: Buffer[] = [];
  for await (const chunk of request) chunks.push(chunk as Buffer);
  return chunks.length
    ? (JSON.parse(Buffer.concat(chunks).toString("utf8")) as unknown)
    : undefined;
}

export function buildHttpServer(routes: readonly Route[]): Server {
  return createServer((request, response) => {
    const route = routes
      .filter((candidate) => candidate.method === request.method)
      .map((candidate) => ({ candidate, match: request.url?.match(candidate.pattern) }))
      .find(({ match }) => match);

    const send = (status: number, body: unknown): void => {
      response.writeHead(status, { "content-type": "application/json" }).end(JSON.stringify(body));
    };

    if (!route?.match) return send(404, { code: "NO_ROUTE", message: "Not found." });
    readJson(request)
      .then((body) => route.candidate.handle(route.match!, body))
      .then((result) => send(200, result))
      .catch((error: unknown) => {
        const { status, body } = toErrorResponse(error);
        send(status, body);
      });
  });
}
