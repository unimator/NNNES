from __future__ import annotations

import torch

from dataclasses import dataclass

from .protocol import EmulatorConnection, GameObservation

@dataclass
class EpisodeResult:
    fitness: float

class Environment:
    def __init__(self, emulator: EmulatorConnection):
        self.emulator = emulator
        self.state: GameObservation | None = None

    def reset(self):
        print('RESET')
        self.emulator.reset()

    def evaluate(self, policy: torch.nn.Module) -> EpisodeResult:
        self.reset()
        return EpisodeResult(0.0)
