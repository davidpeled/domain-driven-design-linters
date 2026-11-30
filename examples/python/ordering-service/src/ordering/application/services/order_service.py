from __future__ import annotations

from ordering.application.interfaces.order_notifier_interface import OrderNotifier
from ordering.application.interfaces.order_service_interface import OrderService
from ordering.application.policies.order_size_policy import assert_order_size
from ordering.domain.contracts.order_contract import OrderSnapshot, PlaceOrderRequest
from ordering.domain.errors.domain_error import OrderNotFoundError
from ordering.domain.interfaces.clock_interface import Clock
from ordering.domain.interfaces.id_generator_interface import IdGenerator
from ordering.domain.interfaces.order_repository_interface import OrderRepository
from ordering.domain.model.order_entity import Order


class DefaultOrderService(OrderService):
    def __init__(
        self, orders: OrderRepository, notifier: OrderNotifier, clock: Clock, ids: IdGenerator
    ) -> None:
        self._orders = orders
        self._notifier = notifier
        self._clock = clock
        self._ids = ids

    def place(self, request: PlaceOrderRequest) -> OrderSnapshot:
        assert_order_size(request)
        order = Order.place(self._ids.next(), request.customer_id, request.lines, self._clock.now())
        return self._commit(order)

    def cancel(self, order_id: str) -> OrderSnapshot:
        return self._commit(self._load(order_id).cancel())

    def get(self, order_id: str) -> OrderSnapshot:
        return self._load(order_id).to_snapshot()

    def _load(self, order_id: str) -> Order:
        snapshot = self._orders.find_by_id(order_id)
        if snapshot is None:
            raise OrderNotFoundError(order_id)
        return Order(snapshot)

    def _commit(self, order: Order) -> OrderSnapshot:
        snapshot = order.to_snapshot()
        self._orders.save(snapshot)
        self._notifier.order_changed(snapshot)
        return snapshot
