from __future__ import annotations

import torch
from torch import nn

CATEGORY_COUNT = 0x140
FRAME_HISTORY = 4
FRAME_HEIGHT = 30
FRAME_WIDTH = 32
ACTION_COUNT = 8

class NESPolicy(nn.Module):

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
            nn.Linear(128, ACTION_COUNT)
        )

    def forward(self, frames: torch.Tensor) -> torch.Tensor:
        if frames.ndim == 3:
            frames = frames.unsqueeze(0)
        if frames.ndim != 4 or tuple(frames.shape[1:]) != (FRAME_HISTORY, FRAME_HEIGHT, FRAME_WIDTH):
            raise ValueError(f"Expected input shaped [batch, {FRAME_HISTORY}, 30, 32] (or [{FRAME_HISTORY}, 30, 32]).")
        frames = frames.to(dtype=torch.long)
        batch = frames.shape[0]
        embedded = self.embedding(frames.reshape(batch * FRAME_HISTORY, -1))
        embedded = embedded.reshape(batch, FRAME_HISTORY, FRAME_HEIGHT, FRAME_WIDTH, 8)
        embedded = embedded.permute(0, 1, 4, 2, 3).reshape(batch, FRAME_HISTORY * 8, FRAME_HEIGHT, FRAME_WIDTH)
        return self.features(embedded)
