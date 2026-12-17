from __future__ import annotations

from collections import deque
from dataclasses import dataclass

import torch

from .policy import FRAME_HEIGHT, FRAME_HISTORY, FRAME_WIDTH, decode_action
from .protocol import EmulatorConnection, GameObservation

LEVEL_PROGRESS_SCALE = 8192.0
LEVEL_CLEAR_BONUS = 2.0


@dataclass
class EpisodeResult:
    fitness: float
    max_progress: int
    steps: int
    deaths: int
    level_cleared: bool


class MarioEnvironment:
    def __init__(self, emulator: EmulatorConnection, slot_id: int = 0, max_steps: int = 10_000, action_frames: int = 4):
        self.emulator = emulator
        self.slot_id = slot_id
        self.max_steps = max_steps
        self.action_frames = action_frames
        self.history: deque[tuple[int, ...]] = deque(maxlen=FRAME_HISTORY)
        self.state: GameObservation | None = None
        self.max_progress = 0
        self.steps = 0

    def reset(self) -> torch.Tensor:
        self.state = self.emulator.reset(self.slot_id)
        if self.state.world != 0 or self.state.level != 0:
            raise RuntimeError(
                f"Expected World 1-1 after reset, got world={self.state.world + 1}, level={self.state.level + 1}."
            )
        self.history.clear()
        for _ in range(FRAME_HISTORY):
            self.history.append(self.state.cells)
        self.max_progress = self._progress(self.state)
        self.steps = 0
        return self.observation_tensor()

    def step(self, button_mask: int) -> tuple[torch.Tensor, bool]:
        if self.state is None:
            raise RuntimeError("Call reset() before step().")
        self.state = self.emulator.step(button_mask, self.action_frames, self.slot_id)
        if self.state.died:
            self.history.clear()
            for _ in range(FRAME_HISTORY):
                self.history.append(self.state.cells)
        else:
            self.history.append(self.state.cells)
        self.max_progress = max(self.max_progress, self._progress(self.state))
        self.steps += 1
        done = self.state.died or self.state.terminal or self.steps >= self.max_steps
        return self.observation_tensor(), done

    def evaluate(self, policy: torch.nn.Module) -> EpisodeResult:
        observation = self.reset()
        policy.eval()
        with torch.inference_mode():
            done = False
            while not done:
                action_index = int(policy(observation).argmax(dim=-1).item())
                observation, done = self.step(decode_action(action_index))

        assert self.state is not None
        completed = self.state.level_cleared
        deaths = self.state.deaths
        progress = min(self.max_progress / LEVEL_PROGRESS_SCALE, 1.0)
        time_cost = self.steps / self.max_steps
        fitness = LEVEL_CLEAR_BONUS * float(completed) + progress - 0.02 * deaths - 0.001 * time_cost
        return EpisodeResult(fitness, self.max_progress, self.steps, deaths, completed)

    def observation_tensor(self) -> torch.Tensor:
        if len(self.history) != FRAME_HISTORY:
            raise RuntimeError("Observation history is not initialized.")
        return torch.tensor(tuple(self.history), dtype=torch.long).reshape(FRAME_HISTORY, FRAME_HEIGHT, FRAME_WIDTH)

    @staticmethod
    def _progress(state: GameObservation) -> int:
        return state.player_page * 256 + state.player_x

