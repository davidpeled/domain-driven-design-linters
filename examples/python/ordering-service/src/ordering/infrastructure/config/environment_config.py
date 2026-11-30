from __future__ import annotations

import os
from collections.abc import Mapping
from dataclasses import dataclass

DEFAULT_PORT = 3000


@dataclass(frozen=True)
class EnvironmentConfig:
    port: int


def read_environment_config(env: Mapping[str, str] = os.environ) -> EnvironmentConfig:
    raw = env.get("PORT", str(DEFAULT_PORT))
    if not raw.isdigit() or int(raw) <= 0:
        raise ValueError(f'PORT must be a positive integer, got "{raw}".')
    return EnvironmentConfig(port=int(raw))
