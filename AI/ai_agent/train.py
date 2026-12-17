from __future__ import annotations

import argparse

import torch

from .environment import Environment
from .service import accept_emulator
from .protocol import DEFAULT_PORT

def parse_args() -> argparse.Namespace:
    parser = argparse.ArgumentParser(description="Train AI model with EvoTorch.")
    parser.add_argument("--port", type=int, default=DEFAULT_PORT)
    parser.add_argument("--seed", type=int, default=1)
    return parser.parse_args()

def main() -> None:
    args = parse_args()
    torch.manual_seed(args.seed)

    with accept_emulator(args.port) as emulator:
        environment = Environment(emulator)
        best_fitness = float("-inf")

    pass

if __name__ == "__main__":
    main()