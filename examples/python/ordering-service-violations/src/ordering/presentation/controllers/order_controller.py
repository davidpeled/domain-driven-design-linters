# expect: DDD006
# The controller imports the concrete service instead of its port.
from ordering.application.services.order_service import DefaultOrderService


class OrderController:
    def __init__(self, orders: DefaultOrderService) -> None:
        self.orders = orders
