from __future__ import annotations

import argparse

from evotorch.algorithms import SNES
from evotorch.neuroevolution import NEProblem
from evotorch.logging import StdOutLogger
import torch

from .environment import Environment
from .service import accept_emulators
from .protocol import DEFAULT_PORT
from .policy import NESPolicy

def parse_args() -> argparse.Namespace:
    parser = argparse.ArgumentParser(description="Train AI model with EvoTorch.")
    parser.add_argument("--ports", type=int, nargs="+", default=[DEFAULT_PORT])
    parser.add_argument("--seed", type=int, default=1)
    parser.add_argument("--action-frames", type=int, default=4)
    parser.add_argument("--stdev", type=float, default=0.1)
    parser.add_argument("--generations", type=int, default=100)
    return parser.parse_args()

def main() -> None:
    args = parse_args()
    torch.manual_seed(args.seed)

    with accept_emulators(args.ports) as emulators:
        environments = [Environment(emulator) for emulator in emulators]
        best_fitness = float("-inf")

        def evaluate(policy: NESPolicy) -> float:
            nonlocal best_fitness
            environment = environments.pop()
            result = environment.evaluate(policy) 
            environments.append(environment)

            if result.fitness > best_fitness:
                best_fitness = result.fitness
                # args.checkpoint.parent.mkdir(parents=True, exist_ok=True)
                # torch.save(
                #     {
                #         "format_version": 1,
                #         "policy_state_dict": {
                #             key: value.detach().cpu().clone()
                #             for key, value in policy.state_dict().items()
                #         },
                #         "fitness": result.fitness,
                #         "max_progress_pixels": result.max_progress,
                #         "steps": result.steps,
                #         "deaths": result.deaths,
                #         "level_cleared": result.level_cleared,
                #         "action_frames": args.action_frames
                #     },
                #     args.checkpoint,
                # )
                # print(
                #     f"New best: fitness={result.fitness:.4f}, progress={result.max_progress}px, "
                #     f"deaths={result.deaths}, cleared={result.level_cleared}; "
                #     f"saved {args.checkpoint}",
                #     flush=True,
                # )
            return result.fitness 

        problem = NEProblem(
            "max",
            NESPolicy,
            network_eval_func=evaluate,
            seed=args.seed,
            initial_bounds=(-0.1, 0.1),
            device="cpu",
            num_actors=len(args.ports)
        )
        searcher = SNES(problem, stdev_init=args.stdev)
        StdOutLogger(searcher)
        
        try:
            searcher.run(args.generations)
        except RuntimeError as ex:
            print(ex)
        finally:
            for emulator in emulators:
                emulator.shutdown_host()

        print(f"Training finished. Best fitness: {best_fitness:.4f}")

if __name__ == "__main__":
    main()