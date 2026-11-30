from __future__ import annotations

import logging

from ordering.application.interfaces.order_notifier_interface import OrderNotifier
from ordering.domain.contracts.order_contract import OrderSnapshot

logger = logging.getLogger(__name__)


class ConsoleOrderNotifierAdapter(OrderNotifier):
    def order_changed(self, order: OrderSnapshot) -> None:
        logger.info("order %s is %s", order.id, order.status)
