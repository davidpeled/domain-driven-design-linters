// The only place that knows the concrete classes: it builds the adapters and injects them as ports.
import type { IOrderService } from "../application/interfaces/orderService.interface.ts";
import { OrderService } from "../application/services/order.service.ts";
import {
  readEnvironmentConfig,
  type EnvironmentConfig,
} from "../infrastructure/config/environment.config.ts";
import { ConsoleOrderNotifierAdapter } from "../infrastructure/notifications/consoleOrderNotifier.adapter.ts";
import { InMemoryOrderRepository } from "../infrastructure/persistence/inMemory/inMemoryOrder.repository.ts";
import { SystemClockAdapter } from "../infrastructure/system/systemClock.adapter.ts";
import { UuidIdGeneratorAdapter } from "../infrastructure/system/uuidIdGenerator.adapter.ts";
import { OrderController } from "../presentation/controllers/order.controller.ts";
import { orderRoutes, type Route } from "../presentation/endpoints/order.router.ts";

export interface Application {
  readonly config: EnvironmentConfig;
  readonly orders: IOrderService;
  readonly routes: Route[];
}

export function composeApplication(env: NodeJS.ProcessEnv = process.env): Application {
  const orders: IOrderService = new OrderService(
    new InMemoryOrderRepository(),
    new ConsoleOrderNotifierAdapter(),
    new SystemClockAdapter(),
    new UuidIdGeneratorAdapter(),
  );
  return {
    config: readEnvironmentConfig(env),
    orders,
    routes: orderRoutes(new OrderController(orders)),
  };
}
