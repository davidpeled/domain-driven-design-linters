import { composeApplication } from "./bootstrap/composition.root.ts";
import { buildHttpServer } from "./presentation/httpServer.builder.ts";

const app = composeApplication();
buildHttpServer(app.routes).listen(app.config.port, () => {
  console.log(`ordering service listening on http://localhost:${app.config.port}`);
});
