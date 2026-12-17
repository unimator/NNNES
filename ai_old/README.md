# SMB1 EvoTorch agent

The Python agent runs in WSL and uses the PyTorch and EvoTorch packages already installed there. The emulator remains a Windows process. The Windows host connects to the Python service through localhost on the configured port; WSL 2 localhost forwarding is enabled by default on typical installations.

## Install the local package

From WSL:

~~~bash
cd /mnt/f/Projekty/NNNES/ai
python -m pip install -e .
~~~

## Train

Start the Python trainer first:

~~~bash
cd /mnt/f/Projekty/NNNES/ai
python -m smb_agent.train --generations 100 --checkpoint checkpoints/smb1-1.pt
~~~

Then start the Windows headless host in PowerShell, replacing the ROM path with your own copy:

~~~powershell
dotnet run --project F:\Projekty\NNNES\NNNES.Emulator.AgentHost -- F:\path\to\Super-Mario-Bros.nes
~~~

The host resets into World 1-1 for each EvoTorch candidate and advances without real-time throttling. When SMB1's displayed timer falls below 390, it records a death and resets World 1-1. The Python environment treats that `died` observation as the end of the candidate's episode, so EvoTorch scores the run using its furthest progress and begins evaluating another candidate. The timer cutoff is a heuristic: it can end a run while Mario is still alive. The default action interval is four NES frames. Options include --port, --max-steps, --action-frames, --stdev, --seed, and --checkpoint.

The best policy is saved whenever a candidate improves the score. Fitness prioritizes clearing World 1-1, then furthest page and X progress, with small costs for deaths and elapsed steps.

## Play a checkpoint in the WinForms emulator

Start the Python playback service:

~~~bash
cd /mnt/f/Projekty/NNNES/ai
python -m smb_agent.play --checkpoint checkpoints/smb1-1.pt
~~~

In the Windows emulator, load the same ROM and click **AI**. Click **STOP** to close the connection. The Windows host and Python service must agree on the TCP port; set NNNES_AGENT_PORT in both environments or pass --port to the Python command.

## Supported ROM

V1 recognizes the standard SMB1 USA/Japan game data by SHA-1 of the PRG+CHR payload:

facee9c577a5262dbbe33ac4930bb0b58c8c037f7

The iNES header is excluded from that fingerprint. Other ROM revisions and hacks are rejected because their RAM profile may differ.

## Protocol

The protocol is length-prefixed binary, little-endian, version 2. Python sends RESET, STEP(mask, frames), and SHUTDOWN commands. Each reset/step returns 960 unsigned 16-bit CompactFrame categories followed by world, level, player page/X, lives, operation mode, terminal, clear, died, and cumulative death-count fields. Button classes represent the 64 possible masks over NES A, B, Up, Down, Left, and Right.

The reset heuristic reads the three displayed timer digits at RAM addresses $07F8-$07FA and combines them into an integer. The host marks a death and resets once the timer is below 390; it also recognizes game-over mode. SMB1's timer counts down during normal play, so this threshold does not confirm that Mario died.
