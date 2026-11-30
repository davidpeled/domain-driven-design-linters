# expect: DDD008
# Re-exports in a layer package hide where things live and invite import cycles.
from ordering.domain.interfaces.order_repository_interface import OrderRepository

__all__ = ["OrderRepository"]
