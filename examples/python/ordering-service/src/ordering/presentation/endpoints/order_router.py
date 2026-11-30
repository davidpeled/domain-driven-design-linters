from __future__ import annotations

import re
from collections.abc import Callable
from dataclasses import dataclass

from ordering.domain.contracts.order_contract import OrderSnapshot
from ordering.presentation.controllers.order_controller import OrderController

Handler = Callable[[re.Match[str], object], OrderSnapshot]


@dataclass(frozen=True)
class Route:
    method: str
    pattern: re.Pattern[str]
    handle: Handler


def order_routes(controller: OrderController) -> list[Route]:
    return [
        Route("POST", re.compile(r"^/orders$"), lambda _match, body: controller.place(body)),
        Route("GET", re.compile(r"^/orders/([^/]+)$"), lambda match, _: controller.get(match[1])),
        Route(
            "POST",
            re.compile(r"^/orders/([^/]+)/cancel$"),
            lambda match, _: controller.cancel(match[1]),
        ),
    ]
