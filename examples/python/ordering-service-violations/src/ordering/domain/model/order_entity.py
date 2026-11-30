# expect: DDD003
# The domain must not know about infrastructure.
from ordering.infrastructure.persistence.postgres_order_repository import PostgresOrderRepository


class Order:
    def __init__(self, repository: PostgresOrderRepository) -> None:
        self.repository = repository
