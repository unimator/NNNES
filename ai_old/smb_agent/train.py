from __future__ import annotations

import argparse
from pathlib import Path

import torch
from evotorch.algorithms import SNES
from evotorch.logging import StdOutLogger
from evotorch.neuroevolution import NEProblem

from .environment import MarioEnvironment
from .policy import MarioPolicy
from .protocol import DEFAULT_PORT
from .service import accept_emulator


def parse_args() -> argparse.Namespace:
    parser = argparse.ArgumentParser(description="Train an SMB1 World 1-1 policy with EvoTorch.")
    parser.add_argument("--port", type=int, default=DEFAULT_PORT)
    parser.add_argument("--generations", type=int, default=100)
    parser.add_argument("--max-steps", type=int, default=10_000)
    parser.add_argument("--action-frames", type=int, default=4)
    parser.add_argument("--stdev", type=float, default=0.1)
    parser.add_argument("--seed", type=int, default=1)
    parser.add_argument("--checkpoint", type=Path, default=Path("checkpoints/smb1-1.pt"))
    return parser.parse_args()


def main() -> None:
    args = parse_args()
    if args.generations < 1 or args.max_steps < 1:
        raise SystemExit("--generations and --max-steps must be positive.")
    if not 1 <= args.action_frames <= 120:
        raise SystemExit("--action-frames must be between 1 and 120.")
    torch.manual_seed(args.seed)


    with accept_emulator(args.port) as emulator:
        environment = MarioEnvironment(emulator, args.max_steps, args.action_frames)
        best_fitness = float("-inf")

        def evaluate(policy: MarioPolicy) -> float:
            nonlocal best_fitness
            result = environment.evaluate(policy) 

            print(f"Current run: fitness={result.fitness:.4f}, progress={result.max_progress}px")

            if result.fitness > best_fitness:
                best_fitness = result.fitness
                args.checkpoint.parent.mkdir(parents=True, exist_ok=True)
                torch.save(
                    {
                        "format_version": 1,
                        "policy_state_dict": {
                            key: value.detach().cpu().clone()
                            for key, value in policy.state_dict().items()
                        },
                        "rom_game_data_sha1": emulator.rom_sha1,
                        "fitness": result.fitness,
                        "max_progress_pixels": result.max_progress,
                        "steps": result.steps,
                        "deaths": result.deaths,
                        "level_cleared": result.level_cleared,
                        "action_frames": args.action_frames,
                        "frame_history": 4,
                    },
                    args.checkpoint,
                )
                print(
                    f"New best: fitness={result.fitness:.4f}, progress={result.max_progress}px, "
                    f"deaths={result.deaths}, cleared={result.level_cleared}; "
                    f"saved {args.checkpoint}",
                    flush=True,
                )
            return result.fitness

        problem = NEProblem(
            "max",
            MarioPolicy,
            network_eval_func=evaluate,
            initial_bounds=(-0.1, 0.1),
            seed=args.seed,
            device="cpu",
        )
        searcher = SNES(problem, stdev_init=args.stdev)
        StdOutLogger(searcher)
        try:
            searcher.run(args.generations)
        finally:
            emulator.shutdown_host()

        print(f"Training finished. Best fitness: {best_fitness:.4f}")


if __name__ == "__main__":
    main()
