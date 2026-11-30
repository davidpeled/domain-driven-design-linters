"""The only place that knows the concrete classes: it builds the adapters and injects them as ports."""

from __future__ import annotations

import os
from collections.abc import Mapping
from dataclasses import dataclass

from ordering.application.interfaces.order_service_interface import OrderService
from ordering.application.services.order_service import DefaultOrderService
from ordering.infrastructure.config.environment_config import (
    EnvironmentConfig,
    read_environment_config,
)
from ordering.infrastructure.notifications.console_order_notifier_adapter import (
    ConsoleOrderNotifierAdapter,
)
from ordering.infrastructure.persistence.in_memory.in_memory_order_repository import (
    InMemoryOrderRepository,
)
from ordering.infrastructure.system.system_clock_adapter import SystemClockAdapter
from ordering.infrastructure.system.uuid_id_generator_adapter import UuidIdGeneratorAdapter
from ordering.presentation.controllers.order_controller import OrderController
from ordering.presentation.endpoints.order_router import Route, order_routes


@dataclass(frozen=True)
class Application:
    config: EnvironmentConfig
    orders: OrderService
    routes: list[Route]


def compose_application(env: Mapping[str, str] = os.environ) -> Application:
    orders: OrderService = DefaultOrderService(
        InMemoryOrderRepository(),
        ConsoleOrderNotifierAdapter(),
        SystemClockAdapter(),
        UuidIdGeneratorAdapter(),
    )
    return Application(
        config=read_environment_config(env),
        orders=orders,
        routes=order_routes(OrderController(orders)),
    )
