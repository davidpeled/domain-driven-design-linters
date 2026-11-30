export interface EnvironmentConfig {
  readonly port: number;
}

const DEFAULT_PORT = 3000;

export function readEnvironmentConfig(env: NodeJS.ProcessEnv = process.env): EnvironmentConfig {
  const port = Number(env["PORT"] ?? DEFAULT_PORT);
  if (!Number.isInteger(port) || port <= 0)
    throw new Error(`PORT must be a positive integer, got "${env["PORT"]}".`);
  return { port };
}
