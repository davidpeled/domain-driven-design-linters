// expect: ddd/layer-imports
// The domain must not depend on infrastructure.
import type { InMemoryOrderRepository } from "../../infrastructure/persistence/inMemoryOrder.repository.js";

export type OrderStore = InMemoryOrderRepository;
