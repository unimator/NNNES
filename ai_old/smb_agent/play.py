from __future__ import annotations

import argparse
from pathlib import Path

import torch

from .environment import MarioEnvironment
from .policy import MarioPolicy
from .profile import require_supported_rom
from .protocol import DEFAULT_PORT
from .service import accept_emulator


def parse_args() -> argparse.Namespace:
    parser = argparse.ArgumentParser(description="Run a saved SMB1 policy in the emulator.")
    parser.add_argument("--port", type=int, default=DEFAULT_PORT)
    parser.add_argument("--max-steps", type=int, default=10_000)
    parser.add_argument("--checkpoint", type=Path, required=True)
    return parser.parse_args()


def main() -> None:
    args = parse_args()
    if not args.checkpoint.is_file():
        raise SystemExit(f"Checkpoint not found: {args.checkpoint}")
    checkpoint = torch.load(args.checkpoint, map_location="cpu", weights_only=True)
    require_supported_rom(checkpoint["rom_game_data_sha1"])

    policy = MarioPolicy()
    policy.load_state_dict(checkpoint["policy_state_dict"])
    policy.eval()

    with accept_emulator(args.port) as emulator:
        require_supported_rom(emulator.rom_sha1)
        environment = MarioEnvironment(
            emulator,
            args.max_steps,
            int(checkpoint.get("action_frames", 4)),
        )
        try:
            try:
                result = environment.evaluate(policy)
                print(
                    f"Playback ended: progress={result.max_progress}px, steps={result.steps}, "
                    f"deaths={result.deaths}, cleared={result.level_cleared}, "
                    f"fitness={result.fitness:.4f}",
                    flush=True,
                )
            except ConnectionError:
                print("Playback stopped because the emulator connection was closed.", flush=True)
        finally:
            emulator.shutdown_host()


if __name__ == "__main__":
    main()
