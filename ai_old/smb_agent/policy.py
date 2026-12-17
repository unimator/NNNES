from __future__ import annotations

import torch
from torch import nn

FRAME_HISTORY = 4
FRAME_HEIGHT = 30
FRAME_WIDTH = 32
CATEGORY_COUNT = 0x140
ACTION_COUNT = 1 << 6


class MarioPolicy(nn.Module):
    """Embeds four recent categorical CompactFrames and predicts a button mask."""

    def __init__(self) -> None:
        super().__init__()
        self.embedding = nn.Embedding(CATEGORY_COUNT, 8)
        self.features = nn.Sequential(
            nn.Conv2d(FRAME_HISTORY * 8, 32, kernel_size=3, padding=1),
            nn.ReLU(),
            nn.MaxPool2d(2),
            nn.Conv2d(32, 64, kernel_size=3, padding=1),
            nn.ReLU(),
            nn.AdaptiveAvgPool2d((4, 4)),
            nn.Flatten(),
            nn.Linear(64 * 4 * 4, 128),
            nn.ReLU(),
            nn.Linear(128, ACTION_COUNT),
        )

    def forward(self, frames: torch.Tensor) -> torch.Tensor:
        if frames.ndim == 3:
            frames = frames.unsqueeze(0)
        if frames.ndim != 4 or tuple(frames.shape[1:]) != (FRAME_HISTORY, FRAME_HEIGHT, FRAME_WIDTH):
            raise ValueError("Expected input shaped [batch, 4, 30, 32] (or [4, 30, 32]).")
        frames = frames.to(dtype=torch.long)
        batch = frames.shape[0]
        embedded = self.embedding(frames.reshape(batch * FRAME_HISTORY, -1))
        embedded = embedded.reshape(batch, FRAME_HISTORY, FRAME_HEIGHT, FRAME_WIDTH, 8)
        embedded = embedded.permute(0, 1, 4, 2, 3).reshape(batch, FRAME_HISTORY * 8, FRAME_HEIGHT, FRAME_WIDTH)
        return self.features(embedded)


def decode_action(action_index: int) -> int:
    """Map a six-way bitmask class to the emulator's NES controller bits."""
    if not 0 <= action_index < ACTION_COUNT:
        raise ValueError(f"Action index must be in [0, {ACTION_COUNT}).")
    # Policy bit order: A, B, Up, Down, Left, Right.
    bits = (0x01, 0x02, 0x10, 0x20, 0x40, 0x80)
    result = 0
    for policy_bit, nes_bit in enumerate(bits):
        if action_index & (1 << policy_bit):
            result |= nes_bit
    return result
