# expect: DDD002
# domain/ has no utils/ folder: helpers belong to a model, a contract or a value object.


def slugify(value: str) -> str:
    return value.strip().lower().replace(" ", "-")
